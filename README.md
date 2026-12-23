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
│   ├── dotnet-tests.yml     # runs when dotnet/** changes, or on demand
│   └── typescript-tests.yml # runs when typescript/** changes, or on demand
├── docs/
│   └── known-bugs.md        # defects found in the systems under test (shared by all stacks)
├── sut/
│   └── docker-compose.yml   # pinned local copies of both systems under test (shared by all stacks)
├── dotnet/                  # C# / NUnit / Playwright for .NET     → see dotnet/README.md
├── typescript/              # TypeScript / Playwright Test      → see typescript/README.md
└── python/                  # planned
```

GitHub only reads workflows from `.github/workflows/` at the repository root, so each stack's pipeline lives there and is scoped to its folder with `paths:` filters.

## Known bugs

Both demos have real defects. Each one is a GitHub issue labelled `known-bug`, and the tests that pin it down carry the `KnownBug` category (.NET) or the `@known-bug` tag (TypeScript). See [docs/known-bugs.md](docs/known-bugs.md) for what they are and how the tests treat them.

## Where the tests run

| Target | When | Why |
|---|---|---|
| **local** – containers from [`sut/docker-compose.yml`](sut/docker-compose.yml), images pinned by digest | every push and pull request, and manual runs by default | deterministic: nobody else's data, no cold starts, the same build every time |
| **public** – the live demos | manual runs only (`target: public`) | the only way to notice that the upstream changed or fixed a known bug |

Start the local copies with Docker:

```bash
docker compose -f sut/docker-compose.yml up -d --wait
# restful-booker API: http://localhost:3001   restful-booker-platform UI: http://localhost:8080
```

The public demos are shared: other people create, change and delete data at the same time, and the data is reset regularly. That is why every test creates its own uniquely named data and never relies on fixed ids, which also keeps the tests valid against the local copies.
