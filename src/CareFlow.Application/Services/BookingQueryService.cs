using CareFlow.Application.Common;
using CareFlow.Application.Interfaces;

namespace CareFlow.Application.Services;

/// <summary>Feature D (booking retrieval) plus the patient list used by the booking form.</summary>
public class BookingQueryService
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;

    public BookingQueryService(IUnitOfWorkFactory unitOfWorkFactory) => _unitOfWorkFactory = unitOfWorkFactory;

    public async Task<IReadOnlyList<PatientInfo>> GetPatientsAsync(CancellationToken cancellationToken = default)
    {
        await using var unitOfWork = _unitOfWorkFactory.Create();
        return await unitOfWork.Patients.GetAllAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BookingSummary>> GetBookingsAsync(CancellationToken cancellationToken = default)
    {
        await using var unitOfWork = _unitOfWorkFactory.Create();
        return await unitOfWork.Bookings.GetSummariesAsync(cancellationToken);
    }

    public async Task<BookingDetail?> GetBookingDetailAsync(int bookingId, CancellationToken cancellationToken = default)
    {
        await using var unitOfWork = _unitOfWorkFactory.Create();
        return await unitOfWork.Bookings.GetDetailAsync(bookingId, cancellationToken);
    }
}
