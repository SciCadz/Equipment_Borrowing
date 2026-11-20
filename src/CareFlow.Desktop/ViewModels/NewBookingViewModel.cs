using System.Collections.ObjectModel;
using CareFlow.Application.Common;
using CareFlow.Application.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CareFlow.Desktop.ViewModels;

/// <summary>
/// Presentation logic for the booking form. It collects the user's choices and calls the
/// application services; it contains no business rules and no database code.
/// </summary>
public partial class NewBookingViewModel : ObservableObject
{
    private readonly BookingService _bookingService;
    private readonly AvailabilityService _availabilityService;
    private readonly BookingQueryService _queryService;

    public NewBookingViewModel(
        BookingService bookingService,
        AvailabilityService availabilityService,
        BookingQueryService queryService)
    {
        _bookingService = bookingService;
        _availabilityService = availabilityService;
        _queryService = queryService;
        _selectedDate = DateTimeOffset.Now;
    }

    /// <summary>Raised after a booking has been committed, so other screens can refresh.</summary>
    public event EventHandler? BookingConfirmed;

    public ObservableCollection<PatientInfo> Patients { get; } = new();
    public ObservableCollection<ServiceChoiceViewModel> Services { get; } = new();

    [ObservableProperty]
    private PatientInfo? _selectedPatient;

    [ObservableProperty]
    private DateTimeOffset? _selectedDate;

    [ObservableProperty]
    private string _selectionSummary = "No services selected";

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSuccess))]
    private bool _isError;

    [ObservableProperty]
    private bool _isBusy;

    public bool HasSuccess => !IsError && !string.IsNullOrEmpty(StatusMessage);

    partial void OnStatusMessageChanged(string value) => OnPropertyChanged(nameof(HasSuccess));

    // Changing the date re-reads availability from the database (Feature A).
    partial void OnSelectedDateChanged(DateTimeOffset? value) => _ = RefreshAvailabilityAsync();

    public async Task InitializeAsync()
    {
        try
        {
            var patients = await _queryService.GetPatientsAsync();
            Patients.Clear();
            foreach (var patient in patients)
                Patients.Add(patient);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            Show("Patients could not be loaded from the database.", isError: true);
        }

        await RefreshAvailabilityAsync();
    }

    private async Task RefreshAvailabilityAsync()
    {
        if (SelectedDate is null)
            return;

        try
        {
            var date = DateOnly.FromDateTime(SelectedDate.Value.DateTime);
            var availability = await _availabilityService.GetAvailabilityAsync(date);

            // Keep the user's ticked services when only the numbers change.
            var previouslySelected = Services.Where(s => s.IsSelected).Select(s => s.ServiceId).ToHashSet();

            Services.Clear();
            foreach (var item in availability)
                Services.Add(new ServiceChoiceViewModel(item, previouslySelected.Contains(item.ServiceId), UpdateSelectionSummary));

            UpdateSelectionSummary();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            Show("Service availability could not be loaded from the database.", isError: true);
        }
    }

    private void UpdateSelectionSummary()
    {
        var count = Services.Count(s => s.IsSelected);
        SelectionSummary = count == 0 ? "No services selected" : $"{count} selected (a booking can include 1 to 3)";
    }

    [RelayCommand]
    private async Task ConfirmBookingAsync()
    {
        // Presentation-level checks only: did the user fill in the form at all?
        // Every business rule is enforced by BookingService.
        if (SelectedPatient is null)
        {
            Show("Select a patient before confirming.", isError: true);
            return;
        }

        if (SelectedDate is null)
        {
            Show("Choose a booking date.", isError: true);
            return;
        }

        var date = DateOnly.FromDateTime(SelectedDate.Value.DateTime);
        var serviceIds = Services.Where(s => s.IsSelected).Select(s => s.ServiceId).ToList();

        IsBusy = true;
        try
        {
            var result = await _bookingService.CreateBookingAsync(
                new CreateBookingRequest(SelectedPatient.Id, date, serviceIds));

            Show(result.Message, isError: !result.IsSuccess);

            if (result.IsSuccess)
            {
                foreach (var service in Services)
                    service.IsSelected = false;

                BookingConfirmed?.Invoke(this, EventArgs.Empty);
            }

            // Success or failure, show the capacity as it is now (e.g. after a rejection
            // caused by a service that filled up since the list was last loaded).
            await RefreshAvailabilityAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            Show("Something went wrong and the booking was not recorded.", isError: true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void Show(string message, bool isError)
    {
        IsError = isError;
        StatusMessage = message;
    }
}
