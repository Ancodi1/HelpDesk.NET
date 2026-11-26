# HelpDesk.NET

[Español](README.es.md) · [Architecture](docs/ARCHITECTURE.md) · [Security](docs/SECURITY.md)

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![Angular 22](https://img.shields.io/badge/Angular-22-DD0031?logo=angular&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql&logoColor=white)

A full-stack help desk for tracking support requests from creation through resolution.
Built as an educational portfolio project, it demonstrates a .NET API, a standalone
Angular client, relational persistence, authorization and automated testing.

Support teams need a shared view of incidents without exposing every request to every
account. HelpDesk.NET records requests, assigns responsibility and preserves a
conversation and selected changes while enforcing access rules on the server.

## Features

- Create and browse tickets with search, filters and pagination.
- Manage ticket details, priority, category, assignment and permitted status transitions.
- Read and post paginated comments; review a paginated activity history.
- Manage the user directory and roles; protect the last administrator.
- Register and sign in using JWT authentication. The browser session is held in memory
  and is lost on reload.
- Optionally run an isolated demo with fictitious shared accounts and resettable data.

The activity history records changes to status, priority, category and assignment
from the time the feature was introduced; it does not reconstruct earlier changes.
The Angular interface does not offer ticket deletion.

## Roles and permissions

| Role | Access |
| --- | --- |
| **User** | Create tickets; view and comment on tickets they created. |
| **Technician** | Create tickets; view and comment on tickets they created or are assigned. Change status only on assigned tickets. |
| **Admin** | View and manage all tickets, assign eligible users and administer the user directory and roles. |

The API enforces permissions on every request; client guards support navigation only.
Registration creates a User. The first Admin is provisioned separately with an
interactive tool; an administrator can then change other users' roles.

## Technology

- **Backend:** C#, .NET 10 LTS, ASP.NET Core Minimal APIs, Entity Framework Core and Npgsql.
- **Frontend:** Angular 22, TypeScript, RxJS and SCSS; standalone components and reactive forms.
- **Database:** PostgreSQL 16; EF Core migrations are applied explicitly.
- **Validation:** xUnit, ASP.NET Core TestServer, Vitest and isolated PostgreSQL integration tests.
- **Delivery preparation:** Docker multi-stage image and GitHub Actions workflow. Neither deploys the application.

## Architecture

```mermaid
flowchart LR
    Browser[Browser / Angular] -->|HTTP and JWT| API[ASP.NET Core API]
    API -->|EF Core / Npgsql| DB[(PostgreSQL)]
    Admin[Admin bootstrap CLI] -->|explicit operation| DB
    Demo[Demo CLI] -->|verified demo target| DB
```

Angular and the API can run separately during development. The production image serves
the compiled frontend and API from one origin. The demo uses a separate, explicitly
verified database; the diagram does not imply that it shares normal application data.
Endpoints are grouped by feature under `HelpDesk.Api/Endpoints`; authorization and
business rules remain in the existing simple structure.

## Repository

```text
HelpDesk.Api/             API, models, authorization, endpoints and migrations
HelpDesk.Web/             Angular application
HelpDesk.Tests/           .NET unit and PostgreSQL integration tests
HelpDesk.AdminBootstrap/  Interactive first-Admin provisioning tool
HelpDesk.Demo/            Private demo initialization and restoration tool
scripts/                  Isolated PostgreSQL and recovery validation
.github/workflows/        CI workflow; no deployment
docs/                     Architecture, operations and security guides
Dockerfile                Multi-stage frontend and API image
```

## Run locally

### Prerequisites

- .NET SDK **10.0.115** or a later patch in the **10.0.1xx** feature band; see `global.json`.
- Node.js **24.15.0** and npm **11.12.1** are the versions used in CI. Other supported
  versions are listed in the [Angular compatibility table](https://angular.dev/reference/versions).
- PostgreSQL 16 and an **explicitly authorized development database** owned by a
  non-superuser role able to apply the migrations. Never point setup or tests at a
  database whose contents you need to preserve without first reviewing the operation.
- Python 3 for the example below; Docker and PostgreSQL client tools for the isolated
  integration workflow.

### 1. Restore and configure

From the repository root:

```bash
dotnet restore HelpDesk.NET.slnx --locked-mode
dotnet tool restore --tool-manifest dotnet-tools.json
npm --prefix HelpDesk.Web ci
```

Store `ConnectionStrings:DefaultConnection`, `Jwt:Issuer`, `Jwt:Audience` and
`Jwt:SigningKeyBase64` outside the repository. In Development, the following example
reads a connection string without echoing it and generates a signing key once:

```bash
python3 - <<'PY'
import base64, getpass, json, secrets, subprocess
connection = getpass.getpass('Authorized development connection string: ')
if not connection.strip():
    raise SystemExit('A connection string is required.')
settings = {
    'ConnectionStrings:DefaultConnection': connection,
    'Jwt:Issuer': 'HelpDesk.Local',
    'Jwt:Audience': 'HelpDesk.Local.Client',
    'Jwt:SigningKeyBase64': base64.b64encode(secrets.token_bytes(64)).decode(),
}
result = subprocess.run(['dotnet', 'user-secrets', 'set', '--project',
    'HelpDesk.Api/HelpDesk.Api.csproj'], input=json.dumps(settings), text=True,
    capture_output=True)
if result.returncode:
    raise SystemExit('Could not save the development configuration.')
print('Development configuration saved outside the repository.')
PY
```

Run this only when setting up the environment: generating a new signing key invalidates
existing tokens. User Secrets are not encrypted. See [authentication](docs/AUTHENTICATION.md)
for configuration and safe handling; do not print or commit secret values.

### 2. Prepare the database and start

After verifying the destination and authorizing schema changes, apply the existing
migrations explicitly; the API does not migrate on startup:

```bash
dotnet ef database update --project HelpDesk.Api --startup-project HelpDesk.Api --context HelpDeskDbContext -- --environment Development
dotnet run --project HelpDesk.Api --launch-profile http
```

In another terminal:

```bash
npm --prefix HelpDesk.Web start
```

Open `http://localhost:4200`. The Angular development proxy forwards `/api` to the API
at `http://localhost:5085`. Register a User through the UI. To manage users, follow
the [first-Admin bootstrap instructions](docs/AUTHENTICATION.md#etapa-94-inicialización-del-primer-admin-mediante-cli);
the tool requires an explicit destination and interactive confirmation.

## Docker

The image has been built locally and its non-root runtime and health endpoints have
been tested against an isolated database. Build it without publishing:

```bash
docker build -t helpdesk:local .
```

Running the production image requires external JWT and database configuration, an
already migrated authorized database, explicit hosts and a suitable HTTPS/proxy
setup. Follow [production hosting](docs/DEPLOYMENT.md) before running it; the image
does not initialize the database. Deployment to Render is postponed indefinitely.

## Tests

The latest local validation passed **759 .NET tests** (337 without PostgreSQL and
422 with isolated PostgreSQL), **431 Angular tests**, and **7 Python guard tests**,
with no failures or skips in the .NET suites. This is local evidence, not a CI badge.

```bash
dotnet build HelpDesk.NET.slnx -c Release --no-restore
dotnet test HelpDesk.NET.slnx -c Release --no-build --no-restore --filter 'Category!=PostgreSQL'
npm --prefix HelpDesk.Web test -- --watch=false
npm --prefix HelpDesk.Web run build -- --configuration production
python3 -m unittest discover -s scripts -p 'test_*.py'
git diff --check
```

For PostgreSQL integration, use the existing isolated workflow only after reviewing its
requirements and effects:

```bash
python3 scripts/ci_postgres.py
```

It creates disposable containers, volumes, roles and credentials, applies existing
migrations and runs tests, then performs a backup/restore drill on a second disposable
cluster. It needs Docker, `psql`, `pg_dump` and `pg_restore`; see
[CI and recovery](docs/CI_RECOVERY.md). Never substitute a normal development or
production connection for the test targets.

## Security and technical decisions

Passwords use ASP.NET Core Identity's password hasher; JWT signatures, account
existence and current role are checked by the API. Rate limits and input limits protect
selected writes. Ticket visibility is applied to database queries; sensitive concurrent
changes use transactions and explicit PostgreSQL locks. A dummy hash reduces avoidable
login timing differences, but registration still reveals an existing email through its
`409` response. This is a documented limitation, not a claim of complete enumeration
protection. See [security](docs/SECURITY.md) and [authentication](docs/AUTHENTICATION.md).

## Documentation and status

- [Architecture and decision history](docs/ARCHITECTURE.md)
- [Progress and local validation](docs/PROGRESS.md)
- [Demo mode and its limitations](docs/DEMO.md)
- [Production configuration and Render preparation](docs/DEPLOYMENT.md)
- [CI, isolated integration and recovery](docs/CI_RECOVERY.md)
- [Frontend development](HelpDesk.Web/README.md)

The project is locally validated and prepared for portfolio review. It is **not publicly
deployed**; the GitHub Actions workflow still needs a real run on the final commit.
The [media directory](docs/media/README.md) is reserved for real screenshots and a
demonstration video; none are represented here yet.
