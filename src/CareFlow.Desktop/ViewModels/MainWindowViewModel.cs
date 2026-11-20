namespace CareFlow.Desktop.ViewModels;

public class MainWindowViewModel
{
    public MainWindowViewModel(NewBookingViewModel newBooking, BookingsViewModel bookings)
    {
        NewBooking = newBooking;
        Bookings = bookings;

        // When a booking is committed, the Confirmed Bookings tab reloads from the database.
        NewBooking.BookingConfirmed += async (_, _) => await Bookings.LoadAsync();

        _ = StartAsync();
    }

    public NewBookingViewModel NewBooking { get; }
    public BookingsViewModel Bookings { get; }

    private async Task StartAsync()
    {
        await NewBooking.InitializeAsync();
        await Bookings.LoadAsync();
    }
}
