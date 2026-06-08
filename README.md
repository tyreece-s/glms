# Global Logistics Management System (GLMS)

An enterprise logistics platform built for TechMove Logistics -> a company that coordinates international freight. GLMS is the internal tool their team uses to manage clients, contracts, and the service requests raised against those contracts.

The system is built as a Service-Oriented Architecture: a standalone REST API that owns all business logic and database access, a separate MVC frontend that communicates with the API exclusively over HTTP, and a full Docker Compose stack that brings all three containers up with a single command.

---

## Demo video

[https://youtu.be/vZ6G1GWF1hk](https://youtu.be/vZ6G1GWF1hk)

---

## Tech stack

### Languages

| Language | Where used |
|----------|-----------|
| C# | All backend logic - API controllers, services, repositories, patterns, tests |
| HTML | Razor Views (`.cshtml`) compiled server-side into HTML responses |
| CSS | `wwwroot/css/site.css` + scoped per-component styles via ASP.NET CSS isolation |
| JavaScript | `wwwroot/js/site.js` + jQuery for client-side validation and UI interactions |
| SQL | EF Core migrations + `seed.sql` for sample data seeding |

### Frameworks and runtime

| Layer | Technology |
|-------|-----------|
| API backend | ASP.NET Core Web API (.NET 10) |
| MVC frontend | ASP.NET Core MVC with Razor Views (.NET 10) |
| Database | SQL Server (`mcr.microsoft.com/mssql/server:2025-latest`) |
| ORM | Entity Framework Core 10 - code-first migrations, hybrid Data Annotations + Fluent API |

### Authentication and security

| Component | Technology |
|-----------|-----------|
| Identity provider | Firebase Authentication (email/password) - `FirebaseAdmin` SDK (v3.5.0) used server-side for user management |
| Token format | JWT - HMAC-SHA256 signed, role claim embedded, issued by API on login |
| Token transport | Stored in `HttpOnly` cookie by MVC; forwarded as `Authorization: Bearer` header on every API call |

### Frontend libraries

| Library | Version / source | Purpose |
|---------|-----------------|---------|
| Bootstrap | 5 (local, `wwwroot/lib/bootstrap`) | Responsive layout, components, utility classes |
| Bootstrap Icons | 1.11.3 (CDN) | Icon set used throughout the UI |
| jQuery | Local (`wwwroot/lib/jquery`) | DOM manipulation, AJAX |
| jQuery Validation + Unobtrusive | Local | Client-side form validation wired to Data Annotation rules |
| Google Fonts | CDN | DM Sans (UI text) + JetBrains Mono (code/monospaced elements) |

### Backend libraries and services

| Library / service | Purpose |
|------------------|---------|
| `Swashbuckle.AspNetCore` (v8.1.1) | Swagger UI at `/swagger` - auto-generated from XML docs |
| `Newtonsoft.Json` (v13.0.4) | JSON serialisation in `GLMS.Web` HttpClient wrappers |
| `DotNetEnv` (v3.1.1) | Loads `.env` files into environment variables at startup |
| `IMemoryCache` (built-in) | Exchange rate cache - 1-hour TTL with stale-cache fallback (Decorator pattern) |
| ExchangeRate-API | External REST API for live ZAR conversion rates (free tier, Pair endpoint) |

### Testing

| Tool | Purpose |
|------|---------|
| xUnit (v2.9.3) | Unit and integration test runner |
| Moq (v4.20.72) | Mock objects for repositories and external dependencies |
| FluentAssertions (v8.9.0) | Readable assertion syntax |
| `Microsoft.AspNetCore.Mvc.Testing` | `WebApplicationFactory` for in-process integration tests |
| `Microsoft.EntityFrameworkCore.InMemory` | In-memory database for integration test isolation |
| `coverlet.collector` | Code coverage collection |
| Postman / Newman | API integration tests run in CI via Newman CLI |

### Infrastructure and tooling

| Tool | Purpose |
|------|---------|
| Docker multi-stage builds | Separate SDK build stage from slim `aspnet` runtime image |
| Docker Compose | Orchestrates SQL Server + GLMS.API + GLMS.Web with a single command |
| GitHub Actions | CI/CD - `dotnet test` + Newman integration tests on every push to `main` |
| Node.js 20 | Required in CI to run Newman (`npm install -g newman`) |

---

## Architecture

Three projects. Three containers. One direction of dependency.

```mermaid
flowchart TD
    subgraph WEB["GLMS.Web | port 8081 | ASP.NET Core MVC"]
        direction TB
        W1[" Razor Views | ViewModels | Controllers "]
        W2["Services / HttpClient wrappers \n\nAuthService | ClientService | ContractService\nServiceRequestService | UserService"]
        W1 --> W2
    end

    subgraph API["GLMS.API | port 8080 | ASP.NET Core Web API"]
        direction TB
        A1["Controllers  -  REST | JSON | Swagger"]
        A2["Services  -  business logic | orchestration\n\nAuthService | ClientService | ContractService\nServiceRequestService | FileStorageService | UserService"]
        A3["Patterns\nState | Chain of Responsibility | Strategy | Decorator | Singleton"]
        A4["Repositories  -  async CRUD | IQueryable / LINQ"]
        A5["EF Core | GlmsDbContext"]
        A1 --> A2
        A2 --> A3
        A2 --> A4
        A4 --> A5
    end

    subgraph DB["SQL Server | port 1433"]
        S1["mcr.microsoft.com/mssql/server:2025-latest"]
    end

    W2 -- "HTTP | Authorisation: Bearer JWT | \ninternal Docker network" --> A1
    A5 -- "TCP 1433 | internal Docker network" --> S1
```

**Key constraint:** `GLMS.Web` never references Entity Framework Core, `DbContext`, repositories, or any database package. It consumes JSON from the API and knows nothing about how that data is stored. Violating this rule breaks the architecture.

### Layered structure inside GLMS.API

Dependencies flow one direction only - controllers never reach past services, services never reach past repositories, and repositories are the only layer that touches `DbContext`.

```mermaid
flowchart TD
    C["Controllers\nthin - one service call per action, return HTTP response"]
    S["Services\nbusiness logic | pattern orchestration | repository composition"]
    P["Patterns\nState | CoR | Strategy | Decorator - composed by services"]
    R["Repositories\nonly layer that touches DbContext"]
    D["GlmsDbContext → SQL Server"]

    C --> S
    S --> P
    S --> R
    R --> D
```

---

## Design patterns

All pattern implementations live in `GLMS.API/Patterns/`.

### State - `Patterns/State/`

**Problem:** A `Contract` behaves differently depending on its lifecycle stage. A Draft contract can't have service requests raised against it. An Active one can. Expired and OnHold can't. Scattering `if (contract.Status == ...)` checks throughout the codebase creates a fragile object with implicit state logic spread across layers.

**Implementation:** `IContractState` defines two methods: `CanCreateServiceRequest()` and `GetStatusName()`. Four concrete states implement it - `DraftState`, `ActiveState`, `ExpiredState`, `OnHoldState`. A static `ContractStateFactory.Create(ContractStatus)` maps the persisted enum to the right state object at load time. The `Contract` entity exposes a `[NotMapped]` `State` property that services set after every repository load. Business rules ask the state object, not the enum.

The factory is deliberately not DI-injected: it's static and called directly by services, separating persistence concerns from behavioural ones.

### Chain of Responsibility - `Patterns/Validation/`

**Problem:** Creating a service request involves three independent validation rules that must run in a strict order and short-circuit on failure: (1) the contract must be able to accept requests, (2) any attached file must be a valid PDF, (3) the cost must be positive. Embedding all three checks inside one method violates single-responsibility and makes each rule untestable in isolation.

**Implementation:** `IValidationHandler` defines `SetNext(handler)` and `Handle(ValidationContext)`. `BaseValidationHandler` holds the chain-walking boilerplate. Three concrete handlers run in DI registration order: `ContractStatusHandler` → `FileTypeHandler` → `CostValidationHandler`. `ServiceRequestService` receives them as `IEnumerable<IValidationHandler>`, builds the chain dynamically via `SetNext`, and invokes it. Adding a new validation rule means one new class and one new DI line - nothing else changes.

**Where State and CoR meet:** `ContractStatusHandler` asks the contract's current `IContractState.CanCreateServiceRequest()`. If the state returns false (Draft, Expired, OnHold), the chain rejects the request at handler one and never evaluates the file or cost. That single call is the integration point between the two patterns.

### Strategy - `Patterns/Strategy/`

**Problem:** Service requests arrive priced in USD, EUR, GBP, AED, or CNY; TechMove accounts in ZAR. The conversion algorithm is identical (`amount × rate`), but which rate applies depends on the source currency. A switch/if-chain in the service layer would require modification every time a new currency is added.

**Implementation:** `ICurrencyConversionStrategy` declares a `CurrencyCode` property (ISO 4217) and a `Convert(amount, rate)` method. Five strategies implement it: `UsdToZarStrategy`, `EurToZarStrategy`, `GbpToZarStrategy`, `AedToZarStrategy`, `CnyToZarStrategy`. All five are registered against the same interface via multiple `AddScoped` calls. `ServiceRequestService` receives `IEnumerable<ICurrencyConversionStrategy>` and at construction builds a `Dictionary<string, ICurrencyConversionStrategy>` keyed by `CurrencyCode`. At runtime: `_strategies[dto.Currency].Convert(amount, rate)`. No switch, no if.

### Decorator - `Patterns/Strategy/CachedExchangeRateProvider.cs`

**Problem:** ExchangeRate-API's free tier allows 1,500 requests per month and refreshes rates once every 24 hours. Hitting the API on every service request creation wastes quota and adds latency for a rate that hasn't changed. The caching logic belongs somewhere, but embedding it inside the HTTP provider class would combine two responsibilities in one type.

**Implementation:** `ExchangeRateApiProvider` handles the raw HTTP call and nothing else. `CachedExchangeRateProvider` implements the same `IExchangeRateProvider` interface, wraps an `ExchangeRateApiProvider` instance, and layers `IMemoryCache` over it with a 1-hour TTL and a stale-cache fallback if the API is unreachable. DI exposes the cached version; all consumers call `IExchangeRateProvider` without knowing caching exists.

### Singleton - `Utils/AuthLogger.cs`

**Problem:** Authentication failures need to be logged to a single file from anywhere in the auth pipeline. Instantiating a new logger per request creates file contention.

**Implementation:** `AuthLogger` is `sealed`, holds a `private static readonly` instance initialised eagerly, and exposes it via `Instance`. The constructor is private. A single `StreamWriter("auth_errors.log", append: true, AutoFlush: true)` writes timestamped entries. `AuthService` calls `AuthLogger.Instance.LogError(message)` on every Firebase failure.

---

## Role system

New users register with role `Unassigned` and see a holding page until an Admin assigns them a role.

| Role | Who | What they can do |
|------|-----|-----------------|
| **Admin** | System owner | Full CRUD on everything. View and manage all users. Assign/change roles. |
| **Manager** | Logistics operations lead | Full CRUD on clients, contracts, service requests. Read-only on users. |
| **Sales** | Sales representative | Full CRUD on service requests. Read-only on clients and contracts. |
| **Client** | TechMove customer | Read-only. Sees only their own contracts and service requests (scoped by `ClientId` FK on their user record). |
| **Unassigned** | Newly registered user | Access to the holding page only. |

The JWT issued on login carries the role as a claim. The API enforces role-based policies (`AdminOnly`, `ManagerOrAbove`, `SalesOrAbove`, `Assigned`) on every endpoint via `[Authorize(Policy = "...")]`. Client-scoped filtering is enforced in the service layer.

---

## API endpoints

Swagger UI is available at `http://localhost:8080/swagger` when the stack is running.

### Auth (public)

| Method | Route | Purpose |
|--------|-------|---------|
| `POST` | `/api/auth/register` | Create Firebase account + local User row. Role defaults to `Unassigned`. Returns JWT. |
| `POST` | `/api/auth/login` | Firebase email/password exchange. Returns JWT with current role from DB. |

### Clients

| Method | Route | Min role | Notes |
|--------|-------|----------|-------|
| `GET` | `/api/clients` | Sales | Returns all clients |
| `GET` | `/api/clients/{id}` | Sales | Returns single client |
| `POST` | `/api/clients` | Manager | Creates client - returns 201 |
| `PUT` | `/api/clients/{id}` | Manager | Updates client |
| `DELETE` | `/api/clients/{id}` | Manager | Blocked if client has contracts |

### Contracts

| Method | Route | Min role | Notes |
|--------|-------|----------|-------|
| `GET` | `/api/contracts` | Assigned | Optional `?status=` and `?from=`/`?to=` filters. Clients see own only. |
| `GET` | `/api/contracts/{id}` | Assigned | Clients see own only |
| `POST` | `/api/contracts` | Manager | Multipart form - optional PDF upload. Returns 201. |
| `PUT` | `/api/contracts/{id}` | Manager | Updates metadata. PDF is immutable once set. |
| `PATCH` | `/api/contracts/{id}/status` | Manager | Changes contract status |
| `DELETE` | `/api/contracts/{id}` | Manager | Blocked if contract has service requests |
| `GET` | `/api/contracts/{id}/download` | Assigned | Streams signed PDF |

### Service Requests

| Method | Route | Min role | Notes |
|--------|-------|----------|-------|
| `GET` | `/api/servicerequests` | Assigned | Lists all. Clients see own only. |
| `GET` | `/api/servicerequests/{id}` | Assigned | Single record. Clients receive 403 for requests not on their contracts. |
| `GET` | `/api/servicerequests/bycontract/{contractId}` | Assigned | Filtered by contract. Clients receive 403 if the contract is not theirs. |
| `GET` | `/api/servicerequests/{id}/download` | Assigned | Streams the attached file. Clients can only download files on their own contracts. |
| `POST` | `/api/servicerequests` | Sales | Runs State - CoR - Strategy pipeline. Returns 400 on rule violation. |
| `PUT` | `/api/servicerequests/{id}` | Sales | Update description, status, and optionally replace the attached file. |
| `DELETE` | `/api/servicerequests/{id}` | Sales | Blocked with 409 unless status is `Pending`. |

### Users

| Method | Route | Min role | Notes |
|--------|-------|----------|-------|
| `GET` | `/api/users` | Admin | All users |
| `GET` | `/api/users/profile` | Any authenticated | Own profile. Accessible to Unassigned users so MVC can load the holding page. |
| `PATCH` | `/api/users/{id}/role` | Admin | Assign role. `ClientId` required in body when assigning the Client role. |
| `DELETE` | `/api/users/{id}` | Admin | Deletes the local DB record and the Firebase account. |

---

## Prerequisites

You need your own:

- **SQL Server** - any instance works: Windows SQL Server, LocalDB, Azure SQL, or a Docker container. You provide your own SA credentials.
- **Firebase project** - create a project at [console.firebase.google.com](https://console.firebase.google.com) and enable Email/Password authentication. You need two things from it:
  - **Web API Key** - Project Settings → General → Your apps → Web API Key. Goes into `FIREBASE_API_KEY`.
  - **Service Account JSON** - Project Settings → Service accounts → Generate new private key. Download the JSON, open it, and paste the entire contents as a single line into `FIREBASE_SERVICE_ACCOUNT_JSON`. This is used by the Firebase Admin SDK for user creation and deletion.
- **ExchangeRate-API key** - free tier at [exchangerate-api.com](https://www.exchangerate-api.com). 1,500 requests/month is enough for development.
- **JWT signing key** - generate with `openssl rand -base64 32`.
- **Docker Desktop** - for the Compose stack.

The `.env` files in this repo are gitignored. You fill them in with your own credentials.

---

## Quick start - Docker Compose (recommended)

```bash
# 1. Clone
git clone <repo-url>
cd prog7311-g1-2026-poe-tyreece-s

# 2. Configure environment
cp GLMS.API/.env.example GLMS.API/.env
# Edit GLMS.API/.env - fill in all six variables (see Environment variables section)

cp GLMS.Web/.env.example GLMS.Web/.env
# Edit GLMS.Web/.env - set ApiBaseUrl=http://glms-api:8080

# 3. Start the full stack
docker compose up --build -d
# SQL Server, GLMS.API, and GLMS.Web all start. API runs migrations automatically on startup.

# 4. (Optional) Seed sample data
SQLSERVER_ID=$(docker compose ps -q sqlserver)
docker cp GLMS.API/seed.sql "$SQLSERVER_ID":/tmp/seed.sql
docker exec "$SQLSERVER_ID" /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P "YOUR_SA_PASSWORD" -C -d GlmsDb -i /tmp/seed.sql

# Copy seed PDF attachments
API_ID=$(docker compose ps -q glms-api)
docker cp GLMS.API/uploads/seed/. "$API_ID":/app/uploads/contracts/

# 5. Open
open http://localhost:8081        # MVC frontend
open http://localhost:8080/swagger  # Swagger UI
```

Replace `YOUR_SA_PASSWORD` with the `SA_PASSWORD` value you set in your `.env`.

### Stopping and restarting

```bash
docker compose down         # stops containers - named volumes retain data
docker compose up -d        # restarts without rebuilding - data persists, no reseed needed
docker compose down -v      # WARNING: wipes all data including volumes
```

---

## Quick start - local development (without Docker)

```bash
# Prerequisites: .NET 10 SDK, SQL Server accessible via connection string

# --- API ---
cd GLMS.API
cp .env.example .env
# fill in .env

dotnet ef database update   # apply EF migrations
dotnet run                  # API on http://localhost:8080, Swagger at /swagger

# --- MVC frontend (new terminal) ---
cd ../GLMS.Web
cp .env.example .env
# set ApiBaseUrl=http://localhost:8080 in .env

dotnet run                  # frontend on http://localhost:8081
```

---

## Testing with seed data

The `seed.sql` file creates a set of sample clients, contracts, and service requests so you can test every feature immediately without building data from scratch. It also inserts User rows for the accounts below.

**Do this before running the seed script:** Create each account manually in Firebase Console → Authentication → Add user, using exactly the emails in the table below. The seed SQL only inserts the database rows — Firebase holds the credentials separately. If you seed the database before creating the Firebase accounts, login will fail for every seeded user.

All accounts use password `Password@123`.

| Role | Email |
|------|-------|
| Admin | admin@techmove.com |
| Manager | manager@techmove.com |
| Sales | sales@techmove.com |
| Client (Ferrari) | hi@ferrari.com |
| Client (Porsche) | hi@porsche.com |
| Client (Lamborghini) | hi@lamborghini.com |

Once you log in as `admin@techmove.com`, you have full access to the system and can explore role-based access by logging in with the other accounts.

---

## Environment variables

### GLMS.API/.env

| Variable | Purpose | Example |
|----------|---------|---------|
| `SqlServerConnection` | ADO.NET connection string to your SQL Server | `Server=localhost,1433;Database=GlmsDb;User Id=sa;Password=...;TrustServerCertificate=True` |
| `FIREBASE_API_KEY` | Firebase Console → Project Settings → Web API Key | `AIzaSy...` |
| `FIREBASE_SERVICE_ACCOUNT_JSON` | Firebase Admin SDK service account JSON (single line). Firebase Console → Project Settings → Service accounts → Generate new private key | `{"type":"service_account",...}` |
| `JWT_KEY` | HMAC-SHA256 signing key (32+ bytes) | `openssl rand -base64 32` |
| `ExchangeRateApiKey` | From exchangerate-api.com | `abc123...` |
| `ExchangeRateBaseUrl` | ExchangeRate-API base URL | `https://v6.exchangerate-api.com/v6/` |

### GLMS.Web/.env

| Variable | Purpose | Example |
|----------|---------|---------|
| `ApiBaseUrl` | Base URL of GLMS.API | `http://localhost:8080` (local) or `http://glms-api:8080` (Docker) |
| `JWT_KEY` | Same signing key as GLMS.API - used to validate the JWT on the MVC side | same value as GLMS.API |

---

## Running tests

```bash
# All tests (unit + integration)
dotnet test GLMS.slnx
```

Newman (Postman) integration tests run automatically in GitHub Actions. To run them locally (requires a running API):

```bash
npx newman run GLMS.Tests/Postman/GLMS_API.postman_collection.json \
  -e GLMS.Tests/Postman/GLMS_Testing.postman_environment.json \
  --reporters cli,junit
```

### Test coverage summary

112+ test cases across 13 files. All tests target the service layer, pattern implementations, and integration points - controllers are exercised through the integration tests.

| File | What it tests | Cases |
|------|--------------|-------|
| `FileStorage/FileStorageServiceTests.cs` | Real `FileStorageService` against a temp directory - validation, UUID naming, load, delete, edge cases | 17 |
| `Services/ServiceRequestServiceTests.cs` | Full State + CoR + Strategy pipeline, rate provider failure paths, delete-guard | 10 |
| `Services/ContractServiceTests.cs` | Contract delete guard (pass + block) | 2 |
| `Services/ClientServiceTests.cs` | Client delete guard (pass + block) | 2 |
| `State/ContractStateTests.cs` | All four states + factory, including invalid input | 4 |
| `Strategy/CachedExchangeRateProviderTests.cs` | Decorator cache hit/miss/eviction/stale-cache fallback | 6 |
| `Strategy/ExchangeRateApiProviderTests.cs` | HTTP error handling via `Moq.Protected` on `HttpMessageHandler` | 2 |
| `Strategy/StrategyContractTests.cs` | Reflection-driven contract invariants - every registered strategy automatically tested | 2 |
| `Validation/ContractStatusHandlerTests.cs` | First CoR handler - null guards, cross-pattern call into State | 4 |
| `Validation/FileTypeHandlerTests.cs` | Second CoR handler - PDF gate (extension + MIME + magic bytes) | 4 |
| `Validation/CostValidationHandlerTests.cs` | Third CoR handler - zero and negative amounts | 2 |
| `Validation/ValidationChainIntegrationTests.cs` | Full chain wired with `SetNext` - rejection at correct handler, subsequent handlers never run | 5 |
| `Integration/ApiIntegrationTests.cs` | xUnit `WebApplicationFactory` in-process - auth, CRUD, business rules, role enforcement | 52 |

---

## Project structure

```
prog7311-g1-2026-poe-tyreece-s/
├── GLMS.slnx                               modern XML solution file
├── docker-compose.yml                      orchestrates all 3 containers
├── .github/workflows/
│   └── ci.yml                               build + unit tests + Newman integration tests CI
│
├── GLMS.API/                               Web API - owns all backend
│   ├── Dockerfile                           multi-stage: SDK build → aspnet runtime
│   ├── .env.example
│   ├── seed.sql                             sample data seed script
│   ├── Controllers/                         REST controllers - receive request, call one service, return JSON
│   │   ├── AuthController.cs                 POST /api/auth/register, /login
│   │   ├── ClientsController.cs              GET/POST/PUT/DELETE /api/clients
│   │   ├── ContractsController.cs            GET/POST/PUT/PATCH/DELETE /api/contracts + download
│   │   ├── ServiceRequestsController.cs      GET/POST/PUT/DELETE /api/servicerequests + download + bycontract
│   │   └── UsersController.cs                GET/DELETE /api/users, GET /profile, PATCH /{id}/role
│   ├── Models/                             EF entities (Client, Contract, ServiceRequest, User)
│   ├── DTOs/                               request/response data transfer objects
│   ├── Enums/                              ContractStatus, ServiceLevel, ServiceRequestStatus, UserRole
│   ├── Data/                               GlmsDbContext + EF Core migrations
│   ├── Repositories/                       data-access layer - only layer that touches DbContext
│   ├── Services/                           business logic and orchestration
│   ├── ViewModels/                         input models bound from API request bodies
│   ├── Patterns/
│   │   ├── State/                            IContractState, 4 concrete states, ContractStateFactory
│   │   ├── Validation/                       IValidationHandler, BaseValidationHandler, 3 handlers, ValidationContext
│   │   └── Strategy/                         ICurrencyConversionStrategy, 5 strategies, IExchangeRateProvider,
│   │                                         ExchangeRateApiProvider, CachedExchangeRateProvider (Decorator)
│   └── Utils/
│       └── AuthLogger.cs                     Singleton auth error logger
│
├── GLMS.Web/                               MVC - presentation only, zero DB dependency
│   ├── Dockerfile                           multi-stage: SDK build -> aspnet runtime
│   ├── .env.example
│   ├── Services/                           HttpClient wrappers + BearerTokenHandler - one per API resource
│   ├── Models/                             response models for JSON deserialization
│   ├── ViewModels/                         form-bound models with Data Annotation validation
│   ├── Controllers/                        thin MVC controllers - call Services, render Views
│   ├── Views/                              Razor views (Auth, Clients, Contracts, ServiceRequests, Users, Home, Shared)
│   └── wwwroot/                            static assets (CSS, JS, Bootstrap, jQuery, images)
│
└── GLMS.Tests/                             xUnit test project
    ├── FileStorage/                         file storage unit tests
    ├── Services/                            service-layer unit tests
    ├── Strategy/                            strategy + decorator tests
    ├── Validation/                          chain-of-responsibility tests
    ├── State/                               state pattern tests
    ├── Integration/                         ApiIntegrationTests.cs + GlmsApiFactory.cs (WebApplicationFactory setup)
    └── Postman/                             Newman collection + environment JSON
```

---

## CI/CD

One GitHub Actions workflow (`ci.yml`) runs on every push to `main`. It runs in a single job:

1. `dotnet restore` → `dotnet build` → `dotnet test` against the full solution (xUnit unit + integration tests)
2. Spins up the full Docker Compose stack (SQL Server + GLMS.API + GLMS.Web)
3. Registers a test admin account and promotes it via `sqlcmd`
4. Runs the Newman collection (folders 01-07) against the live API and reports results in JUnit format
5. Reseeds the database and restores seed PDF uploads

Build and test status is visible in the repository's Actions tab.

---

## Author

**Tyreece Sewbaran** (ST10439074)  
PROG7311 Programming 3A - POE Part 3

---

## References

- Ace Nassri (2019). Release with confidence: How testing and CI/CD can keep bugs out of production. [online] Google Cloud Blog. Available at: https://cloud.google.com/blog/products/application-development/release-with-confidence-how-testing-and-cicd-can-keep-bugs-out-of-production [Accessed 8 Jun. 2026].
- adegeo (2023). Asynchronous File I/O - .NET. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/standard/io/asynchronous-file-i-o [Accessed 18 Apr. 2026].
- adegeo (n.d.). File and Stream I/O - .NET. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/standard/io/ [Accessed 18 Apr. 2026].
- ajcvickers (2023a). DbContext Lifetime, Configuration, and Initialization - EF Core. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/dbcontext-configuration/ [Accessed 17 Apr. 2026].
- ajcvickers (2023b). Foreign and principal keys in relationships - EF Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/modeling/relationships/foreign-and-principal-keys [Accessed 17 Apr. 2026].
- alvinashcraft (n.d.). Maximum Path Length Limitation - Win32 apps. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/windows/win32/fileio/maximum-file-path-limitation?tabs=registry [Accessed 20 Apr. 2026].
- AndriySvyryd (2022). Keys - EF Core. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/modeling/keys?tabs=data-annotations [Accessed 17 Apr. 2026].
- AndriySvyryd (2023). Creating and Configuring a Model - EF Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/modeling/ [Accessed 17 Apr. 2026].
- AndriySvyryd (2025). Microsoft SQL Server Database Provider - EF Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/providers/sql-server/?tabs=dotnet-core-cli%2Csqlserver [Accessed 17 Apr. 2026].
- Antunes, W. (2021). C# Web API: How to call your endpoint through integration tests. [online] DEV Community. Available at: https://dev.to/willianantunes/c-web-api-how-to-call-your-endpoint-through-integration-tests-li1 [Accessed 7 Jun. 2026].
- Archiveddocs (2010). The Repository Pattern. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/previous-versions/msp-n-p/ff649690(v=pandp.10)?redirectedfrom=MSDN [Accessed 18 Apr. 2026].
- ardalis (2025). Unit testing C# code in .NET using dotnet test and xUnit - .NET. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-csharp-with-xunit [Accessed 17 Apr. 2026].
- Barbieri, L.E. (2024). Implementing cache with the Decorator Pattern. [online] Medium. Available at: https://medium.com/lodgify-technology-blog/implementing-cache-with-the-decorator-pattern-5ae1001d4414 [Accessed 18 Apr. 2026].
- BillWagner (n.d.). Asynchronous programming in C#. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/csharp/asynchronous-programming/ [Accessed 18 Apr. 2026].
- BillWagner (2022). switch expression - Evaluate a pattern match expression using the `switch` expression - C# reference. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/switch-expression [Accessed 17 Apr. 2026].
- BillWagner (n.d.). virtual - C# Reference. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/virtual [Accessed 18 Apr. 2026].
- damienbod (2025). Configure JWT bearer authentication in ASP.NET Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0 [Accessed 22 Apr. 2026].
- Djokic, S. (2024). Chain of Responsibility Pattern in .NET. [online] Thecodeman.net. Available at: https://thecodeman.net/posts/chain-responsibility-pattern [Accessed 19 Apr. 2026].
- Docker (2024). What is Docker? [online] Docker Documentation. Available at: https://docs.docker.com/get-started/docker-overview/ [Accessed 8 Jun. 2026].
- dotnet-bot (2026a). Guid.NewGuid Method (System). [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/api/system.guid.newguid?view=net-10.0 [Accessed 18 Apr. 2026].
- dotnet-bot (2026b). Queryable.AsQueryable Method (System.Linq). [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/api/system.linq.queryable.asqueryable?view=net-10.0 [Accessed 19 Apr. 2026].
- Educationsmediagroup.com. (2020). Protected members | Unit Testing in C#. [online] Available at: https://docs.educationsmediagroup.com/unit-testing-csharp/moq/protected-members [Accessed 22 Apr. 2026].
- Emrah Kondur (2025). Mocking Multiple Calls with SetupSequence(). [online] Medium. Available at: https://medium.com/@ekondur/mocking-multiple-calls-with-setupsequence-6759a074bffd [Accessed 22 Apr. 2026].
- Emre Berk Göğer (2025). Static Factory Methods — An Alternative to Object Creation with Constructors. [online] Medium. Available at: https://medium.com/@emrbrkg/static-factory-methods-an-alternative-to-object-creation-with-constructors-e8ea8a559eea [Accessed 17 Apr. 2026].
- Exchangerate-api.com. (2020). ExchangeRate-API - Pair Data Request Type Documentation. [online] Available at: https://www.exchangerate-api.com/docs/pair-conversion-requests [Accessed 18 Apr. 2026].
- Firebase. (n.d.). Firebase Auth REST API. [online] Available at: https://firebase.google.com/docs/reference/rest/auth [Accessed 7 Jun. 2026].
- Firebase. (2024). Manage Users  |  Firebase Authentication. [online] Available at: https://firebase.google.com/docs/auth/admin/manage-users [Accessed 7 Jun. 2026].
- Fluent Assertions. (2025). Introduction. [online] Available at: https://fluentassertions.com/introduction [Accessed 17 Apr. 2026].
- Fluent Assertions. (2026). Exceptions. [online] Available at: https://fluentassertions.com/exceptions/ [Accessed 17 Apr. 2026].
- freeCodeCamp.org. (2024). What is Mocking? Mocking in .NET Explained With Examples. [online] Available at: https://www.freecodecamp.org/news/explore-mocking-in-net/ [Accessed 22 Apr. 2026].
- Gal Ilinetsky (2022). Mastering Moq: Essential Mocking Techniques for .NET Automation Testing. [online] Medium. Available at: https://medium.com/codex/what-can-we-moq-d2d5caa0c8bf [Accessed 20 Apr. 2026].
- gewarren (2023). How to deserialize JSON in C# - .NET. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/deserialization [Accessed 18 Apr. 2026].
- gewarren (2025a). How to customize property names and values with System.Text.Json - .NET. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/customize-properties [Accessed 18 Apr. 2026].
- gewarren (2025b). How to ignore properties with System.Text.Json - .NET. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/ignore-properties [Accessed 6 Jun. 2026].
- gewarren (2026a). Dependency injection - .NET. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection/overview [Accessed 18 Apr. 2026].
- gewarren (2026b). Logging in C# - .NET. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/core/extensions/logging/overview?tabs=command-line [Accessed 18 Apr. 2026].
- github (2025). gitignore/Dotnet.gitignore at main · github/gitignore. [online] GitHub. Available at: https://github.com/github/gitignore/blob/main/Dotnet.gitignore [Accessed 16 Apr. 2026].
- Google (2019). Firebase Authentication  |  Firebase. [online] Firebase. Available at: https://firebase.google.com/docs/auth [Accessed 22 Apr. 2026].
- Google (2025). Identity Toolkit API  |  Identity Platform  |  Google Cloud Documentation. [online] Google Cloud Documentation. Available at: https://docs.cloud.google.com/identity-platform/docs/reference/rest#rest-resource:-v2.accounts [Accessed 7 Jun. 2026].
- Google Cloud Documentation. (2026). Class CredentialFactory (1.73.0). [online] Available at: https://docs.cloud.google.com/dotnet/docs/reference/Google.Apis/latest/Google.Apis.Auth.OAuth2.CredentialFactory [Accessed 7 Jun. 2026].
- Hussien, M.A. (2025). File Signature Validation in .NET. [online] Medium. Available at: https://shoogn17.medium.com/file-signature-validation-in-net-8d6eee845342 [Accessed 20 Apr. 2026].
- IEvangelist (n.d.). Assemblies in .NET. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/standard/assembly/ [Accessed 22 Apr. 2026].
- IEvangelist (2025). Containerize an app with Docker tutorial - .NET. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/core/docker/build-container?tabs=windows&pivots=dotnet-10-0 [Accessed 8 Jun. 2026].
- JeremyLikness (2026). APIs overview. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-za/aspnet/core/fundamentals/apis?view=aspnetcore-10.0&WT.mc_id=dotnet-35129-website [Accessed 4 Jun. 2026].
- JetBrains (n.d.). What are the Benefits of CI/CD? | TeamCity CI/CD Guide. [online] JetBrains. Available at: https://www.jetbrains.com/teamcity/ci-cd-guide/benefits-of-ci-cd/ [Accessed 8 Jun. 2026].
- jongalloway (2022). Part 3: Views and ViewModels. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/mvc/overview/older-versions/mvc-music-store/mvc-music-store-part-3 [Accessed 20 Apr. 2026].
- jpreese (n.d.). Best practices for writing unit tests - .NET. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-best-practices [Accessed 18 Apr. 2026].
- Kaan Celiker (2024). Part 3: Building a Multi-Layered Architecture in C# .NET Core for a Film/Series Review Application. [online] Medium. Available at: https://kaanceliker.medium.com/part-3-building-a-multi-layered-architecture-in-c-net-core-for-a-film-series-review-application-d131d8b23a3e [Accessed 19 Apr. 2026].
- kalra, B. (2025). Understanding Singleton Design Pattern with a Logger Example - Part 1. [online] DEV Community. Available at: https://dev.to/bhavukkalra/understanding-singleton-design-pattern-with-a-logger-example-4cen [Accessed 22 Apr. 2026].
- Kayal, S. (n.d.). Fundamentals of Unit Testing: Understand AAA in Unit Testing. [online] www.c-sharpcorner.com. Available at: https://www.c-sharpcorner.com/UploadFile/dacca2/fundamental-of-unit-testing-understand-aaa-in-unit-testing/ [Accessed 20 Apr. 2026].
- Khan, A. (2023). Implementing State Design Pattern in ASP.NET Core Web API with 3-Tier Architecture. [online] C-sharpcorner.com. Available at: https://www.c-sharpcorner.com/article/implementing-state-design-pattern-in-asp-net-core-web-api-with-3-tier-architectu/ [Accessed 17 Apr. 2026].
- Khan, A. (2025). Preventing Path Traversal and Directory Browsing Attacks in ASP.NET Core. [online] C-sharpcorner.com. Available at: https://www.c-sharpcorner.com/article/preventing-path-traversal-and-directory-browsing-attacks-in-asp-net-core/ [Accessed 18 Apr. 2026].
- Merwan Chinta (2024). Strategy Pattern .NET (C#). [online] Medium. Available at: https://medium.com/codenx/strategy-pattern-net-c-ea0d122f60c4 [Accessed 20 Apr. 2026].
- Nuget.org. (2024). Firebase.Auth 1.0.0. [online] Available at: https://www.nuget.org/packages/Firebase.Auth [Accessed 22 Apr. 2026].
- Openclassrooms.com. (2017). Test Your .NET Applications. [online] Available at: https://openclassrooms.com/en/courses/5670586-test-your-net-applications/5946402-apply-integration-testing-to-web-services [Accessed 7 Jun. 2026].
- Oussama Belhadi (2025). Understanding Controllers, Services, and DTOs in .NET: Simplified. [online] DEV Community. Available at: https://dev.to/zorous/understanding-controllers-services-and-dtos-in-net-simplified-1n9j [Accessed 19 Apr. 2026].
- OWASP (2024). Path Traversal | OWASP. [online] owasp.org. Available at: https://owasp.org/www-community/attacks/Path_Traversal [Accessed 18 Apr. 2026].
- Production Systems By Devrim (2026). The Docker ‘Works on My Machine’ Problem Is Not a Docker Problem. Here’s What It Actually Is. [online] Medium. Available at: https://aws.plainenglish.io/the-docker-works-on-my-machine-problem-is-not-a-docker-problem-heres-what-it-actually-is-a6dba988a6fe [Accessed 8 Jun. 2026].
- Rahman, A. (2020). Test-Driven Development in C# .net. [online] C-sharpcorner.com. Available at: https://www.c-sharpcorner.com/article/test-driven-development-in-c-sharp-net/ [Accessed 19 Apr. 2026].
- Rahman, J. (2023). Understanding SOLID Principles in .NET (C#): A Practical Guide with Code Examples. [online] Medium. Available at: https://medium.com/@jeslurrahman/understanding-solid-principles-in-net-c-a-practical-guide-with-code-examples-2e759010974e [Accessed 18 Apr. 2026].
- Raza Sherazi (2024). Implementing a Max File Size Attribute in ASP.NET Core. [online] Medium. Available at: https://medium.com/@raza.sherazi514/implementing-a-max-file-size-attribute-in-asp-net-core-91b26d9506b4 [Accessed 20 Apr. 2026].
- Reddy, J.K. (2025). Using Enums as Strings in EF Core. [online] Medium. Available at: https://levelup.gitconnected.com/using-enums-as-strings-in-ef-core-37352f9bb0e8 [Accessed 17 Apr. 2026].
- Redhat (2023). What is CI/CD? [online] Redhat.com. Available at: https://www.redhat.com/en/topics/devops/what-is-ci-cd [Accessed 8 Jun. 2026].
- Refactoring Guru (n.d.). Chain of Responsibility. [online] refactoring.guru. Available at: https://refactoring.guru/design-patterns/chain-of-responsibility [Accessed 17 Apr. 2026].
- Refactoring Guru (n.d.). Decorator. [online] refactoring.guru. Available at: https://refactoring.guru/design-patterns/decorator [Accessed 18 Apr. 2026].
- Refactoring Guru (2014a). Design Patterns: Strategy in C#. [online] Refactoring.guru. Available at: https://refactoring.guru/design-patterns/strategy/csharp/example [Accessed 18 Apr. 2026].
- Refactoring Guru (n.d.). State. [online] refactoring.guru. Available at: https://refactoring.guru/design-patterns/state [Accessed 17 Apr. 2026].
- Refactoring Guru (2014b). Strategy. [online] Refactoring.guru. Available at: https://refactoring.guru/design-patterns/strategy [Accessed 17 Apr. 2026].
- Rick-Anderson (n.d.). Create Data Transfer Objects (DTOs). [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/web-api/overview/data/using-web-api-with-entity-framework/part-5 [Accessed 17 Apr. 2026].
- RicoSuter (2023). ASP.NET Core web API documentation with Swagger / OpenAPI. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/tutorials/web-api-help-pages-using-swagger?view=aspnetcore-8.0 [Accessed 4 Jun. 2026].
- rik (2011). Determine if a byte[] is a pdf file. [online] Stack Overflow. Available at: https://stackoverflow.com/questions/6186980/determine-if-a-byte-is-a-pdf-file [Accessed 20 Apr. 2026].
- roji (2023a). Entity Properties - EF Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/modeling/entity-properties?tabs=data-annotations%2Cwith-nrt [Accessed 17 Apr. 2026].
- roji (2023b). Indexes - EF Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/modeling/indexes?tabs=fluent-api [Accessed 17 Apr. 2026].
- Round The Code. (2024). How to use Moq for mocking objects with xUnit and .NET. [online] Available at: https://www.roundthecode.com/dotnet-tutorials/moq-mocking-objects-xunit-dotnet [Accessed 18 Apr. 2026].
- Round The Code. (2025). How to use InlineData, MemberData and ClassData in xUnit. [online] Available at: https://www.roundthecode.com/dotnet-tutorials/how-to-use-inlinedata-memberdata-classdata-xunit [Accessed 22 Apr. 2026].
- Saini, K. (2021). .net Core 5 DropDownList. [online] C-sharpcorner.com. Available at: https://www.c-sharpcorner.com/article/net-core-5-dropdownlist/ [Accessed 20 Apr. 2026].
- SamMonoRT (2020). Fluent API - Configuring and Mapping Properties and Types - EF6. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/ef6/modeling/code-first/fluent/types-and-properties [Accessed 17 Apr. 2026].
- SamMonoRT (2023). Relationship navigations - EF Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/ef/core/modeling/relationships/navigations [Accessed 17 Apr. 2026].
- Singh, A. (2025). Creating Cookie-Based Authentication and Authorization in .NET Core. [online] Medium. Available at: https://np4652.medium.com/creating-cookie-based-authentication-and-authorization-in-net-core-4aa25f1e845a [Accessed 22 Apr. 2026].
- Singhal, N. (2022). Mock http request in C# for Unit testing. [online] Medium. Available at: https://medium.com/@niteshsinghal85/mocking-http-request-in-csharp-unit-testing-c4a7cef21828 [Accessed 22 Apr. 2026].
- Smith, C. (2024). Fluent Assertions in C# Unit Tests. [online] Medium. Available at: https://csmithblog.medium.com/fluent-assertions-in-c-unit-tests-e6a08b2d9fe7 [Accessed 17 Apr. 2026].
- Softinbit (2023). Factory Method Design Pattern in C#: Creating Objects with Superclass Interface and Subclass…. [online] Medium. Available at: https://blog.devgenius.io/factory-method-design-pattern-in-c-creating-objects-with-superclass-interface-and-subclass-d42d9e7a0a13 [Accessed 18 Apr. 2026].
- Software Engineering Stack Exchange. (2011). C# Unit Testing In A Single Project. [online] Available at: https://softwareengineering.stackexchange.com/questions/61533/c-unit-testing-in-a-single-project [Accessed 22 Apr. 2026].
- Spyros Ponaris (2025). Understanding the State Pattern. [online] DEV Community. Available at: https://dev.to/stevsharp/understanding-the-state-pattern-4bf0 [Accessed 17 Apr. 2026].
- StephenWalther (2022). Validating with a Service Layer (C#). [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/mvc/overview/older-versions-1/models-data/validating-with-a-service-layer-cs [Accessed 20 Apr. 2026].
- Stonis, M. (2022). Model-View-ViewModel. [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/dotnet/architecture/maui/mvvm [Accessed 20 Apr. 2026].
- tdykstra (2024a). Dependency injection in ASP.NET Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/fundamentals/dependency-injection?view=aspnetcore-10.0 [Accessed 18 Apr. 2026].
- tdykstra (n.d.). Implementing the Repository and Unit of Work Patterns in an ASP.NET MVC Application (9 of 10). [online] learn.microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/mvc/overview/older-versions/getting-started-with-ef-5-using-mvc-4/implementing-the-repository-and-unit-of-work-patterns-in-an-asp-net-mvc-application [Accessed 18 Apr. 2026].
- tdykstra (2024b). Upload files in ASP.NET Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/mvc/models/file-uploads?view=aspnetcore-10.0 [Accessed 18 Apr. 2026].
- tdykstra (2025a). ASP.NET Core runtime environments. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/fundamentals/environments?view=aspnetcore-10.0 [Accessed 18 Apr. 2026].
- tdykstra (2025b). Cache in-memory in ASP.NET Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/performance/caching/memory?view=aspnetcore-10.0 [Accessed 22 Apr. 2026].
- tdykstra (2025c). Integration tests in ASP.NET Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?view=aspnetcore-10.0&pivots=xunit [Accessed 7 Jun. 2026].
- tdykstra (2025d). Model validation in ASP.NET Core MVC. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/mvc/models/validation?view=aspnetcore-10.0 [Accessed 19 Apr. 2026].
- tdykstra (2025e). Prevent Cross-Site Request Forgery (XSRF/CSRF) attacks in ASP.NET Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0 [Accessed 19 Apr. 2026].
- tdykstra (2026). Configuration in ASP.NET Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/fundamentals/configuration/?view=aspnetcore-10.0 [Accessed 18 Apr. 2026].
- tonerdo (2024). GitHub - tonerdo/dotnet-env: A .NET library to load environment variables from .env files. [online] GitHub. Available at: https://github.com/tonerdo/dotnet-env [Accessed 18 Apr. 2026].
- Tripathi, P. (2024). Test Driven Development: Principles, Practices, and Pragmatic Implementation. [online] Medium. Available at: https://medium.com/@tripathi.pratul/test-driven-development-a27cbea53360 [Accessed 17 Apr. 2026].
- wadepickett (2025). Static files in ASP.NET Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/fundamentals/static-files?view=aspnetcore-10.0 [Accessed 20 Apr. 2026].
- wadepickett (2026). Policy-based authorization in ASP.NET Core. [online] Microsoft.com. Available at: https://learn.microsoft.com/en-us/aspnet/core/security/authorization/policies?view=aspnetcore-10.0 [Accessed 22 Apr. 2026].
- Wilkinson, D. (2021). How to make your first GET API call in C# .NET Core. [online] Medium. Available at: https://medium.com/bgl-tech/how-to-make-your-first-get-api-call-in-c-net-core-501134ee6e19 [Accessed 19 Apr. 2026].
- Xunit.net. (2025a). Home | xUnit.net. [online] Available at: https://xunit.net/?tabs=cs [Accessed 20 Apr. 2026].
- Xunit.net. (2025b). Sharing Context between Tests | xUnit.net. [online] Available at: https://xunit.net/docs/shared-context [Accessed 21 Apr. 2026].
- Yash (2025). System Design Mock Interview: Docker. [online] Medium. Available at: https://medium.com/system-design-interviews-simplified/system-design-mock-interview-docker-11e1a53afc2a [Accessed 8 Jun. 2026].
