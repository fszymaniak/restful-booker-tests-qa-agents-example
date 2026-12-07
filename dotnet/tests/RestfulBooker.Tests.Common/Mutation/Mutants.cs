using System.Text.Json.Nodes;

namespace RestfulBooker.Tests.Common.Mutation;

/// <summary>
/// The catalog of mutants. Each simulates a plausible defect of the systems under test,
/// or the upstream FIX of a known bug (those must be killed by the KnownBug tests).
/// </summary>
public static class Mutants
{
    public const string EnvironmentVariable = "RB_MUTANT";

    private const string BookingById = @"^/booking/[^/]+$";
    private const string BookingList = @"^/booking$";

    public static IReadOnlyList<Mutant> All { get; } =
    [
        // ---- restful-booker API ---------------------------------------------------------
        new("api-ping-status", "api", "GET /ping answers 200 instead of the documented 201",
            "GET", "^/ping$", Mutant.Status(201, 200)),
        new("api-auth-token-garbled", "api", "POST /auth returns a token that is not accepted",
            "POST", "^/auth$", Mutant.Json(n => { if (n["token"] is not null) { n["token"] = "garbled"; } })),
        new("api-auth-bad-credentials-accepted", "api", "POST /auth hands out a token for bad credentials",
            "POST", "^/auth$", Mutant.Json(n => { if (n["reason"] is not null) { n.AsObject().Remove("reason"); n["token"] = "abc"; } })),
        new("api-get-404-to-200", "api", "GET of a missing booking answers 200 with an empty object",
            "GET", BookingById, Mutant.Status(404, 200, "{}")),
        new("api-get-firstname", "api", "GET /booking/{id} returns a different firstname",
            "GET", BookingById, Mutant.Json(n => n["firstname"] = n["firstname"] + "x")),
        new("api-get-price", "api", "GET /booking/{id} returns totalprice + 1",
            "GET", BookingById, Mutant.Json(n => { if (n["totalprice"] is JsonValue v && v.TryGetValue(out decimal p)) { n["totalprice"] = p + 1; } })),
        new("api-get-deposit", "api", "GET /booking/{id} flips depositpaid",
            "GET", BookingById, Mutant.Json(n => n["depositpaid"] = !(n["depositpaid"]?.GetValue<bool>() ?? false))),
        new("api-get-dates-swapped", "api", "GET /booking/{id} swaps checkin and checkout",
            "GET", BookingById, Mutant.Json(n =>
            {
                var dates = n["bookingdates"]!;
                (dates["checkin"], dates["checkout"]) = (dates["checkout"]!.DeepClone(), dates["checkin"]!.DeepClone());
            })),
        new("api-get-additionalneeds-dropped", "api", "GET /booking/{id} omits additionalneeds",
            "GET", BookingById, Mutant.Json(n => n.AsObject().Remove("additionalneeds"))),
        new("api-get-xml-lastname", "api", "GET /booking/{id} as XML returns a different lastname",
            "GET", BookingById, r => r.Status == 200 && r.Body.StartsWith("<?xml", StringComparison.Ordinal)
                ? r with { Body = r.Body.Replace("<lastname>", "<lastname>x", StringComparison.Ordinal) }
                : null),
        new("api-get-media-type", "api", "GET /booking/{id} labels JSON as text/plain",
            "GET", BookingById, r => r.Status == 200 && r.Body.StartsWith('{') ? r with { MediaType = "text/plain" } : null),
        new("api-list-drops-last", "api", "GET /booking leaves out the last matching booking",
            "GET", BookingList, Mutant.Json(n => { var a = n.AsArray(); if (a.Count > 0) { a.RemoveAt(a.Count - 1); } })),
        new("api-list-adds-stranger", "api", "GET /booking adds a booking that does not match the filter",
            "GET", BookingList, Mutant.Json(n => n.AsArray().Add(new JsonObject { ["bookingid"] = 999_999_999 }))),
        new("api-list-drops-first-of-many", "api", "GET /booking leaves out the first booking when several match",
            "GET", BookingList, Mutant.Json(n => { var a = n.AsArray(); if (a.Count > 1) { a.RemoveAt(0); } })),
        new("api-auth-same-token", "api", "POST /auth always hands out the same token",
            "POST", "^/auth$", Mutant.Json(n => { if (n["token"] is not null) { n["token"] = "fixed-token"; } })),
        new("api-create-echo-differs", "api", "POST /booking echoes a different firstname than it stored",
            "POST", BookingList, Mutant.Json(n => { if (n["booking"] is JsonObject b) { b["firstname"] = b["firstname"] + "x"; } })),
        new("api-update-echo-differs", "api", "PUT /booking/{id} echoes a different lastname than it stored",
            "PUT", BookingById, Mutant.Json(n => n["lastname"] = n["lastname"] + "x")),
        new("api-patch-echo-ignores-change", "api", "PATCH /booking/{id} echoes the old firstname",
            "PATCH", BookingById, Mutant.Json(n => n["firstname"] = "Unchanged")),
        new("api-write-403-to-200", "api", "PUT/PATCH/DELETE without valid auth answer 200",
            "PUT|PATCH|DELETE", BookingById, Mutant.Status(403, 200)),
        new("api-delete-status", "api", "DELETE answers 200 instead of the documented 201",
            "DELETE", BookingById, Mutant.Status(201, 200)),

        // Upstream fixes: a KnownBug test must notice each of these.
        new("api-fix-405-to-404", "api", "FIX of #10: writes to a missing booking answer 404",
            "PUT|PATCH|DELETE", BookingById, Mutant.Status(405, 404, "Not Found")),
        new("api-fix-500-to-400", "api", "FIX of #3, #4, #12: client errors answer 400 instead of 500",
            "GET|POST", "^/booking", Mutant.Status(500, 400, "Bad Request")),
        new("api-fix-bad-credentials-401", "api", "FIX of #11: bad credentials answer 401",
            "POST", "^/auth$", r => r.Status == 200 && r.Body.Contains("\"reason\"", StringComparison.Ordinal) ? r with { Status = 401 } : null),

        // ---- restful-booker-platform UI (responses of /ui-api/* in the browser) ---------
        new("ui-room-price", "ui", "The reservation page gets the room price + 10",
            "GET", @"^/ui-api/room/\d+$", Mutant.Json(n => n["roomPrice"] = n["roomPrice"]!.GetValue<int>() + 10)),
        new("ui-room-features-dropped", "ui", "The public room list shows rooms without their features",
            "GET", "^/ui-api/room$", Mutant.Json(n => { foreach (var room in n["rooms"]!.AsArray()) { room!["features"] = new JsonArray(); } })),
        new("ui-calendar-no-bookings", "ui", "The reservation calendar shows no booked dates",
            "GET", @"^/ui-api/report/room/\d+$", Mutant.Json(n => n.AsArray().Clear())),
        new("ui-booking-refused", "ui", "Every reservation is refused with 409",
            "POST", "^/ui-api/booking$", Mutant.Status(201, 409, """{"error":"Failed to create booking"}""")),
        new("ui-login-rejected", "ui", "Admin login is rejected for valid credentials",
            "POST", "^/ui-api/auth/login$", Mutant.Status(200, 401, "{}")),
        new("ui-message-rejected", "ui", "Sending a valid contact message fails with 500",
            "POST", "^/ui-api/message$", Mutant.Status(200, 500, "{}")),
        new("ui-message-validation-skipped", "ui", "Invalid contact messages are accepted",
            "POST", "^/ui-api/message$", Mutant.Status(400, 200, "{}")),
        new("ui-inbox-empty", "ui", "The admin inbox shows no messages",
            "GET", "^/ui-api/message$", Mutant.Json(n => n["messages"] = new JsonArray())),
        new("ui-rooms-drop-last", "ui", "The room list leaves out the last room",
            "GET", "^/ui-api/room$", Mutant.Json(n => { var a = n["rooms"]!.AsArray(); if (a.Count > 0) { a.RemoveAt(a.Count - 1); } })),
        new("ui-fix-double-booking", "ui", "FIX of #18: a refused booking no longer crashes the page (409 answered as 400 with an error list)",
            "POST", "^/ui-api/booking$", Mutant.Status(409, 400, """["The room dates are either invalid or are already booked for one or more of the dates that you have selected."]""")),
    ];

    /// <summary>The mutant selected through RB_MUTANT, or null for a normal run. An unknown id fails fast.</summary>
    public static Mutant? Active { get; } = Resolve(Environment.GetEnvironmentVariable(EnvironmentVariable));

    public static Mutant? ActiveFor(string suite) =>
        Active is { } mutant && string.Equals(mutant.Suite, suite, StringComparison.Ordinal) ? mutant : null;

    private static Mutant? Resolve(string? id) =>
        string.IsNullOrWhiteSpace(id)
            ? null
            : GeneratedMutants.IsGenerated(id)
                ? GeneratedMutants.Parse(id)
                : All.FirstOrDefault(m => m.Id == id) ?? throw new InvalidOperationException($"Unknown mutant '{id}' in {EnvironmentVariable}.");
}
