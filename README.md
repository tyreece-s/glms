# Global Logistics Management System (GLMS)

A working ASP.NET Core MVC prototype of an enterprise logistics platform for a fictional company called **TechMove Logistics**. Built for PROG7311 Programming 3A POE P2.

TechMove coordinates international freight. GLMS is the internal tool their logistics team uses to manage clients, contracts, and the service requests that get raised against those contracts. The app demonstrates behavioural design patterns (State, Chain of Responsibility, Strategy), a decorator-wrapped caching layer over an external currency API, and Firebase-backed JWT authentication — all running on .NET 10 with SQL Server.

---

## Demo video

📺 *YouTube link to be added after recording.*

---

## Tech stack

- **.NET 10** — ASP.NET Core MVC with Razor Views
- **Entity Framework Core** — code-first migrations, hybrid Data Annotations + Fluent API
- **SQL Server** — tested against the official `mcr.microsoft.com/mssql/server` Docker image on Apple Silicon, but any SQL Server instance (Windows-hosted, LocalDB, Azure SQL) works via connection string
- **xUnit + Moq + FluentAssertions** — 75 individual tests across the service, pattern, and infrastructure layers
- **Firebase Authentication** (email + password) — via the `Firebase.Auth` NuGet wrapper
- **JWT Bearer tokens** — server-issued, stored in an HttpOnly cookie for Part 2 (ready for part 3; only the cookie-to-header transport needs to change when the app splits into a Web API + separate Client)
- **ExchangeRate-API** — external currency conversion (Pair endpoint, free tier)
- **DotNetEnv** — `.env`-based secret management
- **GitHub Actions** — CI/CD pipeline that runs `dotnet build` and `dotnet test` on every push to `main` and on pull requests

---

## Quick start

```bash
# 1. Clone
git clone <your-fork-url> GLMS

cd GLMS

# 2. Copy the env template and fill in real values
cp .env.example .env
# Open .env and set:
#   SqlServerConnection   — your SQL Server connection string
#   ExchangeRateApiKey    — from exchangerate-api.com (free plan)
#   ExchangeRateBaseUrl   — https://v6.exchangerate-api.com/v6/
#   FirebaseApiKey        — from your Firebase project console
#   GlmsJwtKey            — generate with: openssl rand -base64 32

# 3. Apply database migrations
cd GLMS.Web
dotnet ef database update

# 4. Run
dotnet run
```

The app binds to HTTPS on a local port (usually `https://localhost:5001`) and redirects you to `/Auth/Login` on first visit.

**Database setup note:** This project was developed using SQL Server inside Docker on macOS (Apple Silicon). Any SQL Server instance will work — SQL Server on Windows, LocalDB, Azure SQL, or a Docker container on any OS. Just paste the appropriate connection string into `.env`. Nothing else in the app cares about the host.

---

## Architecture

The app follows a strict layered architecture. Each layer has a single responsibility, and dependencies flow one direction only — views and controllers never reach past the service layer, services never reach past repositories, repositories are the only layer that touches `DbContext`.

```
┌─────────────────────────────────────────────────────────────────┐
│                        PRESENTATION                             │
│  Views (Razor)   ──   ViewModels   ──   Controllers             │
│  — thin, no business logic, no DbContext access                 │
└─────────────────────────────────────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────────┐
│                       APPLICATION                               │
│  Services (business logic, orchestration)                       │
│  ClientService    ContractService    ServiceRequestService      │
│  AuthService      FileStorageService                            │
│                                                                 │
│  Patterns (composed by the services above)                      │
│  State · Chain of Responsibility · Strategy · Decorator         │
│  Singleton (AuthLogger)                                         │
└─────────────────────────────────────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────────┐
│                          DATA                                   │
│  Repositories (IQueryable/LINQ, async CRUD)                     │
│                                                                 │
│  EF Core DbContext (GlmsDbContext)                              │
│    Client ─1..*→ Contract ─1..*→ ServiceRequest                 │
│    User (Firebase UID linked, unique index)                     │
└─────────────────────────────────────────────────────────────────┘
                             │
                             ▼
                          SQL Server
```

Controllers receive a request, call a single service method, act on the `ValidationResult`, and return a view. Services compose the patterns, coordinate repositories, and enforce business rules. Repositories expose only the queries that services need — never raw `DbSet` references.

Authentication middleware sits in front of the whole pipeline. A `FallbackPolicy` marks every controller as requiring authentication unless explicitly tagged `[AllowAnonymous]` (currently only `AuthController` and the public landing page).

---

## Design patterns

Part 1 of this project committed to three behavioural GoF patterns for the core domain. Part 2 adds two more (Decorator and Singleton) where they genuinely solved a problem. Each is briefly described below — the full pattern implementations live under `GLMS.Web/Patterns/`.

### State Pattern — `Patterns/State/`

**Problem solved:** A `Contract` behaves differently at different points in its lifecycle. A Draft contract can't have service requests raised against it. An Active one can. An Expired one can't. An OnHold one can't. Scattering this logic as `if (contract.Status == ...)` checks throughout the codebase would produce the classic "changeable-object-with-many-states" mess.

**Implementation:** `IContractState` is the state interface with `CanCreateServiceRequest()` and `GetStatusName()`. Four concrete states (`DraftState`, `ActiveState`, `ExpiredState`, `OnHoldState`) implement those methods. A static `ContractStateFactory.Create(ContractStatus)` maps the persisted enum to the right state object when a contract is loaded. The contract exposes a `[NotMapped]` `State` property, set by `ContractService` after repository load. Business rules that depend on contract state ask the state object, not the enum.

### Chain of Responsibility — `Patterns/Validation/`

**Problem solved:** Creating a service request has three independent validation rules: the contract must be able to accept requests, any attached file must be a PDF, and the cost must be positive. Jamming those into one method (or into the controller) would violate single-responsibility and make each rule un-reorderable and un-testable. Each rule also needs to short-circuit — if the contract's Expired, there's no point validating the file.

**Implementation:** `IValidationHandler` defines `SetNext()` and `Handle(ValidationContext)`. `BaseValidationHandler` holds the chain-walking boilerplate. Three concrete handlers (`ContractStatusHandler`, `FileTypeHandler`, `CostValidationHandler`) do one check each. `ServiceRequestService` receives them as `IEnumerable<IValidationHandler>` injected by DI in registration order, builds the chain dynamically, and invokes it. Adding a new validation rule means adding one class and one DI line — no changes to the service.

Crucially, `ContractStatusHandler` is where the State and CoR patterns meet: it asks the contract's current `IContractState` whether a service request is allowed, rather than inspecting the enum directly. That single line is the glue that keeps the patterns composable rather than siloed.

### Strategy Pattern — `Patterns/Strategy/`

**Problem solved:** Service requests arrive priced in USD or EUR; TechMove accounts in ZAR. The conversion algorithm is identical (multiply by rate) but which rate applies depends on the source currency. Hard-coding `if (currency == "USD") ...` in the service layer would defeat the pattern's purpose — the whole point of Strategy is that adding a new currency shouldn't touch the consumer.

**Implementation:** `ICurrencyConversionStrategy` declares a `CurrencyCode` property and a `Convert(amount, rate)` method. `UsdToZarStrategy` and `EurToZarStrategy` each identify their own currency code. `ServiceRequestService` receives them as `IEnumerable<ICurrencyConversionStrategy>` and, at construction time, builds a dictionary keyed on `CurrencyCode`. At runtime, the service does `_strategies.TryGetValue(dto.Currency, out var strategy)` — no switch statement, no if-chain. Adding GBP means writing one class and adding one DI registration.

### Decorator Pattern — `Patterns/Strategy/CachedExchangeRateProvider.cs`

**Problem solved:** ExchangeRate-API's free tier allows 1,500 requests per month and refreshes rates once every 24 hours. Hitting the API on every service request creation would burn the quota and be meaninglessly slow (the rate hasn't changed). The caching logic belongs somewhere, but putting it inside the HTTP provider class would smear two responsibilities across one type.

**Implementation:** `ExchangeRateApiProvider` handles the raw HTTP call. `CachedExchangeRateProvider` implements the same `IExchangeRateProvider` interface, wraps an `ExchangeRateApiProvider` instance, and adds `IMemoryCache` with a 1-hour TTL plus stale-cache fallback if the API is unreachable. Both register against the same interface; DI exposes the cached version externally. Services consume `IExchangeRateProvider` without knowing or caring that caching exists — this is the decorator's textbook value proposition.

### Singleton — `Patterns/Singleton/AuthLogger.cs`

**Problem solved:** Authentication failures (invalid credentials, disabled accounts, rate limits) need to be logged to a single file from anywhere in the auth pipeline for post-hoc review. Instantiating a new logger per request would produce file contention; injecting one via DI would work but was deliberately rejected in favour of a textbook GoF Singleton to demonstrate the pattern alongside the three behavioural ones.

**Implementation:** `AuthLogger` is `sealed`, holds a private static instance eagerly initialised, and exposes it via `Instance`. The constructor is private, so no external code can ever instantiate a second one. A single `StreamWriter` with `AutoFlush` writes to `auth_errors.log`. `AuthService` calls `AuthLogger.Instance.LogError(...)` on every Firebase failure.

---

## Authentication and authorisation

Login and registration are handled by `AuthController`, which delegates to `IAuthService`. The service wraps the `Firebase.Auth` NuGet's `FirebaseAuthProvider`, performs the password exchange server-side, and on success issues a JWT signed with HMAC-SHA256.

The JWT carries the Firebase UID as the primary identity claim (`ClaimTypes.NameIdentifier` and a custom `"UserId"` claim, both set to the Firebase UID for Part 3 parity) plus the user's email and username. It's stored in an HttpOnly, Secure, SameSite-Strict cookie named `GLMS_Auth`.

The JWT Bearer middleware in `Program.cs` is configured with a single customisation: an `OnMessageReceived` event that reads the token from the cookie rather than the Authorization header. **That one event handler is the only difference between the Part 2 MVC auth pipeline and a Part 3 API auth pipeline.** Delete it, and the middleware defaults to header-based bearer tokens — the JWT issuance code, validation parameters, claims, and authorisation policy all remain identical.

A `Users` table in the database stores minimal profile data (Firebase UID, email, username, optional display name) keyed by the Firebase UID, with a unique index. This is intentionally over-allocated for Part 2 — the table exists so the app can cheaply add creator tracking, profile editing, or audit trails in Part 3 without a schema migration.

A default `FallbackPolicy` requires authenticated users on every controller; only `AuthController` is marked `[AllowAnonymous]`. Unauthenticated requests to protected routes redirect to `/Auth/Login` rather than returning a 401, keeping the UX server-rendered.

---

## Key features walkthrough

- **Clients** — full CRUD. Deletion is blocked if any contracts reference the client (service-layer guard plus EF Core `OnDelete(DeleteBehavior.Restrict)` as defence in depth).
- **Contracts** — full CRUD, PDF upload for the signed agreement, LINQ-based search by status and date range. Deletion is blocked unless status is `Draft` and the contract has zero service requests. Uploaded PDFs are stored under a UUID filename on disk; the original filename is preserved in the DB and restored on download. Replacing the PDF on an Edit cleans up the old file.
- **Service Requests** — full CRUD. Creation flows through the State + CoR + Strategy pipeline: the contract must be Active, any attached file must be a valid PDF (extension + MIME + magic-byte signature), the cost must be positive. On success, the cached exchange rate provider is consulted, the dictionary-resolved strategy converts to ZAR, and the request is persisted with both currencies plus the rate used at conversion time. Deletion is blocked unless status is `Pending`.
- **Currency conversion** — uses ExchangeRate-API's Pair endpoint (`/pair/USD/ZAR`). Cached with a 1-hour sliding TTL and stale-cache fallback if the API is unreachable at request time. Typed DTO deserialisation via `System.Text.Json` with `[JsonPropertyName]` attributes mapping snake_case JSON to PascalCase properties.
- **File handling** — `FileStorageService` enforces 5 MB max, PDF-only (extension + MIME + PDF magic bytes), case-insensitive, filename sanitisation, path traversal prevention, and auto-recreates the uploads directory if deleted.

---

## Testing

The solution contains a second project, `GLMS.Tests`, with **75 test cases across 12 files**. Coverage is focused on the service layer, the pattern implementations, and the integration points between them — controllers and views are not unit-tested (they are exercised via manual and CI smoke).

### Test file overview

| File | Purpose |
|---|---|
| `FileStorage/FileStorageServiceTests.cs` | Real `FileStorageService` against a temp directory — validation, UUID naming, load, delete. 17 cases. |
| `Strategy/StrategyContractTests.cs` | Reflection-driven contract tests: every registered `ICurrencyConversionStrategy` automatically runs one invariant theory. Adding a currency adds zero test code. |
| `Strategy/CachedExchangeRateProviderTests.cs` | The decorator in isolation with a mocked inner provider — cache hit/miss/eviction, stale-cache fallback. |
| `Strategy/ExchangeRateApiProviderTests.cs` | HTTP transport error handling via `Moq.Protected` on `HttpMessageHandler`. |
| `State/ContractStateTests.cs` | All four states + factory, driven by theories for maintainability. |
| `Validation/ContractStatusHandlerTests.cs` | First CoR handler in isolation — null guards, cross-pattern call into State. |
| `Validation/FileTypeHandlerTests.cs` | Second CoR handler — PDF gate before `FileStorageService` runs. |
| `Validation/CostValidationHandlerTests.cs` | Third CoR handler — zero/negative blocked. |
| `Validation/ValidationChainIntegrationTests.cs` | The full chain wired with `SetNext` — proves rejection at the correct handler and that later handlers never run. |
| `Services/ServiceRequestServiceTests.cs` | The glue layer — real handlers, real strategies, mocked I/O. Covers State + CoR + Strategy interaction, rate provider failure paths, and the delete-guard rule. |
| `Services/ContractServiceTests.cs` | Contract delete-guard rule (pass + block). |
| `Services/ClientServiceTests.cs` | Client delete-guard rule (pass + block). |

### Running tests

```bash
dotnet test
```

### Continuous integration

A GitHub Actions workflow (`.github/workflows/dotnet-tests.yml`) runs `dotnet restore`, `dotnet build`, and `dotnet test` on every push to `main` and on every pull request. The build status is visible in the repository's Actions tab.

---

## Project structure

```
GLMS/
├── GLMS.slnx                          modern XML solution file (.slnx)
├── .github/workflows/dotnet-tests.yml CI/CD pipeline
├── GLMS.Web/                          the MVC application
│   ├── .env.example                   environment template (committed)
│   ├── .env                           real secrets (gitignored)
│   ├── Models/                        EF entities
│   ├── DTOs/                          data transfer objects
│   ├── ViewModels/                    form-bound models with annotations
│   ├── Data/                          GlmsDbContext + EF migrations
│   ├── Repositories/                  data-access layer
│   ├── Services/                      business logic layer
│   ├── Patterns/
│   │   ├── State/                     State pattern
│   │   ├── Validation/                Chain of Responsibility
│   │   ├── Strategy/                  Strategy + Decorator (caching)
│   ├── Utils/
│   │   └── Singleton/                 AuthLogger
│   ├── Controllers/                   thin controllers, call services only
│   ├── Views/                         Razor views
│   └── wwwroot/                       static assets, uploads/ (gitignored)
│
└── GLMS.Tests/                        xUnit project
    ├── GLMS.Tests.csproj
    ├── Services/                      service-layer unit tests
    ├── Strategy/                      strategy/decorator tests
    ├── Validation/                    chain-of-responsibility tests
    ├── State/                         state pattern tests
    └── FileStorage/                   file storage service tests
```

---

## Environment variables

All secrets are read from `.env` via [DotNetEnv](https://github.com/tonerdo/dotnet-env). The `.env.example` file in `GLMS.Web` shows the full schema with placeholders. `.env` is gitignored.

| Variable | Purpose |
|---|---|
| `SqlServerConnection` | ADO.NET connection string |
| `FirebaseApiKey` | From Firebase Console → Project Settings → Web App |
| `GlmsJwtKey` | 32+ byte random string. Generate with `openssl rand -base64 32`. |
| `ExchangeRateApiKey` | From [exchangerate-api.com](https://www.exchangerate-api.com) (free plan) |
| `ExchangeRateBaseUrl` | `https://v6.exchangerate-api.com/v6/` |

---

## Author

**Tyreece Sewbaran** (ST10439074)

---

## References

adegeo (2023). *Asynchronous File I/O - .NET*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/standard/io/asynchronous-file-i-o [Accessed 18 Apr. 2026].

adegeo (n.d.). *File and Stream I/O - .NET*. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/standard/io/ [Accessed 18 Apr. 2026].

ajcvickers (2023a). *DbContext Lifetime, Configuration, and Initialization - EF Core*. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/dbcontext-configuration/ [Accessed 17 Apr. 2026].

ajcvickers (2023b). *Foreign and principal keys in relationships - EF Core*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/modeling/relationships/foreign-and-principal-keys [Accessed 17 Apr. 2026].

alvinashcraft (n.d.). *Maximum Path Length Limitation - Win32 apps*. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/windows/win32/fileio/maximum-file-path-limitation?tabs=registry [Accessed 20 Apr. 2026].

AndriySvyryd (2022). *Keys - EF Core*. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/modeling/keys?tabs=data-annotations [Accessed 17 Apr. 2026].

AndriySvyryd (2023). *Creating and Configuring a Model - EF Core*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/modeling/ [Accessed 17 Apr. 2026].

AndriySvyryd (2025). *Microsoft SQL Server Database Provider - EF Core*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/providers/sql-server/?tabs=dotnet-core-cli%2Csqlserver [Accessed 17 Apr. 2026].

Archiveddocs (2010). *The Repository Pattern*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/previous-versions/msp-n-p/ff649690(v=pandp.10)?redirectedfrom=MSDN [Accessed 18 Apr. 2026].

ardalis (2025). *Unit testing C# code in .NET using dotnet test and xUnit - .NET*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-csharp-with-xunit [Accessed 17 Apr. 2026].

Barbieri, L.E. (2024). *Implementing cache with the Decorator Pattern*. [online] Medium. Available at: https://medium.com/lodgify-technology-blog/implementing-cache-with-the-decorator-pattern-5ae1001d4414 [Accessed 18 Apr. 2026].

BillWagner (n.d.). *Asynchronous programming in C#*. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/csharp/asynchronous-programming/ [Accessed 18 Apr. 2026].

BillWagner (2022). *switch expression - Evaluate a pattern match expression using the `switch` expression - C# reference*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/switch-expression [Accessed 17 Apr. 2026].

BillWagner (n.d.). *virtual - C# Reference*. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/virtual [Accessed 18 Apr. 2026].

damienbod (2025). *Configure JWT bearer authentication in ASP.NET Core*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0 [Accessed 22 Apr. 2026].

Djokic, S. (2024). *Chain of Responsibility Pattern in .NET*. [online] Thecodeman.net. Available at: https://thecodeman.net/posts/chain-responsibility-pattern [Accessed 19 Apr. 2026].

dotnet-bot (2026a). *Guid.NewGuid Method (System)*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/api/system.guid.newguid?view=net-10.0 [Accessed 18 Apr. 2026].

dotnet-bot (2026b). *Queryable.AsQueryable Method (System.Linq)*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/api/system.linq.queryable.asqueryable?view=net-10.0 [Accessed 19 Apr. 2026].

Educationsmediagroup.com. (2020). *Protected members | Unit Testing in C#*. [online] Available at: https://docs.educationsmediagroup.com/unit-testing-csharp/moq/protected-members [Accessed 22 Apr. 2026].

Emrah Kondur (2025). *Mocking Multiple Calls with SetupSequence()*. [online] Medium. Available at: https://medium.com/@ekondur/mocking-multiple-calls-with-setupsequence-6759a074bffd [Accessed 22 Apr. 2026].

Emre Berk Göğer (2025). *Static Factory Methods — An Alternative to Object Creation with Constructors*. [online] Medium. Available at: https://medium.com/@emrbrkg/static-factory-methods-an-alternative-to-object-creation-with-constructors-e8ea8a559eea [Accessed 17 Apr. 2026].

Exchangerate-api.com. (2020). *ExchangeRate-API - Pair Data Request Type Documentation*. [online] Available at: https://www.exchangerate-api.com/docs/pair-conversion-requests [Accessed 18 Apr. 2026].

Fluent Assertions. (2025). *Introduction*. [online] Available at: https://fluentassertions.com/introduction [Accessed 17 Apr. 2026].

Fluent Assertions. (2026). *Exceptions*. [online] Available at: https://fluentassertions.com/exceptions/ [Accessed 17 Apr. 2026].

freeCodeCamp.org. (2024). *What is Mocking? Mocking in .NET Explained With Examples*. [online] Available at: https://www.freecodecamp.org/news/explore-mocking-in-net/ [Accessed 22 Apr. 2026].

Gal Ilinetsky (2022). *Mastering Moq: Essential Mocking Techniques for .NET Automation Testing*. [online] Medium. Available at: https://medium.com/codex/what-can-we-moq-d2d5caa0c8bf [Accessed 20 Apr. 2026].

gewarren (2023). *How to deserialize JSON in C# - .NET*. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/deserialization [Accessed 18 Apr. 2026].

gewarren (2025). *How to customize property names and values with System.Text.Json - .NET*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/customize-properties [Accessed 18 Apr. 2026].

gewarren (2026a). *Dependency injection - .NET*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection/overview [Accessed 18 Apr. 2026].

gewarren (2026b). *Logging in C# - .NET*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/core/extensions/logging/overview?tabs=command-line [Accessed 18 Apr. 2026].

github (2025). *gitignore/Dotnet.gitignore at main · github/gitignore*. [online] GitHub. Available at: https://github.com/github/gitignore/blob/main/Dotnet.gitignore [Accessed 16 Apr. 2026].

Google (2019). *Firebase Authentication | Firebase*. [online] Firebase. Available at: https://firebase.google.com/docs/auth [Accessed 22 Apr. 2026].

Hussien, M.A. (2025). *File Signature Validation in .NET*. [online] Medium. Available at: https://shoogn17.medium.com/file-signature-validation-in-net-8d6eee845342 [Accessed 20 Apr. 2026].

IEvangelist (n.d.). *Assemblies in .NET*. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/standard/assembly/ [Accessed 22 Apr. 2026].

jongalloway (2022). *Part 3: Views and ViewModels*. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/mvc/overview/older-versions/mvc-music-store/mvc-music-store-part-3 [Accessed 20 Apr. 2026].

jpreese (n.d.). *Best practices for writing unit tests - .NET*. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-best-practices [Accessed 18 Apr. 2026].

Kaan Celiker (2024). *Part 3: Building a Multi-Layered Architecture in C# .NET Core for a Film/Series Review Application*. [online] Medium. Available at: https://kaanceliker.medium.com/part-3-building-a-multi-layered-architecture-in-c-net-core-for-a-film-series-review-application-d131d8b23a3e [Accessed 19 Apr. 2026].

kalra, B. (2025). *Understanding Singleton Design Pattern with a Logger Example - Part 1*. [online] DEV Community. Available at: https://dev.to/bhavukkalra/understanding-singleton-design-pattern-with-a-logger-example-4cen [Accessed 22 Apr. 2026].

Kayal, S. (n.d.). *Fundamentals of Unit Testing: Understand AAA in Unit Testing*. [online] www.c-sharpcorner.com. Available at: https://www.c-sharpcorner.com/UploadFile/dacca2/fundamental-of-unit-testing-understand-aaa-in-unit-testing/ [Accessed 20 Apr. 2026].

Khan, A. (2023). *Implementing State Design Pattern in ASP.NET Core Web API with 3-Tier Architecture*. [online] C-sharpcorner.com. Available at: https://www.c-sharpcorner.com/article/implementing-state-design-pattern-in-asp-net-core-web-api-with-3-tier-architectu/ [Accessed 17 Apr. 2026].

Khan, A. (2025). *Preventing Path Traversal and Directory Browsing Attacks in ASP.NET Core*. [online] C-sharpcorner.com. Available at: https://www.c-sharpcorner.com/article/preventing-path-traversal-and-directory-browsing-attacks-in-asp-net-core/ [Accessed 18 Apr. 2026].

Merwan Chinta (2024). *Strategy Pattern .NET (C#)*. [online] Medium. Available at: https://medium.com/codenx/strategy-pattern-net-c-ea0d122f60c4 [Accessed 20 Apr. 2026].

Nuget.org. (2024). *Firebase.Auth 1.0.0*. [online] Available at: https://www.nuget.org/packages/Firebase.Auth [Accessed 22 Apr. 2026].

Oussama Belhadi (2025). *Understanding Controllers, Services, and DTOs in .NET: Simplified*. [online] DEV Community. Available at: https://dev.to/zorous/understanding-controllers-services-and-dtos-in-net-simplified-1n9j [Accessed 19 Apr. 2026].

OWASP (2024). *Path Traversal | OWASP*. [online] owasp.org. Available at: https://owasp.org/www-community/attacks/Path_Traversal [Accessed 18 Apr. 2026].

Rahman, A. (2020). *Test-Driven Development in C# .net*. [online] C-sharpcorner.com. Available at: https://www.c-sharpcorner.com/article/test-driven-development-in-c-sharp-net/ [Accessed 19 Apr. 2026].

Rahman, J. (2023). *Understanding SOLID Principles in .NET (C#): A Practical Guide with Code Examples*. [online] Medium. Available at: https://medium.com/@jeslurrahman/understanding-solid-principles-in-net-c-a-practical-guide-with-code-examples-2e759010974e [Accessed 18 Apr. 2026].

Raza Sherazi (2024). *Implementing a Max File Size Attribute in ASP.NET Core*. [online] Medium. Available at: https://medium.com/@raza.sherazi514/implementing-a-max-file-size-attribute-in-asp-net-core-91b26d9506b4 [Accessed 20 Apr. 2026].

Reddy, J.K. (2025). *Using Enums as Strings in EF Core*. [online] Medium. Available at: https://levelup.gitconnected.com/using-enums-as-strings-in-ef-core-37352f9bb0e8 [Accessed 17 Apr. 2026].

Refactoring Guru (n.d.). *Chain of Responsibility*. [online] refactoring.guru. Available at: https://refactoring.guru/design-patterns/chain-of-responsibility [Accessed 17 Apr. 2026].

Refactoring Guru (n.d.). *Decorator*. [online] refactoring.guru. Available at: https://refactoring.guru/design-patterns/decorator [Accessed 18 Apr. 2026].

Refactoring Guru (2014a). *Design Patterns: Strategy in C#*. [online] Refactoring.guru. Available at: https://refactoring.guru/design-patterns/strategy/csharp/example [Accessed 18 Apr. 2026].

Refactoring Guru (n.d.). *State*. [online] refactoring.guru. Available at: https://refactoring.guru/design-patterns/state [Accessed 17 Apr. 2026].

Refactoring Guru (2014b). *Strategy*. [online] Refactoring.guru. Available at: https://refactoring.guru/design-patterns/strategy [Accessed 17 Apr. 2026].

Rick-Anderson (n.d.). *Create Data Transfer Objects (DTOs)*. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/web-api/overview/data/using-web-api-with-entity-framework/part-5 [Accessed 17 Apr. 2026].

rik (2011). *Determine if a byte[] is a pdf file*. [online] Stack Overflow. Available at: https://stackoverflow.com/questions/6186980/determine-if-a-byte-is-a-pdf-file [Accessed 20 Apr. 2026].

roji (2023a). *Entity Properties - EF Core*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/modeling/entity-properties?tabs=data-annotations%2Cwith-nrt [Accessed 17 Apr. 2026].

roji (2023b). *Indexes - EF Core*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/modeling/indexes?tabs=fluent-api [Accessed 17 Apr. 2026].

Round The Code. (2024). *How to use Moq for mocking objects with xUnit and .NET*. [online] Available at: https://www.roundthecode.com/dotnet-tutorials/moq-mocking-objects-xunit-dotnet [Accessed 18 Apr. 2026].

Round The Code. (2025). *How to use InlineData, MemberData and ClassData in xUnit*. [online] Available at: https://www.roundthecode.com/dotnet-tutorials/how-to-use-inlinedata-memberdata-classdata-xunit [Accessed 22 Apr. 2026].

Saini, K. (2021). *.net Core 5 DropDownList*. [online] C-sharpcorner.com. Available at: https://www.c-sharpcorner.com/article/net-core-5-dropdownlist/ [Accessed 20 Apr. 2026].

SamMonoRT (2020). *Fluent API - Configuring and Mapping Properties and Types - EF6*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/ef6/modeling/code-first/fluent/types-and-properties [Accessed 17 Apr. 2026].

SamMonoRT (2023). *Relationship navigations - EF Core*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/modeling/relationships/navigations [Accessed 17 Apr. 2026].

Singh, A. (2025). *Creating Cookie-Based Authentication and Authorization in .NET Core*. [online] Medium. Available at: https://np4652.medium.com/creating-cookie-based-authentication-and-authorization-in-net-core-4aa25f1e845a [Accessed 22 Apr. 2026].

Singhal, N. (2022). *Mock http request in C# for Unit testing*. [online] Medium. Available at: https://medium.com/@niteshsinghal85/mocking-http-request-in-csharp-unit-testing-c4a7cef21828 [Accessed 22 Apr. 2026].

Smith, C. (2024). *Fluent Assertions in C# Unit Tests*. [online] Medium. Available at: https://csmithblog.medium.com/fluent-assertions-in-c-unit-tests-e6a08b2d9fe7 [Accessed 17 Apr. 2026].

Softinbit (2023). *Factory Method Design Pattern in C#: Creating Objects with Superclass Interface and Subclass*. [online] Medium. Available at: https://blog.devgenius.io/factory-method-design-pattern-in-c-creating-objects-with-superclass-interface-and-subclass-d42d9e7a0a13 [Accessed 18 Apr. 2026].

Software Engineering Stack Exchange. (2011). *C# Unit Testing In A Single Project*. [online] Available at: https://softwareengineering.stackexchange.com/questions/61533/c-unit-testing-in-a-single-project [Accessed 22 Apr. 2026].

Spyros Ponaris (2025). *Understanding the State Pattern*. [online] DEV Community. Available at: https://dev.to/stevsharp/understanding-the-state-pattern-4bf0 [Accessed 17 Apr. 2026].

StephenWalther (2022). *Validating with a Service Layer (C#)*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/mvc/overview/older-versions-1/models-data/validating-with-a-service-layer-cs [Accessed 20 Apr. 2026].

Stonis, M. (2022). *Model-View-ViewModel*. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/architecture/maui/mvvm [Accessed 20 Apr. 2026].

tdykstra (2024a). *Dependency injection in ASP.NET Core*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/fundamentals/dependency-injection?view=aspnetcore-10.0 [Accessed 18 Apr. 2026].

tdykstra (2024b). *Upload files in ASP.NET Core*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/mvc/models/file-uploads?view=aspnetcore-10.0 [Accessed 18 Apr. 2026].

tdykstra (2025a). *ASP.NET Core runtime environments*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/fundamentals/environments?view=aspnetcore-10.0 [Accessed 18 Apr. 2026].

tdykstra (2025b). *Cache in-memory in ASP.NET Core*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/performance/caching/memory?view=aspnetcore-10.0 [Accessed 22 Apr. 2026].

tdykstra (n.d.). *Implementing the Repository and Unit of Work Patterns in an ASP.NET MVC Application (9 of 10)*. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/mvc/overview/older-versions/getting-started-with-ef-5-using-mvc-4/implementing-the-repository-and-unit-of-work-patterns-in-an-asp-net-mvc-application [Accessed 18 Apr. 2026].

tdykstra (2025c). *Model validation in ASP.NET Core MVC*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/mvc/models/validation?view=aspnetcore-10.0 [Accessed 19 Apr. 2026].

tdykstra (2025d). *Prevent Cross-Site Request Forgery (XSRF/CSRF) attacks in ASP.NET Core*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0 [Accessed 19 Apr. 2026].

tdykstra (2026). *Configuration in ASP.NET Core*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/fundamentals/configuration/?view=aspnetcore-10.0 [Accessed 18 Apr. 2026].

tonerdo (2024). *GitHub - tonerdo/dotnet-env: A .NET library to load environment variables from .env files*. [online] GitHub. Available at: https://github.com/tonerdo/dotnet-env [Accessed 18 Apr. 2026].

Tripathi, P. (2024). *Test Driven Development: Principles, Practices, and Pragmatic Implementation*. [online] Medium. Available at: https://medium.com/@tripathi.pratul/test-driven-development-a27cbea53360 [Accessed 17 Apr. 2026].

wadepickett (2025). *Static files in ASP.NET Core*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/fundamentals/static-files?view=aspnetcore-10.0 [Accessed 20 Apr. 2026].

wadepickett (2026). *Policy-based authorization in ASP.NET Core*. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/security/authorization/policies?view=aspnetcore-10.0 [Accessed 22 Apr. 2026].

Wilkinson, D. (2021). *How to make your first GET API call in C# .NET Core*. [online] Medium. Available at: https://medium.com/bgl-tech/how-to-make-your-first-get-api-call-in-c-net-core-501134ee6e19 [Accessed 19 Apr. 2026].

Xunit.net. (2025a). *Home | xUnit.net*. [online] Available at: https://xunit.net/?tabs=cs [Accessed 20 Apr. 2026].

Xunit.net. (2025b). *Sharing Context between Tests | xUnit.net*. [online] Available at: https://xunit.net/docs/shared-context [Accessed 21 Apr. 2026].