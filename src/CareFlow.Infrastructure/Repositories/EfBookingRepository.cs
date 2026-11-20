using CareFlow.Application.Common;
using CareFlow.Application.Interfaces;
using CareFlow.Domain;
using CareFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CareFlow.Infrastructure.Repositories;

internal sealed class EfBookingRepository : IBookingRepository
{
    private readonly CareFlowDbContext _db;

    public EfBookingRepository(CareFlowDbContext db) => _db = db;

    public async Task<IReadOnlyDictionary<int, int>> GetBookedCountsAsync(
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        // One GROUP BY query: how many confirmed booking items exist per service on that date.
        var rows = await _db.BookingItems
            .AsNoTracking()
            .Where(i => i.Booking.BookingDate == date)
            .GroupBy(i => i.DiagnosticServiceId)
            .Select(g => new { ServiceId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(r => r.ServiceId, r => r.Count);
    }

    public async Task AddAsync(Booking booking, CancellationToken cancellationToken = default)
    {
        // Tracked on purpose: this entity graph (booking + items) is about to be inserted.
        await _db.Bookings.AddAsync(booking, cancellationToken);
    }

    public async Task<IReadOnlyList<BookingSummary>> GetSummariesAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.Bookings
            .AsNoTracking()
            .OrderByDescending(b => b.Id)
            .Select(b => new
            {
                b.Id,
                b.Patient.PatientNumber,
                b.Patient.FullName,
                b.BookingDate,
                ServiceCount = b.Items.Count()
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => new BookingSummary(r.Id, r.PatientNumber, r.FullName, r.BookingDate, r.ServiceCount))
            .ToList();
    }

    public async Task<BookingDetail?> GetDetailAsync(int bookingId, CancellationToken cancellationToken = default)
    {
        var row = await _db.Bookings
            .AsNoTracking()
            .Where(b => b.Id == bookingId)
            .Select(b => new
            {
                b.Id,
                b.Patient.PatientNumber,
                b.Patient.FullName,
                b.BookingDate,
                b.CreatedAtUtc,
                Services = b.Items.Select(i => i.Service.Name).OrderBy(n => n).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        return row is null
            ? null
            : new BookingDetail(row.Id, row.PatientNumber, row.FullName, row.BookingDate, row.CreatedAtUtc, row.Services);
    }
}
