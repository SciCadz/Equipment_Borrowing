using CareFlow.Application.Common;
using CareFlow.Application.Interfaces;
using CareFlow.Domain;

namespace CareFlow.Application.Services;

/// <summary>
/// Creates diagnostic bookings. This class owns the transaction boundary (BR-07) and the
/// business workflow; Views, ViewModels and repositories only do their own jobs.
/// </summary>
public class BookingService
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;
    private readonly TimeProvider _timeProvider;

    public BookingService(IUnitOfWorkFactory unitOfWorkFactory, TimeProvider timeProvider)
    {
        _unitOfWorkFactory = unitOfWorkFactory;
        _timeProvider = timeProvider;
    }

    public async Task<BookingResult> CreateBookingAsync(
        CreateBookingRequest request,
        CancellationToken cancellationToken = default)
    {
        // --- Step 1: rules that need no database (BR-02, BR-03, BR-06). Cheap, so no transaction yet.
        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        var invalid = BookingRules.ValidateRequest(request.BookingDate, today, request.ServiceIds);
        if (invalid != BookingFailureReason.None)
            return BookingResult.Failure(invalid, DescribeFailure(invalid));

        await using var unitOfWork = _unitOfWorkFactory.Create();
        try
        {
            // --- Step 2: open the transaction. Everything from here to Commit is all-or-nothing (BR-07).
            await unitOfWork.BeginTransactionAsync(cancellationToken);

            // BR-01: the patient must exist.
            var patient = await unitOfWork.Patients.GetByIdAsync(request.PatientId, cancellationToken);
            if (patient is null)
                return await RejectAsync(unitOfWork, BookingFailureReason.PatientNotFound, cancellationToken);

            // Every selected service must exist.
            var services = await unitOfWork.Services.GetByIdsAsync(request.ServiceIds, cancellationToken);
            if (services.Count != request.ServiceIds.Count)
                return await RejectAsync(unitOfWork, BookingFailureReason.ServiceNotFound, cancellationToken);

            // BR-08: availability is re-read from the database INSIDE the transaction, at confirmation
            // time. Whatever the screen displayed earlier is ignored.
            var booked = await unitOfWork.Bookings.GetBookedCountsAsync(request.BookingDate, cancellationToken);

            // BR-04 / BR-05: each service needs one free unit. One full service rejects the WHOLE request.
            var unavailable = services
                .Where(s => !BookingRules.HasCapacity(s.DailyCapacity, booked.GetValueOrDefault(s.Id)))
                .Select(s => s.Name)
                .OrderBy(n => n)
                .ToList();

            if (unavailable.Count > 0)
                return await RejectAsync(unitOfWork, BookingFailureReason.CapacityExceeded, cancellationToken, unavailable);

            // --- Step 3: stage the booking header + all its items, then save and commit together.
            var booking = new Booking(
                request.PatientId,
                request.BookingDate,
                _timeProvider.GetUtcNow().UtcDateTime,
                request.ServiceIds);

            await unitOfWork.Bookings.AddAsync(booking, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await unitOfWork.CommitAsync(cancellationToken);

            return BookingResult.Success(
                booking.Id,
                $"Booking #{booking.Id} confirmed for {patient.FullName} on {request.BookingDate:MMMM d, yyyy} " +
                $"({services.Count} service{(services.Count == 1 ? "" : "s")}).");
        }
        catch (OperationCanceledException)
        {
            await TryRollbackAsync(unitOfWork);
            throw;
        }
        catch (Exception ex)
        {
            // BR-07 / BR-10: any failure after the transaction started (insert error, connection
            // problem, ...) rolls everything back and is reported as a failure. Never as success.
            System.Diagnostics.Debug.WriteLine($"CareFlow: booking failed and was rolled back: {ex}");
            await TryRollbackAsync(unitOfWork);
            return BookingResult.Failure(
                BookingFailureReason.PersistenceError,
                DescribeFailure(BookingFailureReason.PersistenceError));
        }
    }

    private static async Task<BookingResult> RejectAsync(
        IUnitOfWork unitOfWork,
        BookingFailureReason reason,
        CancellationToken cancellationToken,
        IReadOnlyList<string>? unavailable = null)
    {
        await unitOfWork.RollbackAsync(cancellationToken);
        var message = reason == BookingFailureReason.CapacityExceeded && unavailable is { Count: > 0 }
            ? $"The booking was not recorded because no capacity remains for: {string.Join(", ", unavailable)}. " +
              "No services from this request were booked."
            : DescribeFailure(reason);
        return BookingResult.Failure(reason, message, unavailable);
    }

    private static async Task TryRollbackAsync(IUnitOfWork unitOfWork)
    {
        try { await unitOfWork.RollbackAsync(CancellationToken.None); }
        catch { /* the transaction is discarded on dispose anyway */ }
    }

    public static string DescribeFailure(BookingFailureReason reason) => reason switch
    {
        BookingFailureReason.PatientNotFound => "The selected patient could not be found.",
        BookingFailureReason.NoServicesSelected => "Select at least one diagnostic service.",
        BookingFailureReason.TooManyServices => $"A booking can include at most {BookingRules.MaxServicesPerBooking} services.",
        BookingFailureReason.DuplicateServices => "The same service cannot be selected more than once.",
        BookingFailureReason.DateInPast => "The booking date cannot be earlier than today.",
        BookingFailureReason.ServiceNotFound => "One of the selected services does not exist.",
        BookingFailureReason.CapacityExceeded => "One or more selected services are fully booked for that date.",
        BookingFailureReason.PersistenceError => "The booking could not be saved because of a database problem. Nothing was recorded; please try again.",
        _ => "The booking could not be completed."
    };
}
