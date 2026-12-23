# Job Tracker: project brief for Claude Code

## Goal
A personal web app to track every job application: company, role, what was submitted, status, and follow-up dates. The user applies to many jobs a day and needs to find a company later by any fragment they remember (company name, role, JD text, email domain).

The user is a .NET developer (6+ years, C#/.NET, Azure). This project is also for practising clean architecture, EF Core, and DSA-minded coding.

## Platform
- macOS on Apple Silicon (M1). Use arm64-native tools where available.
- No paid services. Local development only. Azure is deferred; do not add any Azure dependency.

## Tech stack
- Backend: ASP.NET Core Web API on the latest .NET LTS (check the installed SDK with `dotnet --list-sdks`; target that version consistently).
- ORM: Entity Framework Core with SQL Server, migrations committed to source.
- Database: SQL Server Developer image in a container (Colima or Docker Desktop).
- Messaging: RabbitMQ in a container.
- Frontend: Angular (latest stable) with TypeScript, calling the API over HTTP.
- Tests: xUnit for backend unit tests. Angular tests with the default Angular test setup.
- Containers: Dockerfile for the API, the reminders worker, and the frontend; `docker-compose.yml` starts everything.

## Architecture (clean architecture)
```
src/
  JobTracker.Domain/          Entities, enums, status rules. No dependencies.
  JobTracker.Application/     Use cases, DTOs, validation, interfaces (ports). Depends on Domain only.
  JobTracker.Infrastructure/  EF Core DbContext, repositories, RabbitMQ publisher. Implements Application interfaces.
  JobTracker.Api/             ASP.NET Core Web API. Composition root.
  JobTracker.Reminders/       Worker service. Consumes follow-up events from RabbitMQ, writes in-app reminders.
tests/
  JobTracker.Domain.Tests/
  JobTracker.Application.Tests/
web/                          Angular app
```
Dependency rule: Domain depends on nothing; Application depends only on Domain; Infrastructure and Api depend on Application. Reminders depends on Application and Infrastructure.

## Domain (already written: src/JobTracker.Domain)
- `JobApplication` with status rules: forward moves only; Offer, Rejected, and Withdrawn are terminal; no same-status moves.
- Follow-up date cannot precede the application date. `IsFollowUpDue` is false for closed applications.
- `src/checks/DomainChecks` is a console behaviour check (17 cases). Convert these into real xUnit tests in `tests/JobTracker.Domain.Tests`, then delete the console project.

## Microservice boundary
- The API publishes `FollowUpScheduled` when a follow-up date is set.
- The Reminders worker consumes it and creates an in-app reminder when due. It owns its own table in the same SQL Server instance (separate database `JobTracker_Reminders`).
- Messaging is RabbitMQ (exchange `job-tracker`, durable queue `reminders`). Keep the messaging code behind an interface so Azure Service Bus can replace it later.

## Build order (stop and ask before each step that installs software or changes system settings)
1. Verify prerequisites: `dotnet --version`, `node --version`, `ng version`, `docker run --rm hello-world`. Report anything missing and tell the user how to install it.
2. Restore and build the existing Domain project and its checks.
3. Convert the domain checks into xUnit tests; delete the console project.
4. Application layer: `CreateApplication`, `ChangeStatus`, `ScheduleFollowUp`, `SearchApplications`, `GetApplication`, `ListApplications`, with FluentValidation or manual validation and a repository interface.
5. Infrastructure: DbContext, entity mappings, first migration, repository implementation.
6. API: minimal APIs or controllers for create, get, list, search, change status, schedule follow-up. Problem-details errors. Swagger enabled in development.
7. Messaging and Reminders worker: publish on follow-up scheduled, consume and store a reminder, expose `GET /api/reminders/due` from the API or read from the shared database.
8. Angular app: list with search and status filter, add/edit form, detail page with status history, reminders panel. Calls the API through a service with the base URL from environment config.
9. Docker: Dockerfiles, `docker-compose.yml` for SQL Server, RabbitMQ, API, Reminders, and web. One command starts all of it.
10. A `scripts/setup.sh` that checks prerequisites and prints what to install.

## Acceptance checks (must pass before saying "done")
- `dotnet test` passes for all test projects.
- `ng test --watch=false` passes.
- `docker compose up -d` starts all services and the health checks pass.
- Creating an application through the Angular UI shows it in the list.
- Changing status through the UI records a history entry, and an invalid transition shows an error.
- Scheduling a follow-up date publishes an event; the Reminders worker stores a reminder; the due reminder appears in the UI.
- Search by a partial company name, role, or JD text returns the right rows.

## Working rules
- Make small, reviewable changes. Explain what you changed and why in plain language.
- Never commit secrets. Connection strings come from environment variables or `appsettings.Development.json` with local-only values.
- Do not install system software or run Docker commands without asking. Show the exact command first.
- If a step cannot be completed on the user's machine, say so and stop rather than faking the result.
- Keep the code idiomatic for the latest .NET and Angular, and follow DSA-minded practice: clear invariants, small pure functions where possible, and avoid unnecessary allocations in search.
