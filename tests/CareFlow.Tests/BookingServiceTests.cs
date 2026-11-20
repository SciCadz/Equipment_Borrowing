using CareFlow.Application.Common;
using CareFlow.Domain;
using Microsoft.EntityFrameworkCore;
using static CareFlow.Tests.TestEnvironment;
using Xunit;

namespace CareFlow.Tests;

/// <summary>
/// Behaviour tests against a real SQLite file. Row counts are read with plain SQL so the
/// assertions check what is actually persisted, not what the application code reports.
/// Each test maps to an acceptance scenario (AC-01 ... AC-06) of the Performance Task.
/// </summary>
public class BookingServiceTests : IDisposable
{
    private readonly TestEnvironment _env = new();

    public void Dispose() => _env.Dispose();

    private static CreateBookingRequest Request(int patientId, DateOnly date, params int[] serviceIds) =>
        new(patientId, date, serviceIds);

    // ---------------------------------------------------------------- AC-01
    [Fact]
    public async Task AC01_Availability_IsCalculatedFromPersistedBookings()
    {
        var before = await _env.CreateAvailabilityService().GetAvailabilityAsync(Tomorrow);
        Assert.Equal(5, before.Single(a => a.ServiceId == Cbc).Remaining);
        Assert.Equal(2, before.Single(a => a.ServiceId == Ecg).Remaining);

        await _env.CreateBookingService().CreateBookingAsync(Request(1, Tomorrow, Cbc, Ecg));

        // A brand-new service instance (new database sessions) must see the same numbers.
        var after = await _env.CreateAvailabilityService().GetAvailabilityAsync(Tomorrow);
        Assert.Equal(4, after.Single(a => a.ServiceId == Cbc).Remaining);
        Assert.Equal(1, after.Single(a => a.ServiceId == Ecg).Remaining);
        Assert.Equal(5, after.Single(a => a.ServiceId == Urinalysis).Remaining);

        // Another date is unaffected.
        var otherDay = await _env.CreateAvailabilityService().GetAvailabilityAsync(Tomorrow.AddDays(1));
        Assert.All(otherDay, a => Assert.Equal(a.DailyCapacity, a.Remaining));
    }

    // ---------------------------------------------------------------- AC-02
    [Fact]
    public async Task AC02_MultiServiceBooking_RecordsOneBookingWithEverySelectedService()
    {
        var result = await _env.CreateBookingService().CreateBookingAsync(Request(1, Tomorrow, Cbc, Urinalysis, Ecg));

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(1, _env.CountRows("Bookings"));
        Assert.Equal(3, _env.CountRows("BookingItems"));

        var detail = await _env.CreateQueryService().GetBookingDetailAsync(result.BookingId!.Value);
        Assert.NotNull(detail);
        Assert.Equal("Maria Santos", detail!.PatientName);
        Assert.Equal(Tomorrow, detail.BookingDate);
        Assert.Equal(new[] { "Complete Blood Count", "ECG", "Urinalysis" }, detail.Services);
    }

    // ---------------------------------------------------------------- AC-03
    [Fact]
    public async Task AC03_FullyBookedService_RejectsTheWholeRequest()
    {
        var service = _env.CreateBookingService();
        Assert.True((await service.CreateBookingAsync(Request(1, Tomorrow, Ecg))).IsSuccess);
        Assert.True((await service.CreateBookingAsync(Request(2, Tomorrow, Ecg))).IsSuccess);   // ECG is now full (capacity 2)

        var result = await service.CreateBookingAsync(Request(3, Tomorrow, Cbc, Urinalysis, Ecg));

        Assert.False(result.IsSuccess);
        Assert.Equal(BookingFailureReason.CapacityExceeded, result.FailureReason);
        Assert.Contains("ECG", result.UnavailableServices);

        // Nothing from the rejected request was stored: not even the two available services.
        Assert.Equal(2, _env.CountRows("Bookings"));
        Assert.Equal(2, _env.CountRows("BookingItems"));
        var availability = await _env.CreateAvailabilityService().GetAvailabilityAsync(Tomorrow);
        Assert.Equal(5, availability.Single(a => a.ServiceId == Cbc).Remaining);
        Assert.Equal(5, availability.Single(a => a.ServiceId == Urinalysis).Remaining);
    }

    [Fact]
    public async Task AC03_UnknownPatient_IsRejectedWithoutRecords()
    {
        var result = await _env.CreateBookingService().CreateBookingAsync(Request(99, Tomorrow, Cbc));

        Assert.Equal(BookingFailureReason.PatientNotFound, result.FailureReason);
        AssertNothingPersisted();
    }

    [Fact]
    public async Task AC03_InvalidRequests_AreRejectedWithoutRecords()
    {
        var service = _env.CreateBookingService();

        Assert.Equal(BookingFailureReason.NoServicesSelected, (await service.CreateBookingAsync(Request(1, Tomorrow))).FailureReason);
        Assert.Equal(BookingFailureReason.TooManyServices, (await service.CreateBookingAsync(Request(1, Tomorrow, 1, 2, 3, 4))).FailureReason);
        Assert.Equal(BookingFailureReason.DuplicateServices, (await service.CreateBookingAsync(Request(1, Tomorrow, Cbc, Cbc))).FailureReason);
        Assert.Equal(BookingFailureReason.DateInPast, (await service.CreateBookingAsync(Request(1, Today.AddDays(-1), Cbc))).FailureReason);
        Assert.Equal(BookingFailureReason.ServiceNotFound, (await service.CreateBookingAsync(Request(1, Tomorrow, 77))).FailureReason);

        AssertNothingPersisted();
    }

    [Fact]
    public async Task BR03_BookingForToday_IsAccepted()
    {
        var result = await _env.CreateBookingService().CreateBookingAsync(Request(1, Today, Cbc));
        Assert.True(result.IsSuccess, result.Message);
    }

    // ---------------------------------------------------------------- AC-04
    [Fact]
    public async Task AC04_StaleAvailability_IsRevalidatedAtConfirmation()
    {
        var service = _env.CreateBookingService();
        Assert.True((await service.CreateBookingAsync(Request(1, Tomorrow, Ecg))).IsSuccess);   // ECG: 1 left

        // Staff A's screen shows one ECG slot remaining...
        var displayed = (await _env.CreateAvailabilityService().GetAvailabilityAsync(Tomorrow)).Single(a => a.ServiceId == Ecg);
        Assert.Equal(1, displayed.Remaining);

        // ...but staff B takes it before staff A confirms.
        Assert.True((await service.CreateBookingAsync(Request(2, Tomorrow, Ecg))).IsSuccess);

        // Staff A confirms using the stale information: it must be refused.
        var result = await service.CreateBookingAsync(Request(3, Tomorrow, Ecg));

        Assert.False(result.IsSuccess);
        Assert.Equal(BookingFailureReason.CapacityExceeded, result.FailureReason);
        Assert.Equal(2, _env.CountRows("BookingItems"));   // never above the capacity of 2
    }

    // ---------------------------------------------------------------- AC-05
    [Fact]
    public async Task AC05_DatabaseFailureMidWrite_LeavesNoPartialBooking()
    {
        var failing = new FailOnBookingItemInsertInterceptor();

        var result = await _env.CreateBookingService(failing).CreateBookingAsync(Request(1, Tomorrow, Cbc, Urinalysis, Ecg));

        Assert.True(failing.FailureCount > 0, "the simulated failure should have been triggered");
        Assert.False(result.IsSuccess);
        Assert.Equal(BookingFailureReason.PersistenceError, result.FailureReason);

        // The booking header was written inside the transaction before the failure; it must be gone.
        Assert.Equal(0, _env.CountRows("Bookings"));
        Assert.Equal(0, _env.CountRows("BookingItems"));

        // No capacity was consumed, and the database is still usable afterwards.
        var availability = await _env.CreateAvailabilityService().GetAvailabilityAsync(Tomorrow);
        Assert.All(availability, a => Assert.Equal(a.DailyCapacity, a.Remaining));

        var retry = await _env.CreateBookingService().CreateBookingAsync(Request(1, Tomorrow, Cbc, Urinalysis, Ecg));
        Assert.True(retry.IsSuccess, retry.Message);
        Assert.Equal(1, _env.CountRows("Bookings"));
        Assert.Equal(3, _env.CountRows("BookingItems"));
    }

    // ---------------------------------------------------------------- AC-06
    [Fact]
    public async Task AC06_ConfirmedBookings_SurviveARestart()
    {
        var created = await _env.CreateBookingService().CreateBookingAsync(Request(2, Tomorrow, Cbc, ChestXRay));
        Assert.True(created.IsSuccess, created.Message);

        // "Restart": nothing is shared with the code above except the database file.
        var restartedQueries = _env.CreateQueryService();
        var bookings = await restartedQueries.GetBookingsAsync();

        var summary = Assert.Single(bookings);
        Assert.Equal("Juan Dela Cruz", summary.PatientName);
        Assert.Equal(2, summary.ServiceCount);

        var detail = await restartedQueries.GetBookingDetailAsync(summary.Id);
        Assert.Equal(new[] { "Chest X-Ray", "Complete Blood Count" }, detail!.Services);

        var availability = await _env.CreateAvailabilityService().GetAvailabilityAsync(Tomorrow);
        Assert.Equal(4, availability.Single(a => a.ServiceId == Cbc).Remaining);
    }

    // ------------------------------------------------- database-level safeguards
    [Fact]
    public async Task Database_RejectsABookingForAnUnknownPatient()
    {
        await using var db = new TestDbContextFactory(_env.DatabasePath).CreateDbContext();
        db.Bookings.Add(new Booking(99, Tomorrow, DateTime.UtcNow, new[] { Cbc }));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        AssertNothingPersisted();
    }

    private void AssertNothingPersisted()
    {
        Assert.Equal(0, _env.CountRows("Bookings"));
        Assert.Equal(0, _env.CountRows("BookingItems"));
    }
}
