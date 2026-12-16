# Assertion libraries: failure messages

A console app that makes the same seven assertions fail in three libraries and writes each message into
[RESULTS.md](RESULTS.md):

- **Shouldly** 4.3, the library this repository's tests use;
- **FluentAssertions 7**, pinned below 8 in `Directory.Packages.props`: 7.x is Apache-2.0, 8.0 and later need a
  commercial licence for commercial use;
- **NUnit constraints** (`Assert.That`), which come with the framework at no extra cost.

The scenarios come from this repository's domain: a wrong status code, a booking that differs in two nested
fields, a filter that misses an id, a reason text one character short, a missing token, and three failures at once.
Each library is used the way its documentation recommends for the case.

```bash
dotnet run --project benchmarks/assertions/Bench.Assertions -c Release -- benchmarks/assertions/RESULTS.md
```

The message is what decides between assertion libraries; speed does not. A failing assertion costs 40–350 µs in every
library, which is noise next to one HTTP call (milliseconds), and a passing one costs less. The timing column is
there only to show that.

## What the messages show

| Case | Shouldly | FluentAssertions 7 | NUnit constraints |
|---|---|---|---|
| Record, plain equality (`ShouldBe`, `Be`, `Is.EqualTo`) | two one-line dumps, no pointer to the difference | two indented dumps, still no pointer | two one-line dumps, no pointer |
| Record, member by member | **first** difference only (`Totalprice`) | **every** difference, with a string diff pointer | **first** difference only, after both dumps |
| Collection misses an item | names the missing `[103]` | counts items; does not name `103` | names `Missing (1): < 103 >` |
| String one character short | character table, hard to read for long strings | index and length, one line | caret under the place where they differ |
| Status code | name only | name and number (`{value: 403}`) | name only |
| Several failures | all three, with the source expressions | all three, one line each | all three, with the source expressions |

- Only FluentAssertions' `BeEquivalentTo` lists every member that differs. Shouldly's `ShouldBeEquivalentTo` and
  NUnit's `UsingPropertiesComparer()` stop at the first one, so a second wrong field shows only after the first is
  fixed.
- FluentAssertions appends its equivalence options ("With configuration: …") to every equivalence failure: about
  ten lines that say nothing about this failure.
- Shouldly and NUnit print the expression from the source (`actual.Totalprice`, `Assert.That(ids, …)`). Shouldly
  reads it from the source file through the PDB, so a build without symbols gives a weaker message.
- NUnit's `Assert.Multiple` is the only one here that does not need a `using` scope or a lambda per condition.

## For this repository

The API tests compared whole bookings with `ShouldBe(expected)`, which on a mismatch gives two long one-line dumps
and leaves the reader to find the difference. They now use `ShouldBeEquivalentTo`, which names the first wrong field.
For `Booking` it is as strict as the record's `Equals`: a nested date, `null` versus an empty string, letter case and
the deposit flag all still fail, and `150m` equals `150.00m` in both.

Listing every wrong field at once would need FluentAssertions 7. Switching libraries for that one gain is not worth it
while each booking has six fields.
