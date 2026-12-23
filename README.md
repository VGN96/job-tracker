# Job Tracker

A personal web app for tracking every job application: company, role, job description,
what you submitted, experience, salary, status history, and follow-up dates.
Search finds an application by any fragment of company, role, or job description text,
so you can find a company weeks later even if you have forgotten its name.

## Features

- Add, edit, and delete applications
- Free-text experience and salary fields, such as `3-5 years` or `₹15-18 LPA`
- Status pipeline: Applied → Viewed → Screening → Interview → Offer / Rejected / Ghosted / Withdrawn
- Status history timeline
- Follow-up dates, which publish a `FollowUpScheduled` event to RabbitMQ
- Search across company, role, and job description, with a status filter
- Long job descriptions collapse, with "Show more" to expand

## Tech stack

- **Backend:** ASP.NET Core (.NET 8), Entity Framework Core, SQL Server, RabbitMQ
- **Frontend:** Angular 21 (standalone components and signals), TypeScript, SCSS
- **Architecture:** Clean Architecture with Domain, Application, Infrastructure, and Api projects

## Project structure

```
job-tracker/
├── src/
│   ├── JobTracker.Domain/          Entities and status rules (no dependencies)
│   ├── JobTracker.Application/     Use cases, DTOs, search rules, ports
│   ├── JobTracker.Infrastructure/  EF Core, SQL repository, RabbitMQ publisher
│   └── JobTracker.Api/             ASP.NET Core API
├── checks/DomainChecks/            Behaviour checks for the domain and application rules
├── web/                            Angular app
├── start.sh                        Starts everything in the right order
└── JobTracker.sln
```

## Prerequisites (macOS)

- .NET 8 SDK
- Node.js 22 LTS. Angular does not yet support Node 25.
- Colima and the Docker CLI: `brew install colima docker`
- Angular CLI: `npm install -g @angular/cli`
- EF Core tools: `dotnet tool install --global dotnet-ef --version "8.*"`

## Setup

1. **Create a `.env` file** in the project root:

   ```
   SA_PASSWORD='your-strong-password'
   ```

   SQL Server requires at least 8 characters, with upper and lower case letters, a number,
   and a symbol. `.env` is git-ignored and must never be committed.

2. **Install the web dependencies:**

   ```bash
   cd web && npm install && cd ..
   ```

3. **Start everything:**

   ```bash
   ./start.sh
   ```

   This starts Colima, SQL Server, RabbitMQ, the API, and the web app. The API runs at
   http://localhost:5080, and the web app at http://localhost:4200. RabbitMQ's management
   page is at http://localhost:15672 (login `guest` / `guest`).

The API creates its database and tables automatically on first start.

## API

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/applications?search=&status=` | List applications, with optional search and status filter |
| POST | `/api/applications` | Create an application |
| GET | `/api/applications/{id}` | Get one application |
| PUT | `/api/applications/{id}` | Edit an application's details |
| PUT | `/api/applications/{id}/status` | Change status, for example `{ "status": 1 }` |
| PUT | `/api/applications/{id}/follow-up` | Set a follow-up date, for example `{ "followUpOn": "2026-12-30" }` |
| DELETE | `/api/applications/{id}` | Delete an application and its history |

Status values: `0` Applied, `1` Viewed, `2` Screening, `3` Interview, `4` Offer,
`5` Rejected, `6` Ghosted, `7` Withdrawn.

## Business rules

- Status moves forward only. Offer, Rejected, and Withdrawn are final.
- A follow-up date cannot be earlier than the applied date.
- Company, role, and applied date are required.
- Short text fields accept up to 200 characters. Job description and answers accept up to 20,000.

## Troubleshooting

- **"Could not reach the API"**: the API isn't running. Check `api.log` in the project root.
- **SQL Server exits on Apple Silicon**: the standard SQL Server image doesn't run under
  emulation on M1 Macs. This project uses `azure-sql-edge`, which Microsoft has deprecated.
  It is suitable for local development only.
- **Ports already in use**: `start.sh` frees ports 4200 and 5080 before starting.

## Roadmap

- [ ] Reminders worker that consumes `FollowUpScheduled` and shows due reminders in the app
- [ ] Move from `azure-sql-edge` to a supported SQL Server option
- [ ] Deploy to Azure (App Service and Azure SQL)
