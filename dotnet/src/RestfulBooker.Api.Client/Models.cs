using System.Text.Json.Serialization;

namespace RestfulBooker.Api.Client;

// Dates stay strings on purpose: the API does not validate them and can return
// values such as "0NaN-aN-aN", which the tests need to see as they are.
public sealed record BookingDates(
    [property: JsonRequired] string Checkin,
    [property: JsonRequired] string Checkout);

public sealed record Booking(
    [property: JsonRequired] string Firstname,
    [property: JsonRequired] string Lastname,
    [property: JsonRequired] decimal? Totalprice,
    [property: JsonRequired] bool Depositpaid,
    [property: JsonRequired] BookingDates Bookingdates,
    string? Additionalneeds = null);

public sealed record CreatedBooking(
    [property: JsonRequired] int Bookingid,
    [property: JsonRequired] Booking Booking);

public sealed record BookingId([property: JsonRequired] int Bookingid);

public sealed record Credentials(string Username, string Password);

/// <summary>POST /auth answers either a token or a reason, never both.</summary>
public sealed record AuthResponse(string? Token = null, string? Reason = null);

/// <summary>Query filters of GET /booking. Dates use the yyyy-MM-dd format.</summary>
public sealed record BookingFilter(
    string? Firstname = null,
    string? Lastname = null,
    string? Checkin = null,
    string? Checkout = null);
