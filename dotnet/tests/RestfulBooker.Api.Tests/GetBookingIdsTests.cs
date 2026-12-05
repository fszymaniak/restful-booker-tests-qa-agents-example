using System.Net;
using RestfulBooker.Api.Client;
using RestfulBooker.Api.Tests.Infrastructure;

namespace RestfulBooker.Api.Tests;

/// <summary>
/// Date filters are always combined with the booking's unique last name,
/// so other users' data on the shared instance cannot affect the result.
/// </summary>
[TestFixture]
[Category("Api")]
public sealed class GetBookingIdsTests : ApiTestBase
{
    [Test]
    [Category("Smoke")]
    public async Task GetBookingIds_WithoutFilter_ContainsANewBooking()
    {
        var created = await CreateBookingAsync();

        var response = await Api.GetBookingIdsAsync();

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.As<BookingId[]>().ShouldContain(new BookingId(created.Bookingid));
    }

    [Test]
    public async Task GetBookingIds_ByFirstAndLastName_ReturnsOnlyThatBooking()
    {
        var created = await CreateBookingAsync();

        var ids = await IdsAsync(new BookingFilter(created.Booking.Firstname, created.Booking.Lastname));

        ids.ShouldBe([created.Bookingid]);
    }

    [Test]
    public async Task GetBookingIds_ByUnknownName_ReturnsEmptyList()
    {
        var ids = await IdsAsync(new BookingFilter(Lastname: "NoSuchGuest" + Guid.NewGuid().ToString("N")));

        ids.ShouldBeEmpty();
    }

    [Test]
    public async Task GetBookingIds_ByCheckinBeforeBookingCheckin_IncludesBooking()
    {
        var created = await CreateBookingAsync();
        var checkIn = BookingBuilder.ParseDate(created.Booking.Bookingdates.Checkin);

        var ids = await IdsAsync(new BookingFilter(Lastname: created.Booking.Lastname, Checkin: BookingBuilder.Date(checkIn.AddDays(-1))));

        ids.ShouldContain(created.Bookingid);
    }

    [Test]
    public async Task GetBookingIds_ByCheckinAfterBookingCheckin_ExcludesBooking()
    {
        var created = await CreateBookingAsync();
        var checkIn = BookingBuilder.ParseDate(created.Booking.Bookingdates.Checkin);

        var ids = await IdsAsync(new BookingFilter(Lastname: created.Booking.Lastname, Checkin: BookingBuilder.Date(checkIn.AddDays(1))));

        ids.ShouldNotContain(created.Bookingid);
    }

    [Test]
    [KnownBug(Issues.CheckinFilterExcludesSameDay)]
    [Description("Docs: checkin filter returns bookings with checkin >= the date. A booking checking in ON that date is left out.")]
    public async Task GetBookingIds_ByCheckinEqualToBookingCheckin_ExcludesBooking_InsteadOfIncluding()
    {
        var created = await CreateBookingAsync();

        var ids = await IdsAsync(new BookingFilter(Lastname: created.Booking.Lastname, Checkin: created.Booking.Bookingdates.Checkin));

        ids.ShouldNotContain(created.Bookingid);
    }

    [Test]
    public async Task GetBookingIds_ByCheckoutEqualToBookingCheckout_IncludesBooking()
    {
        var created = await CreateBookingAsync();

        var ids = await IdsAsync(new BookingFilter(Lastname: created.Booking.Lastname, Checkout: created.Booking.Bookingdates.Checkout));

        ids.ShouldContain(created.Bookingid);
    }

    [Test]
    [KnownBug(Issues.CheckoutFilterIsInverted)]
    [Description("Docs: checkout filter returns bookings with checkout >= the date. The API applies <= instead.")]
    public async Task GetBookingIds_ByCheckoutBeforeBookingCheckout_ExcludesBooking_InsteadOfIncluding()
    {
        var created = await CreateBookingAsync();
        var checkOut = BookingBuilder.ParseDate(created.Booking.Bookingdates.Checkout);

        var ids = await IdsAsync(new BookingFilter(Lastname: created.Booking.Lastname, Checkout: BookingBuilder.Date(checkOut.AddDays(-1))));

        ids.ShouldNotContain(created.Bookingid);
    }

    [Test]
    [KnownBug(Issues.CheckoutFilterIsInverted)]
    [Description("Docs: checkout filter returns bookings with checkout >= the date. The API applies <= instead.")]
    public async Task GetBookingIds_ByCheckoutAfterBookingCheckout_IncludesBooking_InsteadOfExcluding()
    {
        var created = await CreateBookingAsync();
        var checkOut = BookingBuilder.ParseDate(created.Booking.Bookingdates.Checkout);

        var ids = await IdsAsync(new BookingFilter(Lastname: created.Booking.Lastname, Checkout: BookingBuilder.Date(checkOut.AddDays(1))));

        ids.ShouldContain(created.Bookingid);
    }

    [Test]
    [KnownBug(Issues.InvalidDateFilterReturns500)]
    public async Task GetBookingIds_WithInvalidDateFilter_Returns500_InsteadOf400()
    {
        var response = await Api.GetBookingIdsAsync(new BookingFilter(Checkin: "not-a-date"));

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
    }

    private static async Task<int[]> IdsAsync(BookingFilter filter)
    {
        var response = await Api.GetBookingIdsAsync(filter);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, response.ToString());
        return [.. response.As<BookingId[]>().Select(b => b.Bookingid)];
    }
}
