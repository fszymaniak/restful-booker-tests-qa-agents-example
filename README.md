# restful-booker test automation

Automated API and UI tests for two public practice applications by Mark Winteringham:

| System under test | What is tested | Docs |
|---|---|---|
| **restful-booker** API | every endpoint: auth, booking CRUD, filters, content types, auth methods, error handling | [apidoc](https://restful-booker.herokuapp.com/apidoc/index.html) |
| **restful-booker-platform** UI ("Shady Meadows B&B") | room reservation, contact form, admin login, room management, admin inbox | [automationintesting.online](https://automationintesting.online) |

restful-booker itself has no user interface, so the UI suites target restful-booker-platform, its sibling demo with a real front end.

## Layout

One folder per language and stack, each self-contained, each with its own CI workflow:

```
.
├── .github/workflows/
│   └── dotnet-tests.yml     # runs when dotnet/** changes, or on demand
├── docs/
│   └── known-bugs.md        # defects found in the systems under test (shared by all stacks)
├── dotnet/                  # C# / NUnit / Playwright for .NET     → see dotnet/README.md
├── typescript/              # planned
└── python/                  # planned
```

GitHub only reads workflows from `.github/workflows/` at the repository root, so each stack's pipeline lives there and is scoped to its folder with `paths:` filters.

## Known bugs

The API has a number of real defects. Each one is a GitHub issue labelled `known-bug`, and the tests that pin it down carry the `KnownBug` category. See [docs/known-bugs.md](docs/known-bugs.md) for what they are and how the tests treat them.

## Things to know about the systems under test

- Both are **shared public demos**: other people create, change and delete data at the same time, and the data is reset regularly. Every test creates its own uniquely named data and never relies on fixed ids.
- The API runs on Heroku and can be slow on its first request; the suites wake it up before testing.
