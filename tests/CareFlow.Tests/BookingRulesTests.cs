using CareFlow.Domain;
using Xunit;

namespace CareFlow.Tests;

/// <summary>Pure business-rule tests: no database involved.</summary>
public class BookingRulesTests
{
    private static readonly DateOnly Today = new(2026, 11, 20);

    [Fact]
    public void OneToThreeDistinctServicesOnFutureDate_IsValid()
    {
        Assert.Equal(BookingFailureReason.None, BookingRules.ValidateRequest(Today.AddDays(1), Today, new[] { 1 }));
        Assert.Equal(BookingFailureReason.None, BookingRules.ValidateRequest(Today.AddDays(1), Today, new[] { 1, 2, 3 }));
    }

    [Fact]
    public void NoServices_IsRejected() =>
        Assert.Equal(BookingFailureReason.NoServicesSelected, BookingRules.ValidateRequest(Today, Today, Array.Empty<int>()));

    [Fact]
    public void MoreThanThreeServices_IsRejected() =>
        Assert.Equal(BookingFailureReason.TooManyServices, BookingRules.ValidateRequest(Today, Today, new[] { 1, 2, 3, 4 }));

    [Fact]
    public void RepeatedService_IsRejected() =>
        Assert.Equal(BookingFailureReason.DuplicateServices, BookingRules.ValidateRequest(Today, Today, new[] { 2, 2 }));

    [Fact]
    public void DateBeforeToday_IsRejected() =>
        Assert.Equal(BookingFailureReason.DateInPast, BookingRules.ValidateRequest(Today.AddDays(-1), Today, new[] { 1 }));

    [Fact]
    public void DateEqualToToday_IsAccepted() =>
        Assert.Equal(BookingFailureReason.None, BookingRules.ValidateRequest(Today, Today, new[] { 1 }));

    [Theory]
    [InlineData(2, 0, true)]
    [InlineData(2, 1, true)]
    [InlineData(2, 2, false)]
    [InlineData(2, 3, false)]
    public void Capacity_IsAvailableOnlyBelowTheDailyLimit(int capacity, int booked, bool expected) =>
        Assert.Equal(expected, BookingRules.HasCapacity(capacity, booked));

    [Fact]
    public void Booking_CannotBeBuiltWithTooManyServices() =>
        Assert.Throws<InvalidOperationException>(() =>
            new Booking(1, Today, DateTime.UtcNow, new[] { 1, 2, 3, 4 }));
}
