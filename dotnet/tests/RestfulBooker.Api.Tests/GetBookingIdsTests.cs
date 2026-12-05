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
    public async Task GetBookingIds_ByLastnameSharedBySeveralBookings_ReturnsAllOfThem()
    {
        var lastname = TestData.UniqueTag();
        var created = new List<int>();
        foreach (var firstname in new[] { "Ann", "Bob", "Cid" })
        {
            created.Add((await CreateBookingAsync(BookingBuilder.Valid() with { Firstname = firstname, Lastname = lastname })).Bookingid);
        }

        var ids = await IdsAsync(new BookingFilter(Lastname: lastname));

        ids.ShouldBe(created, ignoreOrder: true);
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
        var checkIn = BookingBuilder.ParseDate(created.Booking.Bookingdates.Checkin);

        var dayBefore = await IdsAsync(new BookingFilter(Lastname: created.Booking.Lastname, Checkin: BookingBuilder.Date(checkIn.AddDays(-1))));
        var sameDay = await IdsAsync(new BookingFilter(Lastname: created.Booking.Lastname, Checkin: created.Booking.Bookingdates.Checkin));

        dayBefore.ShouldBe([created.Bookingid], "control: the filter does find the booking");
        sameDay.ShouldBeEmpty();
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
    public async Task GetBookingIds_ByCheckout_AppliesLessOrEqual_InsteadOfGreaterOrEqual()
    {
        var created = await CreateBookingAsync();
        var checkOut = BookingBuilder.ParseDate(created.Booking.Bookingdates.Checkout);

        var dayBefore = await IdsAsync(new BookingFilter(Lastname: created.Booking.Lastname, Checkout: BookingBuilder.Date(checkOut.AddDays(-1))));
        var dayAfter = await IdsAsync(new BookingFilter(Lastname: created.Booking.Lastname, Checkout: BookingBuilder.Date(checkOut.AddDays(1))));

        dayBefore.ShouldBeEmpty("documented >= would include it");
        dayAfter.ShouldBe([created.Bookingid], "documented >= would exclude it");
    }

    [Test]
    [KnownBug(Issues.InvalidDateFilterReturns500)]
    public async Task GetBookingIds_WithInvalidDateFilter_Returns500_InsteadOf400()
    {
        var response = await Api.GetBookingIdsAsync(new BookingFilter(Checkin: "not-a-date"));

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        response.Body.ShouldBe("Internal Server Error");
    }

    [Test]
    public async Task GetBookingIds_ByFirstnameOnly_IncludesBooking()
    {
        var created = await CreateBookingAsync(BookingBuilder.Valid() with { Firstname = TestData.UniqueTag() });

        var ids = await IdsAsync(new BookingFilter(Firstname: created.Booking.Firstname));

        ids.ShouldBe([created.Bookingid]);
    }

    [Test]
    public async Task GetBookingIds_ByCheckinAndCheckoutTogether_IncludesBookingInsideTheRange()
    {
        var created = await CreateBookingAsync();
        var checkIn = BookingBuilder.ParseDate(created.Booking.Bookingdates.Checkin);
        var checkOut = BookingBuilder.ParseDate(created.Booking.Bookingdates.Checkout);

        // Checkout uses the date itself: it is the one value both the documented (>=) and the actual (<=) rule include.
        var ids = await IdsAsync(new BookingFilter(Lastname: created.Booking.Lastname,
            Checkin: BookingBuilder.Date(checkIn.AddDays(-1)), Checkout: BookingBuilder.Date(checkOut)));

        ids.ShouldBe([created.Bookingid]);
    }

    [Test]
    public async Task GetBookingIds_AfterDelete_NoLongerListsBooking()
    {
        var created = await CreateBookingAsync();
        (await Api.DeleteBookingAsync(created.Bookingid, BasicAuth)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var ids = await IdsAsync(new BookingFilter(Lastname: created.Booking.Lastname));

        ids.ShouldBeEmpty();
    }

    private static async Task<int[]> IdsAsync(BookingFilter filter)
    {
        var response = await Api.GetBookingIdsAsync(filter);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, response.ToString());
        return [.. response.As<BookingId[]>().Select(b => b.Bookingid)];
    }
}
