# Known bugs of the systems under test

Defects found in [restful-booker](https://restful-booker.herokuapp.com/apidoc/index.html) while writing these suites. Each was reproduced against the live service on 2026-12-05.

They are tracked as GitHub issues with the `known-bug` label. These are bugs in a third-party demo that this repository cannot fix; the issues exist to document them and to link them to the tests.

## How the tests treat them

A test for a known bug asserts the **current, wrong** behaviour and carries the `KnownBug` category plus a link to its issue. It stays green while the bug exists and turns **red when the bug is fixed**. A red KnownBug test therefore means: close the issue and rewrite the test to expect the correct behaviour.

Run or skip them with a test filter, e.g. `dotnet test --filter TestCategory!=KnownBug`.

Behaviour that looks odd but is **documented** is not listed here and is tested as correct: `GET /ping` and `DELETE /booking/:id` answering `201 Created`.

## List

| # | Endpoint | Bug | Expected | Actual |
|---|---|---|---|---|
| [1](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/1) | `GET /booking` | GET /booking?checkin= leaves out bookings that check in on that date | The booking is in the list (checkin >= 2031-03-10). | `[]` — the filter behaves like `>` instead of `>=`. |
| [2](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/2) | `GET /booking` | GET /booking?checkout= applies <= instead of the documented >= | Step 2 returns the booking, step 3 does not. | Step 2 returns `[]`, step 3 returns the booking: the comparison is inverted. |
| [3](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/3) | `GET /booking` | GET /booking with an invalid date filter returns 500 | `400 Bad Request` (client error). | `500 Internal Server Error`. |
| [4](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/4) | `POST /booking` | POST /booking with missing required fields returns 500 | `400 Bad Request` naming the missing fields. | `500 Internal Server Error`. |
| [5](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/5) | `POST /booking` | POST /booking with application/x-www-form-urlencoded fails with "formurlencoded is not a function" | `200 OK` with the created booking, URL-encoded. | `200 OK` with body `formurlencoded is not a function`; nothing usable is returned. |
| [6](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/6) | `POST /booking` | totalprice with decimals is silently truncated | `10.75` is stored, or the request is rejected if only integers are allowed. | `10` is stored and returned, without any warning. |
| [7](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/7) | `POST /booking` | Non-numeric totalprice is accepted and stored as null | `400 Bad Request`. | `200 OK`; the booking is created with `"totalprice": null`. |
| [8](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/8) | `POST /booking` | Invalid booking date is accepted and stored as "0NaN-aN-aN" | `400 Bad Request`. | `200 OK`; the stored checkin is `"0NaN-aN-aN"`. |
| [9](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/9) | `POST /booking` | A booking whose checkout is before its checkin is accepted | `400 Bad Request`. | `200 OK`; the booking is stored. |
| [10](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/10) | `PUT/PATCH/DELETE /booking/:id` | PUT, PATCH and DELETE on a booking that does not exist return 405 instead of 404 | `404 Not Found`, consistent with GET. | `405 Method Not Allowed` — which wrongly says the method is not supported. |
| [11](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/11) | `POST /auth` | POST /auth with bad credentials returns 200 OK | `401 Unauthorized`. | `200 OK` with `{"reason":"Bad credentials"}`; clients must parse the body to detect a failed login. |
| [12](https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues/12) | `POST /booking` | POST /booking with Content-Type "text/xml; charset=utf-8" returns 500 | Both create the booking: the charset parameter is standard and many HTTP clients add it by default. | The first returns `200`, the second `500 Internal Server Error`. |

## Details

### 1. GET /booking?checkin= leaves out bookings that check in on that date

**Documentation:** `checkin` — "Return bookings that have a checkin date greater than or equal to the set checkin date."

**Steps:**

1. Create a booking with `checkin` = `2031-03-10`.
2. `GET /booking?lastname=<its lastname>&checkin=2031-03-10`

**Expected:** The booking is in the list (checkin >= 2031-03-10).

**Actual:** `[]` — the filter behaves like `>` instead of `>=`.

**Tests (.NET):** `GetBookingIdsTests.GetBookingIds_ByCheckinEqualToBookingCheckin_ExcludesBooking_InsteadOfIncluding`

### 2. GET /booking?checkout= applies <= instead of the documented >=

**Documentation:** `checkout` — "Return bookings that have a checkout date greater than or equal to the set checkout date."

**Steps:**

1. Create a booking with `checkout` = `2031-03-20`.
2. `GET /booking?lastname=<its lastname>&checkout=2031-03-19`
3. `GET /booking?lastname=<its lastname>&checkout=2031-03-21`

**Expected:** Step 2 returns the booking, step 3 does not.

**Actual:** Step 2 returns `[]`, step 3 returns the booking: the comparison is inverted.

**Tests (.NET):** `GetBookingIdsTests.GetBookingIds_ByCheckoutBeforeBookingCheckout_ExcludesBooking_InsteadOfIncluding, GetBookingIdsTests.GetBookingIds_ByCheckoutAfterBookingCheckout_IncludesBooking_InsteadOfExcluding`

### 3. GET /booking with an invalid date filter returns 500

**Documentation:** "Format must be CCYY-MM-DD" — no error response is documented.

**Steps:**

`GET /booking?checkin=not-a-date`

**Expected:** `400 Bad Request` (client error).

**Actual:** `500 Internal Server Error`.

**Tests (.NET):** `GetBookingIdsTests.GetBookingIds_WithInvalidDateFilter_Returns500_InsteadOf400`

### 4. POST /booking with missing required fields returns 500

**Documentation:** firstname, lastname, totalprice, depositpaid and bookingdates are required body fields.

**Steps:**

`POST /booking` with `Content-Type: application/json` and body `{"firstname":"Jim"}` (also `{}`, or a body without `bookingdates`).

**Expected:** `400 Bad Request` naming the missing fields.

**Actual:** `500 Internal Server Error`.

**Tests (.NET):** `CreateBookingTests.CreateBooking_WithOnlyFirstname_Returns500_InsteadOf400, CreateBooking_WithEmptyObject_Returns500_InsteadOf400, CreateBooking_WithoutBookingDates_Returns500_InsteadOf400`

### 5. POST /booking with application/x-www-form-urlencoded fails with "formurlencoded is not a function"

**Documentation:** The "URLencoded example usage" of CreateBooking documents this content type as supported.

**Steps:**

`POST /booking` with `Content-Type` and `Accept` set to `application/x-www-form-urlencoded` and the documented example body.

**Expected:** `200 OK` with the created booking, URL-encoded.

**Actual:** `200 OK` with body `formurlencoded is not a function`; nothing usable is returned.

**Tests (.NET):** `CreateBookingTests.CreateBooking_WithFormUrlEncoded_Returns200WithServerError_InsteadOfCreating`

### 6. totalprice with decimals is silently truncated

**Documentation:** `totalprice` is documented as `Number`.

**Steps:**

`POST /booking` with `"totalprice": 10.75`.

**Expected:** `10.75` is stored, or the request is rejected if only integers are allowed.

**Actual:** `10` is stored and returned, without any warning.

**Tests (.NET):** `CreateBookingTests.CreateBooking_WithDecimalPrice_TruncatesIt_InsteadOfStoringIt`

### 7. Non-numeric totalprice is accepted and stored as null

**Documentation:** `totalprice` is documented as `Number`.

**Steps:**

`POST /booking` with `"totalprice": "abc"`.

**Expected:** `400 Bad Request`.

**Actual:** `200 OK`; the booking is created with `"totalprice": null`.

**Tests (.NET):** `CreateBookingTests.CreateBooking_WithNonNumericPrice_StoresNull_InsteadOfRejecting`

### 8. Invalid booking date is accepted and stored as "0NaN-aN-aN"

**Documentation:** `bookingdates.checkin` / `checkout` are documented as `Date`.

**Steps:**

`POST /booking` with `"checkin": "not-a-date"`.

**Expected:** `400 Bad Request`.

**Actual:** `200 OK`; the stored checkin is `"0NaN-aN-aN"`.

**Tests (.NET):** `CreateBookingTests.CreateBooking_WithInvalidDate_StoresNaNDate_InsteadOfRejecting`

### 9. A booking whose checkout is before its checkin is accepted

**Documentation:** Not stated; a stay that ends before it starts is not a valid booking.

**Steps:**

`POST /booking` with `checkin` = `2030-01-10`, `checkout` = `2030-01-01`.

**Expected:** `400 Bad Request`.

**Actual:** `200 OK`; the booking is stored.

**Tests (.NET):** `CreateBookingTests.CreateBooking_WithCheckoutBeforeCheckin_IsAccepted_InsteadOfRejected`

### 10. PUT, PATCH and DELETE on a booking that does not exist return 405 instead of 404

**Documentation:** No error response is documented; GET of the same id returns 404.

**Steps:**

With valid auth: `PUT /booking/2147483647`, `PATCH /booking/2147483647`, or `DELETE` an already deleted booking.

**Expected:** `404 Not Found`, consistent with GET.

**Actual:** `405 Method Not Allowed` — which wrongly says the method is not supported.

**Tests (.NET):** `UpdateBookingTests.UpdateBooking_ThatDoesNotExist_Returns405_InsteadOf404, PartialUpdateBookingTests.PartialUpdate_ThatDoesNotExist_Returns405_InsteadOf404, DeleteBookingTests.DeleteBooking_Twice_SecondReturns405_InsteadOf404`

### 11. POST /auth with bad credentials returns 200 OK

**Documentation:** Only the success response is documented.

**Steps:**

`POST /auth` with `{"username":"admin","password":"wrong"}` (or an unknown user, or `{}`).

**Expected:** `401 Unauthorized`.

**Actual:** `200 OK` with `{"reason":"Bad credentials"}`; clients must parse the body to detect a failed login.

**Tests (.NET):** `AuthTests.CreateToken_WithWrongPassword_Returns200WithReason_InsteadOf401 (+ unknown user, empty credentials)`

### 12. POST /booking with Content-Type "text/xml; charset=utf-8" returns 500

**Documentation:** CreateBooking documents XML bodies with `Content-Type: text/xml`.

**Steps:**

Send the documented XML example body twice: once with `Content-Type: text/xml`, once with `Content-Type: text/xml; charset=utf-8`.

**Expected:** Both create the booking: the charset parameter is standard and many HTTP clients add it by default.

**Actual:** The first returns `200`, the second `500 Internal Server Error`.

**Tests (.NET):** `CreateBookingTests.CreateBooking_WithXmlAndCharsetParameter_Returns500_InsteadOfCreating`
