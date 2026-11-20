using CareFlow.Application.Common;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CareFlow.Desktop.ViewModels;

/// <summary>One selectable diagnostic service on the booking form.</summary>
public partial class ServiceChoiceViewModel : ObservableObject
{
    private readonly Action _selectionChanged;

    public ServiceChoiceViewModel(ServiceAvailability availability, bool isSelected, Action selectionChanged)
    {
        _selectionChanged = selectionChanged;
        ServiceId = availability.ServiceId;
        Name = availability.Name;
        AvailabilityText = availability.IsFull
            ? $"Fully booked (0 of {availability.DailyCapacity} left)"
            : $"{availability.Remaining} of {availability.DailyCapacity} left";
        _isSelected = isSelected;
    }

    public int ServiceId { get; }
    public string Name { get; }
    public string AvailabilityText { get; }

    [ObservableProperty]
    private bool _isSelected;

    partial void OnIsSelectedChanged(bool value) => _selectionChanged();
}
