using CareFlow.Application.Common;
using CareFlow.Application.Interfaces;

namespace CareFlow.Application.Services;

/// <summary>Feature A: remaining capacity per service for a date, computed from persisted bookings.</summary>
public class AvailabilityService
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;

    public AvailabilityService(IUnitOfWorkFactory unitOfWorkFactory) => _unitOfWorkFactory = unitOfWorkFactory;

    public async Task<IReadOnlyList<ServiceAvailability>> GetAvailabilityAsync(
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        await using var unitOfWork = _unitOfWorkFactory.Create();

        var services = await unitOfWork.Services.GetAllAsync(cancellationToken);
        var booked = await unitOfWork.Bookings.GetBookedCountsAsync(date, cancellationToken);

        return services
            .Select(s => new ServiceAvailability(s.Id, s.Name, s.DailyCapacity, booked.GetValueOrDefault(s.Id)))
            .ToList();
    }
}
