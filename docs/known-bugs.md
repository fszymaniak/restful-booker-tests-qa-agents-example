# Known bugs of the systems under test

Defects found in [restful-booker](https://restful-booker.herokuapp.com/apidoc/index.html) (API) and [restful-booker-platform](https://automationintesting.online) (UI) while writing these suites. Each was reproduced against the live services (#1–#12 on 2026-12-05, #5 re-diagnosed and #14–#18 found in the follow-up review, #36 on 2026-12-24 while porting the API tests to TypeScript).

The pinned local containers from `sut/` reproduce all of them too: every KnownBug test passes against them (checked 2026-12-05).

They are tracked as GitHub issues with the `known-bug` label. These are bugs in third-party demos that this repository cannot fix; the issues exist to document them and to link them to the tests.

## How the tests treat them

A test for a known bug asserts the **current, wrong** behaviour and carries the `KnownBug` category plus a link to its issue. Where it makes sense, the same test also checks the part that works (a control), so the pin cannot pass for the wrong reason. It stays green while the bug exists and turns **red when the bug is fixed**. A red KnownBug test therefore means: close the issue and rewrite the test to expect the correct behaviour.

Run or skip them with a test filter, e.g. `dotnet test --filter TestCategory!=KnownBug` or `npx playwright test --grep-invert @known-bug`.

Behaviour that looks odd but is **documented** is not listed here and is tested as correct: `GET /ping` and `DELETE /booking/:id` answering `201 Created`.

## List

| # | System | Where | Bug |
|---|---|---|---|
| [1](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/1) | restful-booker API | `GET /booking` | GET /booking?checkin= leaves out bookings that check in on that date |
| [2](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/2) | restful-booker API | `GET /booking` | GET /booking?checkout= applies <= instead of the documented >= |
| [3](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/3) | restful-booker API | `GET /booking` | GET /booking with an invalid date filter returns 500 |
| [4](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/4) | restful-booker API | `POST /booking` | POST /booking with missing required fields returns 500 |
| [5](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/5) | restful-booker API | `POST /booking` | POST /booking with Accept: application/x-www-form-urlencoded answers "formurlencoded is not a function", yet stores the booking |
| [6](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/6) | restful-booker API | `POST /booking` | totalprice with decimals is silently truncated |
| [7](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/7) | restful-booker API | `POST /booking` | Non-numeric totalprice is accepted and stored as null |
| [8](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/8) | restful-booker API | `POST /booking` | Invalid booking date is accepted and stored as "0NaN-aN-aN" |
| [9](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/9) | restful-booker API | `POST /booking` | A booking whose checkout is before its checkin is accepted |
| [10](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/10) | restful-booker API | `PUT/PATCH/DELETE /booking/:id` | PUT, PATCH and DELETE on a booking that does not exist return 405 instead of 404 |
| [11](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/11) | restful-booker API | `POST /auth` | POST /auth with bad credentials returns 200 OK |
| [12](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/12) | restful-booker API | `POST /booking` | POST /booking with Content-Type "text/xml; charset=utf-8" returns 500 |
| [14](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/14) | restful-booker API | `POST /booking` | POST /booking with an unsupported Accept answers 418 I'm a Teapot, yet stores the booking |
| [15](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/15) | restful-booker API | `GET/POST /booking (XML)` | XML responses are sent with Content-Type text/html |
| [16](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/16) | restful-booker API | `POST /booking (XML)` | depositpaid=false sent as XML is stored as true |
| [17](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/17) | restful-booker-platform UI | `/reservation/{id} price summary` | Price summary for a one-night stay reads "1 nights" |
| [18](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/18) | restful-booker-platform UI | `/reservation/{id} booking form` | Booking dates that are already taken crashes the reservation page |
| [36](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/36) | restful-booker API | `POST /booking (form-urlencoded)` | depositpaid=false sent as a form-urlencoded body is stored as true |

## Details

### 1. GET /booking?checkin= leaves out bookings that check in on that date

**System:** restful-booker API, `GET /booking`

**Documentation:** `checkin` — "Return bookings that have a checkin date greater than or equal to the set checkin date."

**Steps:**

1. Create a booking with `checkin` = `2031-03-10`.
2. `GET /booking?lastname=<its lastname>&checkin=2031-03-10`

**Expected:** The booking is in the list (checkin >= 2031-03-10).

**Actual:** `[]` — the filter behaves like `>` instead of `>=`.

**Tests (.NET):** `GetBookingIdsTests.GetBookingIds_ByCheckinEqualToBookingCheckin_ExcludesBooking_InsteadOfIncluding`

**Tests (TypeScript):** `tests/api/booking-ids.spec.ts` › `GET /booking › checkin filter › on the checkin day excludes the booking instead of including it`

### 2. GET /booking?checkout= applies <= instead of the documented >=

**System:** restful-booker API, `GET /booking`

**Documentation:** `checkout` — "Return bookings that have a checkout date greater than or equal to the set checkout date."

**Steps:**

1. Create a booking with `checkout` = `2031-03-20`.
2. `GET /booking?lastname=<its lastname>&checkout=2031-03-19`
3. `GET /booking?lastname=<its lastname>&checkout=2031-03-21`

**Expected:** Step 2 returns the booking, step 3 does not.

**Actual:** Step 2 returns `[]`, step 3 returns the booking: the comparison is inverted.

**Tests (.NET):** `GetBookingIdsTests.GetBookingIds_ByCheckout_AppliesLessOrEqual_InsteadOfGreaterOrEqual`

**Tests (TypeScript):** `tests/api/booking-ids.spec.ts` › `GET /booking › checkout filter › applies <= instead of the documented >=`

### 3. GET /booking with an invalid date filter returns 500

**System:** restful-booker API, `GET /booking`

**Documentation:** "Format must be CCYY-MM-DD" — no error response is documented.

**Steps:**

`GET /booking?checkin=not-a-date`

**Expected:** `400 Bad Request` (client error).

**Actual:** `500 Internal Server Error`.

**Tests (.NET):** `GetBookingIdsTests.GetBookingIds_WithInvalidDateFilter_Returns500_InsteadOf400`

**Tests (TypeScript):** `tests/api/booking-ids.spec.ts` › `GET /booking › an invalid date filter returns 500 instead of 400`

### 4. POST /booking with missing required fields returns 500

**System:** restful-booker API, `POST /booking`

**Documentation:** firstname, lastname, totalprice, depositpaid and bookingdates are required body fields.

**Steps:**

`POST /booking` with `Content-Type: application/json` and body `{"firstname":"Jim"}` (also `{}`, or a body without `bookingdates`).

**Expected:** `400 Bad Request` naming the missing fields.

**Actual:** `500 Internal Server Error`.

**Tests (.NET):** `CreateBookingTests.CreateBooking_WithOnlyFirstname_Returns500_InsteadOf400, CreateBooking_WithEmptyObject_Returns500_InsteadOf400, CreateBooking_WithoutBookingDates_Returns500_InsteadOf400`

**Tests (TypeScript):** `tests/api/create-booking.spec.ts` › `POST /booking, invalid bookings › with only a first name, returns 500 instead of 400` (+ an empty object, no booking dates)

### 5. POST /booking with Accept: application/x-www-form-urlencoded answers "formurlencoded is not a function", yet stores the booking

**System:** restful-booker API, `POST /booking`

**Documentation:** The "URL Response" example of CreateBooking documents URL-encoded responses.

**Steps:**

1. `POST /booking` with a valid body (JSON or form-urlencoded) and `Accept: application/x-www-form-urlencoded`.
2. `GET /booking?lastname=<that lastname>`

**Expected:** Step 1 returns `200 OK` with the created booking, URL-encoded.

**Actual:** Step 1 returns `200 OK` with the plain-text body `formurlencoded is not a function`; step 2 shows the booking WAS stored. The client is told nothing usable about a write that happened. (A form-urlencoded request body with `Accept: application/json` works.)

**Tests (.NET):** `CreateBookingTests.CreateBooking_WithFormUrlEncodedAccept_ReturnsErrorText_ButStoresTheBooking`

**Tests (TypeScript):** `tests/api/create-booking.spec.ts` › `POST /booking, other request formats › Accept: form-urlencoded answers an error text, yet stores the booking`

### 6. totalprice with decimals is silently truncated

**System:** restful-booker API, `POST /booking`

**Documentation:** `totalprice` is documented as `Number`.

**Steps:**

`POST /booking` with `"totalprice": 10.75`.

**Expected:** `10.75` is stored, or the request is rejected if only integers are allowed.

**Actual:** `10` is stored and returned, without any warning.

**Tests (.NET):** `CreateBookingTests.CreateBooking_WithDecimalPrice_TruncatesIt_InsteadOfStoringIt`

**Tests (TypeScript):** `tests/api/create-booking.spec.ts` › `POST /booking, invalid bookings › a decimal price is truncated instead of stored`

### 7. Non-numeric totalprice is accepted and stored as null

**System:** restful-booker API, `POST /booking`

**Documentation:** `totalprice` is documented as `Number`.

**Steps:**

`POST /booking` with `"totalprice": "abc"`.

**Expected:** `400 Bad Request`.

**Actual:** `200 OK`; the booking is created with `"totalprice": null`.

**Tests (.NET):** `CreateBookingTests.CreateBooking_WithNonNumericPrice_StoresNull_InsteadOfRejecting`

**Tests (TypeScript):** `tests/api/create-booking.spec.ts` › `POST /booking, invalid bookings › a non-numeric price is stored as null instead of rejected`

### 8. Invalid booking date is accepted and stored as "0NaN-aN-aN"

**System:** restful-booker API, `POST /booking`

**Documentation:** `bookingdates.checkin` / `checkout` are documented as `Date`.

**Steps:**

`POST /booking` with `"checkin": "not-a-date"`.

**Expected:** `400 Bad Request`.

**Actual:** `200 OK`; the stored checkin is `"0NaN-aN-aN"`.

**Tests (.NET):** `CreateBookingTests.CreateBooking_WithInvalidDate_StoresNaNDate_InsteadOfRejecting`

**Tests (TypeScript):** `tests/api/create-booking.spec.ts` › `POST /booking, invalid bookings › an invalid date is stored as "0NaN-aN-aN" instead of rejected`

### 9. A booking whose checkout is before its checkin is accepted

**System:** restful-booker API, `POST /booking`

**Documentation:** Not stated; a stay that ends before it starts is not a valid booking.

**Steps:**

`POST /booking` with `checkin` = `2030-01-10`, `checkout` = `2030-01-01`.

**Expected:** `400 Bad Request`.

**Actual:** `200 OK`; the booking is stored.

**Tests (.NET):** `CreateBookingTests.CreateBooking_WithCheckoutBeforeCheckin_IsStoredAsSent_InsteadOfRejected`

**Tests (TypeScript):** `tests/api/create-booking.spec.ts` › `POST /booking, invalid bookings › a checkout before the checkin is stored as sent instead of rejected`

### 10. PUT, PATCH and DELETE on a booking that does not exist return 405 instead of 404

**System:** restful-booker API, `PUT/PATCH/DELETE /booking/:id`

**Documentation:** No error response is documented; GET of the same id returns 404.

**Steps:**

With valid auth: `PUT /booking/2147483647`, `PATCH /booking/2147483647`, or `DELETE` an already deleted booking.

**Expected:** `404 Not Found`, consistent with GET.

**Actual:** `405 Method Not Allowed` — which wrongly says the method is not supported.

**Tests (.NET):** `UpdateBookingTests.UpdateBooking_ThatDoesNotExist_Returns405_InsteadOf404, PartialUpdateBookingTests.PartialUpdate_ThatDoesNotExist_Returns405_InsteadOf404, DeleteBookingTests.DeleteBooking_Twice_SecondReturns405_InsteadOf404`

**Tests (TypeScript):** `tests/api/update-booking.spec.ts`, `tests/api/partial-update-booking.spec.ts` › `… of a booking that does not exist, returns 405 instead of 404`; `tests/api/booking.spec.ts` › `DELETE /booking/:id › twice, the second answers 405 instead of 404`

### 11. POST /auth with bad credentials returns 200 OK

**System:** restful-booker API, `POST /auth`

**Documentation:** Only the success response is documented.

**Steps:**

`POST /auth` with `{"username":"admin","password":"wrong"}` (or an unknown user, or `{}`).

**Expected:** `401 Unauthorized`.

**Actual:** `200 OK` with `{"reason":"Bad credentials"}`; clients must parse the body to detect a failed login.

**Tests (.NET):** `AuthTests.CreateToken_WithWrongPassword_Returns200WithReason_InsteadOf401 (+ unknown user, empty credentials)`

**Tests (TypeScript):** `tests/api/auth.spec.ts` › `POST /auth › wrong password returns 200 with a reason instead of 401 (+ unknown user, empty credentials)`

### 12. POST /booking with Content-Type "text/xml; charset=utf-8" returns 500

**System:** restful-booker API, `POST /booking`

**Documentation:** CreateBooking documents XML bodies with `Content-Type: text/xml`.

**Steps:**

Send the documented XML example body twice: once with `Content-Type: text/xml`, once with `Content-Type: text/xml; charset=utf-8`.

**Expected:** Both create the booking: the charset parameter is standard and many HTTP clients add it by default.

**Actual:** The first returns `200`, the second `500 Internal Server Error`.

**Tests (.NET):** `CreateBookingTests.CreateBooking_WithXmlAndCharsetParameter_Returns500_InsteadOfCreating`

**Tests (TypeScript):** `tests/api/xml.spec.ts` › `POST /booking as XML › with "text/xml; charset=utf-8" returns 500 instead of creating`

### 14. POST /booking with an unsupported Accept answers 418 I'm a Teapot, yet stores the booking

**System:** restful-booker API, `POST /booking`

**Documentation:** Supported response formats are JSON, XML and URL-encoded; nothing is documented for other Accept values.

**Steps:**

1. `POST /booking` with a valid JSON body and `Accept: text/plain`.
2. `GET /booking?lastname=<that lastname>`

**Expected:** Either `406 Not Acceptable` with nothing stored, or the booking created and returned in a supported format.

**Actual:** Step 1 returns `418 I'm a Teapot`; step 2 shows the booking WAS stored. The client sees an error for a write that happened, and a retry creates a duplicate.

**Tests (.NET):** `CreateBookingTests.CreateBooking_WithUnsupportedAccept_Returns418_ButStoresTheBooking`

**Tests (TypeScript):** `tests/api/create-booking.spec.ts` › `POST /booking, other request formats › an unsupported Accept answers 418, yet stores the booking`

### 15. XML responses are sent with Content-Type text/html

**System:** restful-booker API, `GET/POST /booking (XML)`

**Documentation:** With `Accept: application/xml` the documented response is an XML document.

**Steps:**

`GET /booking/<id>` with `Accept: application/xml` (the same happens for `POST /booking`).

**Expected:** `Content-Type: application/xml` (or `text/xml`).

**Actual:** The body is XML, but `Content-Type: text/html; charset=utf-8`. Clients that pick a parser by content type treat it as HTML.

**Tests (.NET):** `GetBookingTests.GetBooking_AsXml_IsLabelledTextHtml_InsteadOfXml`

**Tests (TypeScript):** `tests/api/xml.spec.ts` › `XML responses › of GET and POST are labelled text/html instead of XML`

### 16. depositpaid=false sent as XML is stored as true

**System:** restful-booker API, `POST /booking (XML)`

**Documentation:** `depositpaid` is a Boolean; CreateBooking documents XML request bodies.

**Steps:**

`POST /booking` with `Content-Type: text/xml` and `<depositpaid>false</depositpaid>` (also `0`).

**Expected:** The booking is stored with `"depositpaid": false`, as it is when the same booking is sent as JSON.

**Actual:** It is stored with `"depositpaid": true`. Every XML value becomes true.

**Tests (.NET):** `CreateBookingTests.CreateBooking_WithXmlDepositPaidFalse_StoresTrue_InsteadOfFalse`

**Tests (TypeScript):** `tests/api/xml.spec.ts` › `POST /booking as XML › depositpaid=false is stored as true`

### 17. Price summary for a one-night stay reads "1 nights"

**System:** restful-booker-platform UI, `/reservation/{id} price summary`

**Documentation:** Not documented; plain English grammar.

**Steps:**

Open `https://automationintesting.online/reservation/1?checkin=<d>&checkout=<d+1>`.

**Expected:** "£100 x 1 night".

**Actual:** "£100 x 1 nights".

**Tests (.NET):** `ReservationTests.PriceSummary_ForOneNight_SaysNights_InsteadOfNight (UI)`

**Tests (TypeScript):** `tests/ui/reservation.spec.ts` › `price summary › for one night, says "1 nights" instead of "1 night"`

### 18. Booking dates that are already taken crashes the reservation page

**System:** restful-booker-platform UI, `/reservation/{id} booking form`

**Documentation:** Not documented; a refused booking should be explained to the guest.

**Steps:**

1. Book a room for some dates through the reservation page.
2. Book the same room for the same dates again.

**Expected:** The guest sees a message that the dates are not available.

**Actual:** The backend correctly answers `409 {"error":"Failed to create booking"}`, but the page throws `Cannot read properties of undefined (reading 'length')` and shows "This page couldn't load".

**Tests (.NET):** `ReservationTests.ReserveRoom_ForDatesAlreadyBooked_IsRefused_ButThePageCrashes (UI)`

**Tests (TypeScript):** `tests/ui/reservation.spec.ts` › `booking a room › for dates already booked, is refused by the backend but crashes the page`

### 36. depositpaid=false sent as a form-urlencoded body is stored as true

**System:** restful-booker API, `POST /booking (form-urlencoded)`

**Documentation:** `depositpaid` is a Boolean; CreateBooking documents URL-encoded request bodies.

**Steps:**

`POST /booking` with `Content-Type: application/x-www-form-urlencoded`, `Accept: application/json` and `depositpaid=false` (also `0`).

**Expected:** The booking is stored with `"depositpaid": false`, as it is when the same booking is sent as JSON.

**Actual:** It is stored with `"depositpaid": true`. Same symptom as #16 (XML): the value arrives as text and every non-empty value becomes true.

**Tests (.NET):** `CreateBookingTests.CreateBooking_WithFormUrlEncodedDepositPaidFalse_StoresTrue_InsteadOfFalse`

**Tests (TypeScript):** `tests/api/create-booking.spec.ts` › `POST /booking, other request formats › a form-urlencoded body with depositpaid=false is stored as true`
