# AI-Powered Resume and Job Matcher (ASP.NET Core MVC, .NET 8)

Stack: ASP.NET Core MVC + Razor, Entity Framework Core, SQL Server, ASP.NET Core Identity, PdfPig, QuestPDF, Serilog, Swagger, xUnit.

## Run
1. Install .NET 8 SDK and SQL Server / LocalDB.
2. Edit `ResumeJobMatcher/appsettings.json` -> `ConnectionStrings:DefaultConnection` (default = LocalDB).
3. `cd ResumeJobMatcher && dotnet run`
   - On start-up the database is created (or migrated if you add migrations), roles `Admin` / `Candidate` are seeded,
     plus an admin user and two sample jobs.
4. Open https://localhost:<port>/ (the port is printed in the console) and Swagger at `/swagger`.

Default admin (change it in `Seed` section): `admin@resumematcher.local` / `Admin@12345`
Public registration always creates a **Candidate**.

### Optional: EF Core migrations instead of EnsureCreated
```
dotnet tool install --global dotnet-ef
cd ResumeJobMatcher
dotnet ef migrations add InitialCreate
dotnet ef database update
```
(The seeder automatically uses `Migrate()` once a migration exists.)

## Folder structure (ResumeJobMatcher/)
Models (entities, ViewModels, Dtos) | Views | Controllers (+ Api) | Services | Interfaces | Data | Middleware | Options

## Feature map
| Step | Where |
|---|---|
| 1 Identity, roles, forgot/reset password | `Controllers/AccountController`, `Program.cs`, `Data/DbSeeder` |
| 2 Job management | `JobsController`, `JobService` |
| 3 Resume upload + PdfPig | `ResumesController`, `ResumeService`, `PdfPigTextExtractor`, `ResumeParser` |
| 4 Matching & ranking | `IMatchingService` / `MatchingService` |
| 5 Improvement reports (AI + fallback) | `ImprovementService` (set `AI:ApiKey` to enable AI) |
| 6 Dashboards, PDF reports | `DashboardController`, `ReportsController`, `ReportService` (QuestPDF) |
| 7 REST API, Swagger, middleware, logging, tests | `Controllers/Api/*`, `Middleware/*`, Serilog in `Program.cs`, `ResumeJobMatcher.Tests` |

## Matching formula
Overall = Skills 50% + Qualifications 20% + Experience 15% + Job keywords 15%.

## Testing the API with Swagger / Postman
1. `POST /api/auth/login` body `{"email":"admin@resumematcher.local","password":"Admin@12345"}` -> copy `token`.
2. Swagger: click **Authorize**, paste the token. Postman: Authorization tab -> Bearer Token.
3. Endpoints: `GET/POST/PUT/DELETE /api/jobs`, `GET/POST/DELETE /api/resumes` (POST = form-data, key `file`),
   `POST /api/matching/jobs/{jobId}/run`, `GET /api/matching/jobs/{jobId}/ranking`, `GET /api/matching/jobs/{jobId}/best`,
   `GET /api/matching/my`, `POST /api/matching/resumes/{resumeId}/jobs/{jobId}`.
4. `POST /api/auth/register` creates a Candidate for testing role restrictions (candidate -> POST /api/jobs returns 403).

## Unit tests
`dotnet test` from the solution folder (xUnit + EF Core InMemory): matching score, resume upload/validation/access,
job CRUD, improvement fallback, Identity hashing/roles, authorization attributes, DB cascade.

## Step 9 manual verification checklist (needs SQL Server)
1. `dotnet build` and `dotnet test` - all green.
2. Run app, log in as admin -> Dashboard shows 0 resumes, 2 sample jobs.
3. Jobs: add, edit, delete a job; check rows in `JobDescriptions`.
4. Register a candidate (second browser/incognito) -> lands on the Candidate dashboard; opening `/Jobs/Create` or `/Matching` is denied.
5. Upload 2-3 text-based PDF resumes as candidate/admin; check `Resumes` table has parsed fields; a .docx or renamed .txt is rejected.
6. Admin: Matching -> pick a job -> ranking + best candidate; check `MatchResults` (re-run does not duplicate rows).
7. Candidate: Check Match, Improve Resume -> report saved in `ImprovementReports`; candidate B cannot open candidate A's report/resume URL (403).
8. Download both PDF reports; forgot password (dev reset link appears on the confirmation page).
9. Swagger flow above; trigger a 404 (`/api/jobs/9999`) and see the ProblemDetails JSON; check `logs/app-*.log`.

Scanned/image-only PDFs have no text layer and are rejected (no OCR).
