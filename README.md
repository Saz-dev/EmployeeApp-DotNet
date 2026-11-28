# EmployeeApp - .NET Training

An **Employee & Department Management** capstone that grows from a Week 1 C# console app (in-memory data, LINQ, xUnit, async)
into a Week 2 ASP.NET Core Web API (layered architecture, DI, middleware, EF Core + SQLite, validation, JWT security).
One domain, one codebase: the same `Employee` / `Department` model, the same service and the same query rules run in both the
console app (in-memory repositories) and the API (EF Core repositories).

* **Domain choice:** Employee & Department Management (the repo's seed already used it). Kept for all weeks.
* **SDK:** the training documents do not fix a version. Only **.NET SDK 10.0.404** is installed here, so every project targets `net10.0`
  and all Microsoft packages are pinned to the matching `10.0.15` line (NuGet's newest EF Core, 11.0, targets net11 and will not restore on SDK 10).
  Confirm your team's baseline and change `TargetFramework` + package versions together if it differs.
* **Database:** SQLite file (`employeeapp.db`) - zero install. EF Core code is provider-neutral; see [Known limitations](#known-limitations).

## Contents
1. [Solution structure](#solution-structure) · 2. [Quick start](#quick-start) · 3. [Console app](#run-the-console-app-week-1) · 4. [Web API](#run-the-web-api-week-2)
5. [Database & migrations](#database--migrations) · 6. [Authentication & authorization](#authentication--authorization) · 7. [Tests](#tests)
8. [Example requests/responses](#example-requests-and-responses) · 9. [Documentation index](#documentation--evidence-index) · 10. [Known limitations](#known-limitations)

## Solution structure
```text
EmployeeApp.slnx          (SDK 10 default solution format; `dotnet build`, `dotnet test` etc. work the same)
├── src/
│   ├── EmployeeApp.Domain/          entities: Employee, Department (encapsulated state, invariants)
│   ├── EmployeeApp.Application/     DTOs, validators, services, repository INTERFACES, LINQ analytics, async CSV exporter
│   ├── EmployeeApp.Infrastructure/  EF Core DbContext, migrations, EF + in-memory repositories, seed data
│   ├── EmployeeApp.Api/             controllers, middleware, JWT, OpenAPI, DI composition root
│   └── EmployeeApp.Console/         Week 1 console app (menu, LINQ showcase, async export)
├── exercises/
│   ├── Week1/Day1/original-seed/    your original Program.cs/Employee.cs (kept as .txt: they did not compile)
│   ├── Week1/Day2/EmployeeApp.OrderManagement/   Day 2 order-management class library (separate from the capstone)
│   └── LeetCode/                    the five assigned Easy problems
├── tests/
│   ├── EmployeeApp.UnitTests/       129 xUnit tests (no I/O, deterministic)
│   └── EmployeeApp.IntegrationTests/ 37 tests: real HTTP pipeline + real migrations on isolated in-memory SQLite
├── docs/                            architecture, UML, pipeline, status codes, interview prep, gate checklists, evidence
├── requests/api-tests.http          success + failure requests
└── scripts/                         dev-secrets.sh (local secrets), demo-api.sh (reproducible API evidence)
```
Dependency rule (checked by the project references): `Api → Application ← Infrastructure`, everything → `Domain`. `Application` knows nothing about HTTP or EF Core. Details: [docs/architecture.md](docs/architecture.md).

## Quick start
Prerequisite: .NET SDK 10.x (`dotnet --version`).
```bash
dotnet restore                 # download packages for every project
dotnet build                   # compile the whole solution
dotnet test                    # unit + integration tests (166 tests)
dotnet tool restore            # installs the local dotnet-ef tool (needed only for migrations)
```

## Run the console app (Week 1)
```bash
dotnet run --project src/EmployeeApp.Console
```
Menu: `1` list · `2` search (ID or text) · `3` add · `4` departments · `5` LINQ report (11 queries) · `6` async CSV export (**Ctrl+C cancels**) · `0` exit.
It reads input with `TryParse`, so `abc` as a salary or ID is reported instead of crashing. Piped input works too:
`printf '2\n1\n3\n0\n' | dotnet run --project src/EmployeeApp.Console`.
Three sample sessions: [docs/daily-evidence/day01-console-samples.txt](docs/daily-evidence/day01-console-samples.txt).

## Run the Web API (Week 2)
```bash
scripts/dev-secrets.sh                                   # 1. one-time: stores a random JWT key + demo passwords in user-secrets (outside the repo)
dotnet run --project src/EmployeeApp.Api --launch-profile http   # 2. Development: applies migrations + seeds 10 employees / 5 departments
```
* API: <http://localhost:5295> · Swagger UI: <http://localhost:5295/swagger> · OpenAPI JSON: <http://localhost:5295/openapi/v1.json> (saved copy: [docs/openapi.json](docs/openapi.json))
* HTTP client file: [requests/api-tests.http](requests/api-tests.http) · one-shot proof: `scripts/demo-api.sh` (starts the API, runs 10 scenarios, prints real responses).
* The API refuses to start without `Jwt:Key` (min 32 chars) - this is intentional (fail fast, no default secret).

### Configuration, environments and secrets
| Setting | Where it lives | Notes |
|---|---|---|
| `ConnectionStrings:Default` | `appsettings.json` | `Data Source=employeeapp.db` (SQLite file, created next to the API) |
| `Database:MigrateOnStartup`, `Database:SeedSampleData` | `appsettings.Development.json` = true, `appsettings.Production.json` = false | Production applies migrations explicitly (below) |
| `Logging:*` | per-environment appsettings | Development logs EF SQL; Production logs warnings + app info |
| **`Jwt:Key`** (secret) | **user-secrets / env var `Jwt__Key`** | never in a committed file |
| **`DemoUsers:AdminPassword`, `DemoUsers:ViewerPassword`** (secrets) | **user-secrets / env vars `DemoUsers__AdminPassword`...** | a user with no configured password cannot log in |
| `Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpiryMinutes` | `appsettings.json` | not secret |

Precedence (later wins): `appsettings.json` → `appsettings.{Environment}.json` → user-secrets (Development only) → environment variables → command line.
Production example: `Jwt__Key="$(openssl rand -base64 48)" DemoUsers__AdminPassword=... ASPNETCORE_ENVIRONMENT=Production dotnet run --project src/EmployeeApp.Api`.
`scripts/dev-secrets.sh` only touches the local user-secrets store. The demo passwords that appear in `requests/api-tests.http` (and are the script's defaults) are local-development values only - pass your own as arguments, and never reuse them anywhere real.

## Database & migrations
* Provider: EF Core 10 + SQLite. Entities: `Department` 1 ──── * `Employee` (FK `DepartmentId`, `DeleteBehavior.Restrict`, unique index on `Employee.Email` and `Department.Name`).
* Fluent API configuration: `src/EmployeeApp.Infrastructure/Data/AppDbContext.cs`. Migration: `src/EmployeeApp.Infrastructure/Migrations/20261128092723_InitialCreate`.
```bash
dotnet tool restore
dotnet dotnet-ef database update -p src/EmployeeApp.Infrastructure -s src/EmployeeApp.Api          # create / upgrade the database
dotnet dotnet-ef migrations add <Name> -p src/EmployeeApp.Infrastructure -s src/EmployeeApp.Api -o Migrations   # after changing entities
dotnet dotnet-ef migrations script -p src/EmployeeApp.Infrastructure -s src/EmployeeApp.Api       # SQL for a DBA / production deploy
rm src/EmployeeApp.Api/employeeapp.db*                                                              # reset local data
```
In Development the API migrates + seeds itself on startup, so `database update` is optional. Query behaviour (AsNoTracking, `Include`, paging in SQL) and the captured SQL: [docs/week2/day09-ef-core.md](docs/week2/day09-ef-core.md).

## Authentication & authorization
* **Authentication = "who are you?"** `POST /api/auth/login` checks credentials and returns a signed **JWT** (HS256) carrying claims `sub`, `name`, `role`, `jti`.
* **Authorization = "what may you do?"** Roles: `Admin`, `Viewer`. Policy `CanManage` (requires authenticated user in role `Admin`) guards every write. Reads need any valid token.
* **401 vs 403:** `401 Unauthorized` = *we do not know who you are* (missing, malformed, expired or badly signed token; response carries `WWW-Authenticate: Bearer`).
  `403 Forbidden` = *we know who you are, and you are not allowed* (a valid `Viewer` token calling `DELETE`).

| Scenario (Gate 2) | Request | Result |
|---|---|---|
| Authorized succeeds | `GET /api/employees` with viewer token | **200** |
| Unauthenticated rejected | `GET /api/employees` without token | **401** |
| Authenticated but forbidden | `DELETE /api/employees/1` with viewer token | **403** |

Real captured output: [docs/daily-evidence/day10-security-and-api-demo.txt](docs/daily-evidence/day10-security-and-api-demo.txt). Automated: `AuthorizationTests` in the integration project.
More: [docs/security.md](docs/security.md).

## API endpoints
| Method | Route | Purpose | Auth | Success | Failure codes |
|---|---|---|---|---|---|
| POST | `/api/auth/login` | exchange credentials for JWT | anonymous | 200 | 401 |
| GET | `/api/employees` | list: `departmentId`, `search`, `minSalary`, `maxSalary`, `sortBy` (Name\|Salary\|HireDate), `descending`, `page`, `pageSize` (1-100, default 20) | any user | 200 | 400, 401 |
| GET | `/api/employees/{id}` | one employee | any user | 200 | 401, 404 |
| POST | `/api/employees` | create | Admin | 201 + `Location` | 400, 401, 403, 409 |
| PUT | `/api/employees/{id}` | full replacement | Admin | 200 | 400, 401, 403, 404, 409 |
| DELETE | `/api/employees/{id}` | delete | Admin | 204 | 401, 403, 404 |
| GET | `/api/departments` | list with employee counts | any user | 200 | 401 |
| GET | `/api/departments/{id}` | one department | any user | 200 | 401, 404 |
| POST | `/api/departments` | create | Admin | 201 | 400, 401, 403, 409 |
| GET | `/health` | liveness | anonymous | 200 | - |
| GET | `/api/diagnostics/lifetimes` | demonstrates DI lifetimes | anonymous | 200 | - |

All errors are RFC 7807 `application/problem+json` and never include stack traces; each carries a `correlationId` that matches the `X-Correlation-Id` response header and the server log line. Full table: [docs/api-status-codes.md](docs/api-status-codes.md).

## Tests
```bash
dotnet test                                              # everything
dotnet test tests/EmployeeApp.UnitTests                  # 129 fast unit tests
dotnet test tests/EmployeeApp.IntegrationTests           # 37 integration tests (each class gets its own throw-away in-memory SQLite DB; your employeeapp.db is never touched)
dotnet test --filter "FullyQualifiedName~Paginate"       # a subset
```
Latest verified run: [docs/daily-evidence/build-and-test-log.txt](docs/daily-evidence/build-and-test-log.txt). The Day 5 injected-defect story (failing run → fix → passing run): [docs/week1/day05-gate1-walkthrough.md](docs/week1/day05-gate1-walkthrough.md).

## Example requests and responses
```http
POST /api/auth/login            {"username":"admin","password":"<from user-secrets>"}
200 {"accessToken":"<jwt>","tokenType":"Bearer","expiresAt":"2026-11-28T10:00:00+00:00","role":"Admin"}

GET /api/employees?departmentId=1&sortBy=Salary&descending=true&pageSize=2        Authorization: Bearer <jwt>
200 {"items":[{"id":5,"fullName":"Karthik Raja","email":"karthik@example.com","jobTitle":"Senior Engineer","salary":120000,
               "hireDate":"2017-05-05","phoneNumber":null,"departmentId":1,"departmentName":"Engineering"}, ...],
     "page":1,"pageSize":2,"totalCount":2,"totalPages":1}

POST /api/employees  {"fullName":"","email":"nope","jobTitle":"","salary":-1,"hireDate":"2999-01-01","departmentId":1}
400 {"title":"One or more validation errors occurred.","status":400,
     "errors":{"FullName":["Full name is required."],"Email":["Email is not a valid address."],"JobTitle":["Job title is required."],
               "Salary":["Salary cannot be negative."],"HireDate":["Hire date cannot be in the future."]},"correlationId":"..."}
```
More real responses (201, 401, 403, 404, 409, 204): [docs/daily-evidence/day10-security-and-api-demo.txt](docs/daily-evidence/day10-security-and-api-demo.txt).

## Documentation & evidence index
| Document | Covers |
|---|---|
| [docs/requirements-checklist.md](docs/requirements-checklist.md) | every requirement from both source documents → file → test/evidence → status |
| [docs/architecture.md](docs/architecture.md), [docs/uml.md](docs/uml.md), [docs/request-pipeline.md](docs/request-pipeline.md) | architecture diagram, UML class diagrams, middleware/request pipeline + DI lifetimes |
| [docs/api-status-codes.md](docs/api-status-codes.md) | HTTP status-code table |
| [docs/week1/](docs/week1/) | Day 1 types note · Day 2 SOLID · Day 3 LINQ table · Day 4 tooling · Day 5 Gate 1 walkthrough |
| [docs/leetcode-log.md](docs/leetcode-log.md) | five problems: approach, edge cases, complexity, lesson |
| [docs/week2/day09-ef-core.md](docs/week2/day09-ef-core.md), [docs/security.md](docs/security.md) | EF Core behaviour + SQL evidence; auth/401/403, secrets |
| [docs/interview-preparation.md](docs/interview-preparation.md) | every interview question from both documents, answered |
| [docs/gate-checklists/](docs/gate-checklists/) | Gate 1 (with quiz) and Gate 2 (with demo script) |
| [docs/assessment.md](docs/assessment.md) | rubric mapping (official weights only) + labelled self-assessment |
| [docs/daily-evidence/](docs/daily-evidence/) | raw console samples, LINQ output, async-cancel run, failing/fixed test runs, build/test log, API demo |

## Known limitations
* **SQLite, not SQL Server/PostgreSQL.** Chosen for zero-install training. `Salary` is stored as `REAL` (double) because SQLite cannot sort decimals; on a server database replace the conversion with `HasPrecision(18,2)` and add a new migration. Migrations were generated for SQLite and are not portable to another provider.
* **Demo identity only.** Two config-backed accounts (`admin`, `viewer`); no user table, password hashing store, refresh tokens or lockout. Production would use ASP.NET Core Identity or an external identity provider.
* **No resource-based authorization** (e.g. "managers edit only their department") - role/policy only.
* **No PATCH, no department update/delete endpoints, no concurrency token** - not required by the documents. Concurrent edits are last-write-wins.
* **No HTTPS redirect in Development** (enabled outside Development). Use the `https` launch profile after `dotnet dev-certs https --trust` if you need TLS locally.
* **Not run on Windows/Linux or in CI**; verified on macOS (Darwin 25.6) with SDK 10.0.404.
* Screenshots were not captured (terminal-only session); text logs are provided instead and are reproducible with the commands above.
