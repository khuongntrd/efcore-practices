# EF Core Practices — 50 labs, beginner → advanced

A starter repository for learning **Entity Framework Core 10** with **ASP.NET Core 10** and console apps.
Fork it, build it, and work through the 50 practices.

> 📘 **The practice guide** (9 from-scratch labs + 50 practices, with steps, exercises and self-checks):
> open [`docs/index.html`](docs/index.html) in a browser.

## Learning path

1. **Start from zero (S1–S9)**: do NOT open `src/` yet. In `playground/` you create a solution, projects,
   packages, a DbContext, migrations, a web app and Identity yourself, using only the `dotnet` and `dotnet ef` CLIs.
2. **Practices 01–50**: then explore the starter code in `src/`, run the reference labs and do the exercises.

## Quick start (starter code, after S1–S9)

```bash
git clone https://github.com/<you>/efcore-practices.git && cd efcore-practices   # your fork of khuongntrd/efcore-practices
dotnet tool restore            # installs dotnet-ef 10 locally (dotnet-tools.json)
dotnet build
dotnet test

dotnet run --project src/EfPractices.ConsoleLab          # list console labs
dotnet run --project src/EfPractices.ConsoleLab -- 9     # run practice 09
dotnet run --project src/EfPractices.DbFirst             # database-first demo (26–29)
dotnet run --project src/EfPractices.Web                 # UI + Identity + API (41–50)
```

Requirements: .NET SDK 10.0.100 or newer 10.0.x (see `global.json`). Check with `dotnet --list-sdks`; install from https://dotnet.microsoft.com/download/dotnet/10.0 (or `winget install Microsoft.DotNet.SDK.10` / `sudo apt-get install -y dotnet-sdk-10.0`). Lab S1 in the guide walks through it. No database server is needed: everything uses **SQLite**.
SQL Server is optional (`docker compose up -d sqlserver`, practice 24).

Web app demo admin (Development only): `admin@demo.local` / `Pass@word1`.

## Repository layout

| Path | What | Practices |
|---|---|---|
| `src/EfPractices.Domain` | Entities (bookstore model), no EF dependency | all |
| `src/EfPractices.Data` | `AppDbContext`, Fluent configurations, conventions, converters, interceptors, seeding | 06–15, 20, 34, 39–40 |
| `src/EfPractices.Migrations.Sqlite` | **Migrations assembly** for SQLite + design-time factory | 16–23 |
| `src/EfPractices.Migrations.SqlServer` | Same model, SQL Server migrations | 24 |
| `src/EfPractices.ConsoleLab` | One runnable lab per practice (`dotnet run -- <n>`) | 02–40 |
| `src/EfPractices.DbFirst` + `db/legacy-shop.sql` | Scaffolded (database-first) context | 26–29 |
| `src/EfPractices.Web` | Razor Pages UI, minimal API, Identity, JWT, Data Protection | 41–50 |
| `tests/EfPractices.Tests` | SQLite in-memory + `WebApplicationFactory` tests | 44 |
| `playground/` | Your from-scratch projects (isolated from the repo build settings) | S1–S9 |

## `dotnet ef` cheat sheet (raw CLI)

Options you will type all the time: `--project`/`-p` (where migrations live), `--startup-project`/`-s`
(the project the tool builds and runs; needs `Microsoft.EntityFrameworkCore.Design`), `--context`/`-c`, `--output-dir`/`-o`.

```bash
# AppDbContext: migrations assembly is also the startup project (it has a design-time factory)
dotnet ef migrations add AddPublisher      -p src/EfPractices.Migrations.Sqlite -o Migrations
dotnet ef migrations list                 -p src/EfPractices.Migrations.Sqlite
dotnet ef migrations remove               -p src/EfPractices.Migrations.Sqlite
dotnet ef database update                 -p src/EfPractices.Migrations.Sqlite
dotnet ef database update InitialCreate   -p src/EfPractices.Migrations.Sqlite   # roll back to a migration
dotnet ef database update 0               -p src/EfPractices.Migrations.Sqlite   # undo everything
dotnet ef migrations script               -p src/EfPractices.Migrations.Sqlite -o migrations.sql
dotnet ef migrations bundle               -p src/EfPractices.Migrations.Sqlite --force
dotnet ef migrations has-pending-model-changes -p src/EfPractices.Migrations.Sqlite
dotnet ef database drop                   -p src/EfPractices.Migrations.Sqlite --force

# Same context, web app as startup project
dotnet ef migrations list -p src/EfPractices.Migrations.Sqlite -s src/EfPractices.Web -c AppDbContext

# AuthDbContext (Identity): migrations live inside the web project
dotnet ef migrations add AddUserAvatar -p src/EfPractices.Web -c AuthDbContext -o Data/AuthMigrations
dotnet ef database update              -p src/EfPractices.Web -c AuthDbContext
```

## How to learn with this repo

1. Fork, then create a branch per module: `git switch -c module-00-from-zero`.
2. For each practice: read it in the guide → run the reference lab → do the exercise → answer the self-check.
3. Commit your exercise work; CI (`.github/workflows/ci.yml`) builds, tests and checks for forgotten migrations.
