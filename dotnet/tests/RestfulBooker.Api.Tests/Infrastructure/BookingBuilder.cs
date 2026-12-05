using System.Globalization;
using RestfulBooker.Api.Client;

namespace RestfulBooker.Api.Tests.Infrastructure;

internal static class BookingBuilder
{
    /// <summary>A valid booking. The last name carries a unique tag, so filtering by it finds only this booking.</summary>
    public static Booking Valid()
    {
        var (checkIn, checkOut) = TestData.FutureStay(nights: 3);
        return new Booking(
            Firstname: TestData.FirstName(),
            Lastname: TestData.UniqueTag(),
            Totalprice: Random.Shared.Next(50, 1000),
            Depositpaid: true,
            Bookingdates: new BookingDates(Date(checkIn), Date(checkOut)),
            Additionalneeds: "Breakfast");
    }

    public static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static DateOnly ParseDate(string date) => DateOnly.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture);
}
