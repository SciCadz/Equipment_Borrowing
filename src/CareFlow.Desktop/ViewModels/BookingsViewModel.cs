using System.Collections.ObjectModel;
using CareFlow.Application.Common;
using CareFlow.Application.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CareFlow.Desktop.ViewModels;

/// <summary>Feature D: list of confirmed bookings with a detail panel.</summary>
public partial class BookingsViewModel : ObservableObject
{
    private readonly BookingQueryService _queryService;

    public BookingsViewModel(BookingQueryService queryService)
    {
        _queryService = queryService;
    }

    public ObservableCollection<BookingSummary> Bookings { get; } = new();

    [ObservableProperty]
    private BookingSummary? _selectedBooking;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDetail))]
    [NotifyPropertyChangedFor(nameof(HasNoDetail))]
    private BookingDetail? _detail;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public bool HasDetail => Detail is not null;
    public bool HasNoDetail => Detail is null;

    partial void OnSelectedBookingChanged(BookingSummary? value) => _ = LoadDetailAsync(value);

    [RelayCommand]
    public async Task LoadAsync()
    {
        try
        {
            var selectedId = SelectedBooking?.Id;
            var bookings = await _queryService.GetBookingsAsync();

            Bookings.Clear();
            foreach (var booking in bookings)
                Bookings.Add(booking);

            SelectedBooking = selectedId is null ? null : Bookings.FirstOrDefault(b => b.Id == selectedId);
            StatusMessage = Bookings.Count == 0 ? "No confirmed bookings yet." : $"{Bookings.Count} confirmed booking(s).";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            StatusMessage = "Bookings could not be loaded from the database.";
        }
    }

    private async Task LoadDetailAsync(BookingSummary? summary)
    {
        if (summary is null)
        {
            Detail = null;
            return;
        }

        try
        {
            Detail = await _queryService.GetBookingDetailAsync(summary.Id);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            Detail = null;
            StatusMessage = "Booking details could not be loaded from the database.";
        }
    }
}
