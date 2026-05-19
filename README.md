# Sponsorship Approval API

Backend for an internal sponsorship-request approval workflow. Staff submit requests, managers approve them, finance signs off, and every step is captured in an audit trail.

**Stack:** ASP.NET Core 8 Minimal APIs · MediatR (CQRS) · EF Core 8 · PostgreSQL · JWT

---

## Table of contents
1. [What it does](#what-it-does)
2. [Test login accounts](#test-login-accounts)
3. [Run locally](#run-locally)
4. [Architecture](#architecture)
5. [CQRS layout](#cqrs-layout)
6. [Workflow logic](#workflow-logic)
7. [Role-based access (RBAC)](#role-based-access-rbac)
8. [Database schema](#database-schema)
9. [API surface](#api-surface)
10. [Configuration](#configuration)
11. [Repository layout](#repository-layout)

---

## What it does

Staff submit sponsorship requests (events, conferences, charity, etc.). Each request flows through:

```
Draft -> Pending Manager Approval -> Pending Finance Review -> Approved
                          \-> Rejected           /
                                Cancelled
```

The system handles **request submission, manager approval, finance review, status tracking, and full audit history**.

## Test login accounts

The database is seeded automatically on first boot with one user per role:

| Role          | Email                            | Password         |
|---------------|----------------------------------|------------------|
| Requestor     | requestor@sponsorship.local      | Requestor@123    |
| Manager       | manager@sponsorship.local        | Manager@123      |
| Finance Admin | finance@sponsorship.local        | Finance@123      |
| System Admin  | admin@sponsorship.local          | Admin@123        |

A self-service `POST /api/v1/auth/register` endpoint creates new accounts in the Requestor role. Granting any other role requires an existing System Admin.

## Run locally

### Option 1 — Docker Compose (recommended)

Brings up Postgres + the API in two containers. No local Postgres needed.

```powershell
docker compose up --build
# API -> http://localhost:5080 (Swagger at /swagger)
# DB  -> localhost:5432 (postgres/postgres, db: sponsorship)
```

The API waits for the DB's `pg_isready` healthcheck before booting, then `DbInitializer.InitialiseAsync` migrates and seeds on first start. Uploaded files persist in the `sponsorship-uploads` named volume across rebuilds.

### Option 2 — Docker (one container, bring your own Postgres)

```powershell
docker build -t sponsorship-api .
docker run -p 8080:8080 `
  -e JWT__SECRET="any-string-at-least-32-characters-long" `
  -e DATABASE_URL="postgresql://postgres:postgres@host.docker.internal:5432/sponsorship" `
  sponsorship-api
# API -> http://localhost:8080 (Swagger at /swagger)
```

### Option 3 — Local Postgres + dotnet run

Requires .NET 8 SDK and a local Postgres (`createdb sponsorship`).

```powershell
# from this backend/ directory
dotnet ef database update --project src/SponsorshipApp.Infrastructure --startup-project src/SponsorshipApp.Api
dotnet run --project src/SponsorshipApp.Api
# -> http://localhost:5080/swagger
```

You can skip the explicit `dotnet ef database update` — `DbInitializer.InitialiseAsync` runs `MigrateAsync()` then seeds on every boot.

Default connection string lives in [appsettings.json](src/SponsorshipApp.Api/appsettings.json) (`Host=localhost;Port=5432;Database=sponsorship;Username=postgres;Password=postgres`). Override via `ConnectionStrings__DefaultConnection` or `DATABASE_URL` env var.

### Option 4 — Point at a hosted Postgres (e.g. Neon)

```powershell
$env:DATABASE_URL = "postgresql://user:pass@ep-xxx.neon.tech/sponsorship?sslmode=require"
$env:JWT__SECRET  = "any-string-at-least-32-characters-long-please"
dotnet run --project src/SponsorshipApp.Api
```

The connection-string parser in [DependencyInjection.cs](src/SponsorshipApp.Infrastructure/DependencyInjection.cs) handles both libpq key=value and `postgres://` URI formats, so the same `DATABASE_URL` works on Render, Railway, Fly, and Neon.

---

## Architecture

### Clean Architecture, 4 projects

```
backend/
  src/
    SponsorshipApp.Domain/          <- entities + enums + permission catalogue + domain exceptions (no deps)
    SponsorshipApp.Application/     <- MediatR CQRS commands/queries + handlers, DTOs (depends on Domain)
    SponsorshipApp.Infrastructure/  <- EF Core, JWT, BCrypt, CurrentUser, file storage (depends on Application)
    SponsorshipApp.Api/             <- Minimal API endpoint groups, Program.cs, middleware (depends on all)
```

- **Domain** holds entities (`User`, `Role`, `RolePermission`, `UserRoleAssignment`, `SponsorshipRequest`, `SponsorshipType`, `ApprovalHistory`) and enums (`UserRole`, `RequestStatus`, `WorkflowAction`). Zero framework dependencies.
- **Application** defines `IApplicationDbContext`, `ICurrentUser`, `IJwtTokenService`, `IPasswordHasher`, `IFileStorage` plus every MediatR command/query and handler. All business and workflow logic lives here.
- **Infrastructure** implements `ApplicationDbContext` (EF Core + Npgsql), JWT generation/validation, BCrypt password hashing, `CurrentUser` (reads JWT claims via `IHttpContextAccessor`), and `LocalFileStorage`.
- **Api** wires everything in [Program.cs](src/SponsorshipApp.Api/Program.cs): JWT bearer auth, Swagger w/ Bearer-token UI, exception middleware, CORS, endpoint-group mapping, and `DbInitializer` (migrate + seed on startup).

### Minimal APIs + CQRS

Controllers are gone. Each feature is a `MapGroup` in [src/SponsorshipApp.Api/Endpoints/](src/SponsorshipApp.Api/Endpoints/), and every route handler does only three things: bind the request, dispatch a MediatR command/query, and shape the response.

```csharp
group.MapPost("/{id:guid}/submit", async (Guid id, ISender mediator, CancellationToken ct) =>
    Results.Ok(await mediator.Send(new SubmitRequestCommand(id), ct)))
    .RequireAuthorization(Permissions.Request.Submit);
```

Authorization stays the same as the original design: any policy name containing a `.` is built lazily into a `PermissionRequirement` by [PermissionPolicyProvider](src/SponsorshipApp.Api/Authorization/PermissionAuthorization.cs), so `.RequireAuthorization("request.submit")` just works without registering each permission up front.

## CQRS layout

Each feature folder under `Application/` has the same shape — commands mutate, queries read, both implement `MediatR.IRequest<T>` and live next to their handler in one file:

```
Application/
  Auth/
    Commands/    LoginCommand.cs, RegisterCommand.cs
    Queries/     GetCurrentUserQuery.cs
    Dtos/        AuthDtos.cs
  Requests/
    Commands/    CreateDraft, UpdateDraft, Submit, Cancel, DecisionCommands (4 in one file)
    Queries/     ListRequests, GetRequest, PendingCount
    Common/      RequestHelpers.cs    (AuthorizeView / LoadWithDetails / AddHistory / MapDetail)
    Dtos/        RequestDtos.cs
  Admin/
    Roles/{Commands,Queries}
    SponsorshipTypes/{Commands,Queries}
    Users/{Commands,Queries,Common/UserMapper.cs}
    Dtos/        AdminDtos.cs
  Uploads/{Commands,Queries,Dtos}
```

`AddApplication` in [Application/DependencyInjection.cs](src/SponsorshipApp.Application/DependencyInjection.cs) scans the assembly and registers every handler — adding a new feature is just dropping a `IRequest<T>` + `IRequestHandler<T,_>` pair in the right folder. No manual wiring.

**MediatR version is pinned to `12.4.1`** (Apache-2.0). Do not bump to v13+ without a commercial licence.

## Workflow logic

Each transition handler:

1. Verifies the actor's **permission** for the transition (e.g. `request.manager.approve`).
2. Verifies the **current status** allows the transition (e.g. you can't approve a `Draft`).
3. Mutates the entity (status, actor IDs, timestamps, remarks).
4. Appends an `ApprovalHistory` row inside the same `SaveChangesAsync` — so audit can never drift from state.

Transitions:

| From                     | Action            | To                       | Required permission                    |
|--------------------------|-------------------|--------------------------|----------------------------------------|
| (none)                   | Create draft      | Draft                    | request.create                         |
| Draft                    | Update            | Draft                    | request.update (owner or SystemAdmin)  |
| Draft                    | Submit            | PendingManagerApproval   | request.submit (owner or SystemAdmin)  |
| Draft / Pending*         | Cancel            | Cancelled                | request.cancel (owner or SystemAdmin)  |
| PendingManagerApproval   | Manager Approve   | PendingFinanceReview     | request.manager.approve                |
| PendingManagerApproval   | Manager Reject    | Rejected                 | request.manager.reject                 |
| PendingFinanceReview     | Finance Approve   | Approved                 | request.finance.approve                |
| PendingFinanceReview     | Finance Reject    | Rejected                 | request.finance.reject                 |

Domain exceptions are translated to HTTP by [ExceptionHandlingMiddleware](src/SponsorshipApp.Api/Middleware/ExceptionHandlingMiddleware.cs):

| Exception               | HTTP |
|-------------------------|------|
| `NotFoundException`     | 404  |
| `ForbiddenException`    | 403  |
| `WorkflowException`     | 409  |
| `DomainException`       | 400  |
| anything else           | 500  |

## Role-based access (RBAC)

Permission-based, not role-based. Roles are bags of permissions; checks always go through permissions.

```
User  -+- has many -> Role  --- has many -->  Permission (string key)
       |
       +- multiple roles per user, effective permissions = union
```

- **Permissions** are string keys like `request.read`, `request.manager.approve` — catalogued in [Permissions.cs](src/SponsorshipApp.Domain/Authorization/Permissions.cs). New features add their permissions here so the admin UI can discover them.
- **Roles** group permissions. Four roles are seeded as system roles (`Requestor`, `Manager`, `FinanceAdmin`, `SystemAdmin`) and **cannot be deleted or renamed** — but their permission sets can be edited.
- **Custom roles** can be created at runtime by a System Admin via `POST /api/v1/roles`, with any combination of permissions.
- **Users can hold multiple roles** (many-to-many). Effective permissions are the union of all assigned roles.

### Enforcement (defence in depth)

1. **Endpoint** — every route declares `.RequireAuthorization(Permissions.Request.X)`. The lazy `PermissionPolicyProvider` builds a policy on demand for any permission key.
2. **Handler** — re-checks the permission via `ICurrentUser` and applies workflow rules (e.g. only the owner or SystemAdmin can edit a draft).
3. **List filtering** — `ListRequestsQueryHandler` scopes results by permission: reviewers with `request.manager.approve` see the manager queue; those with `request.finance.approve` see the finance queue; everyone else sees only their own.

### Claims & tokens

Login issues a JWT containing both `role` claims (one per assigned role name) and `perm` claims (one per granted permission key, claim type `"perm"`). The backend re-validates every request against the JWT's `perm` claims; the client never needs to round-trip to check.

### Built-in role defaults

| Role          | Permissions                                                                                        |
|---------------|----------------------------------------------------------------------------------------------------|
| Requestor     | request.read, request.create, request.update, request.submit, request.cancel                       |
| Manager       | request.read, request.manager.approve, request.manager.reject                                      |
| Finance Admin | request.read, request.finance.approve, request.finance.reject                                      |
| System Admin  | all `request.*` permissions + full admin (roles, users, sponsorship types)                         |

## Database schema

```
users                (id, email UNIQUE, password_hash, full_name, department, is_active, created_at, updated_at)
roles                (id, name UNIQUE, description, is_system_role, created_at, updated_at)
role_permissions     (id, role_id FK, permission)
user_roles           (id, user_id FK, role_id FK)
sponsorship_types    (id, name UNIQUE, description, is_active, created_at, updated_at)
sponsorship_requests (id, title, requestor_id FK, department, sponsorship_type_id FK,
                      event_name, event_date, requested_amount, purpose, expected_benefit,
                      remarks, supporting_document_url, status, submitted_at,
                      manager_id FK?, manager_actioned_at, manager_remarks,
                      finance_admin_id FK?, finance_actioned_at, finance_remarks,
                      created_at, updated_at)
approval_history     (id, sponsorship_request_id FK, actor_id FK, actor_name, actor_roles,
                      action, from_status, to_status, remarks, created_at)
```

Schema is defined via EF Core fluent configurations in [Persistence/Configurations/](src/SponsorshipApp.Infrastructure/Persistence/Configurations/). Initial migration is committed at [Persistence/Migrations/](src/SponsorshipApp.Infrastructure/Persistence/Migrations/).

- All foreign keys use `OnDelete(Restrict)` except `approval_history -> request` which cascades (audit history is owned by the request).
- Enum columns are stored as integers (compact + index-friendly).
- Indexes on `status` and `requestor_id` for the common list queries.

To add a migration:

```powershell
dotnet ef migrations add <Name> --project src/SponsorshipApp.Infrastructure --startup-project src/SponsorshipApp.Api
```

## API surface

Routes use a literal `/api/v1/...` prefix. Swagger documents the whole surface at `/swagger`. There is no version-negotiation infrastructure — if a v2 is ever needed, add a second `MapGroup("/api/v2/...")`.

```
POST   /api/v1/auth/register
POST   /api/v1/auth/login
GET    /api/v1/auth/me

GET    /api/v1/requests?status=...&mine=true
GET    /api/v1/requests/pending-count
POST   /api/v1/requests
GET    /api/v1/requests/{id}
PUT    /api/v1/requests/{id}
POST   /api/v1/requests/{id}/submit
POST   /api/v1/requests/{id}/cancel
POST   /api/v1/requests/{id}/manager/approve
POST   /api/v1/requests/{id}/manager/reject
POST   /api/v1/requests/{id}/finance/approve
POST   /api/v1/requests/{id}/finance/reject

GET    /api/v1/sponsorship-types?includeInactive=false
POST   /api/v1/sponsorship-types            (admin)
PUT    /api/v1/sponsorship-types/{id}       (admin)
DELETE /api/v1/sponsorship-types/{id}       (admin, soft-disables if in use)

GET    /api/v1/users                        (admin)
GET    /api/v1/users/{id}                   (admin)
POST   /api/v1/users                        (admin)
PUT    /api/v1/users/{id}                   (admin, profile)
PUT    /api/v1/users/{id}/roles             (admin, assign role IDs)

GET    /api/v1/roles                        (admin)
GET    /api/v1/roles/{id}                   (admin)
POST   /api/v1/roles                        (admin)
PUT    /api/v1/roles/{id}                   (admin, name/desc + permissions)
DELETE /api/v1/roles/{id}                   (admin, only non-system, unassigned)
GET    /api/v1/roles/permissions/catalog    (admin, list every permission)

POST   /api/v1/uploads                      (multipart/form-data, field: "file")
GET    /api/v1/uploads/{storageKey}         (returns the file, requires request.read)
GET    /api/v1/uploads/{storageKey}/meta    (filename + size + content type)

GET    /health                              (liveness probe)
```

## Configuration

The API will refuse to start unless `Jwt:Secret` is at least 32 characters. In dev it falls back to [appsettings.json](src/SponsorshipApp.Api/appsettings.json); in any other environment set these env vars (env wins over `appsettings.json`):

| Env var                              | Purpose                                                                          |
|--------------------------------------|----------------------------------------------------------------------------------|
| `JWT__SECRET`                        | JWT HMAC signing key, **min 32 chars**                                           |
| `JWT__ISSUER`                        | JWT `iss` claim (default `SponsorshipApp`)                                       |
| `JWT__AUDIENCE`                      | JWT `aud` claim (default `SponsorshipApp.Clients`)                               |
| `DATABASE_URL`                       | Postgres connection — accepts libpq or `postgres://` URI form                    |
| `ConnectionStrings__DefaultConnection` | Alternative to `DATABASE_URL`, libpq format                                    |
| `CORS__ORIGINS`                      | Comma-separated allowed origins, default `http://localhost:4200`                |
| `FileStorage__RootPath`              | Upload directory, default `uploads` (mount as a volume in prod)                 |
| `ASPNETCORE_URLS`                    | e.g. `http://+:8080` (set in the Dockerfile)                                     |

Upload caps live in code: Kestrel and form options are pinned to **12 MB** in [Program.cs](src/SponsorshipApp.Api/Program.cs); the upload endpoint enforces a **10 MB** limit plus an allow-list of extensions/content types in [UploadConstraints](src/SponsorshipApp.Application/Common/Files/UploadOptions.cs).

## Repository layout

```
backend/
  SponsorshipApp.slnx
  Dockerfile
  docker-compose.yml       <- Postgres + API for local dev
  .dockerignore
  CLAUDE.md                <- agent guidance
  README.md                <- you are here
  src/
    SponsorshipApp.Domain/
    SponsorshipApp.Application/  <- CQRS handlers
    SponsorshipApp.Infrastructure/  <- EF migrations, JWT, BCrypt, LocalFileStorage
    SponsorshipApp.Api/
      Authorization/       <- PermissionPolicyProvider + RequirePermission attribute
      Endpoints/           <- Minimal API groups (one per feature)
      Middleware/          <- ExceptionHandlingMiddleware
      Program.cs
      appsettings.json
```
