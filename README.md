# Web-Based Reporting System

A multi-tenant SaaS for designing, viewing and generating business documents such as
invoices, delivery orders and statements. Business users build templates in a
drag-and-drop designer in the browser. Other systems then turn those templates into PDFs
through a versioned REST API, without logging in and without access to the database.

Built as my Final Year Project for the **BSc (Hons) Software Engineering** at Asia Pacific
University (APU), 2026.

![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4)
![PostgreSQL 16](https://img.shields.io/badge/PostgreSQL-16-336791)
![AWS](https://img.shields.io/badge/AWS-Elastic%20Beanstalk%20%7C%20RDS%20%7C%20S3%20%7C%20CloudFront-FF9900)
![DevExpress Reporting](https://img.shields.io/badge/DevExpress-Reporting%2025.1-F78119)

---

## Why I built it

Changing a document layout usually means waiting for the IT department. In my survey of
30 respondents, **73.3% said they rely on IT to change their templates**. This system
lets non-technical staff edit templates themselves, while developers produce the same
documents from code through a simple API.

## Features

- **Company accounts**: each company registers with a *Master* account, which creates
  *sub-accounts* and controls what each one can do.
- **Template management**: drag-and-drop REPX designer, version history, and a default
  data source per template.
- **Data sources**: upload JSON sample data and bind it to templates.
- **Viewer and export**: preview any template with live data and export it to PDF.
- **REST API for other systems**: `/api/v1` endpoints for listing templates, getting a
  ready-made example request, and rendering a PDF. It is documented with Swagger, and
  there is a [step-by-step integration guide](Reporting%20System/API-INTEGRATION-GUIDE.md).
- **API key management**: create and revoke keys, each scoped to one company.
- **Render logs and activity trail**: every render and every admin action is recorded.
- **System admin area**: manage companies and users across the platform.

## Architecture

```mermaid
flowchart LR
    U[Business user<br/>browser] -->|HTTPS| CF[CloudFront<br/>TLS termination]
    X[External system] -->|"Bearer API key<br/>POST /api/v1/reports/{id}/render"| CF
    CF --> EB[Elastic Beanstalk<br/>ASP.NET Core 9 MVC<br/>DevExpress Reporting]
    EB -->|EF Core / Npgsql| RDS[(RDS PostgreSQL 16<br/>private subnet)]
    EB -->|AWS SDK| S3[(S3<br/>REPX layouts + JSON data)]
```

- **Shared-schema multi-tenancy**: every tenant-owned table carries a `CompanyId`, and
  every query is filtered by the current user's company.
- **Pluggable storage**: file storage sits behind an `IReportFileStore` interface. Moving
  from local disk to S3 only meant adding `S3ReportFileStore` and changing one line in
  `Program.cs`.
- **Configuration in the environment**: no secrets live in the repository. Production
  values come from Elastic Beanstalk environment properties.

## Security

| Area | What the system does |
|---|---|
| Tenant isolation | Requests for another company's template return **404, not 403**, so a key cannot even tell that the ID exists |
| API keys | Only a **SHA-256 hash** and a short display prefix are stored. The full key is shown once when it is created and can never be retrieved again |
| Passwords | ASP.NET Core Identity (PBKDF2 hashing) with account lockout; login errors never reveal whether an account exists |
| Rate limiting | 10 requests/min per IP on login and registration; 60 requests/min **per API key** on the API |
| Template upload | REPX files are checked before they are stored (`ReportTemplateValidator`) |
| Proxy headers | Forwarded headers are trusted only from the local proxy; HTTPS is enforced behind CloudFront |
| Audit trail | Foreign keys use `RESTRICT` / `SET NULL`, so history survives when records are deleted |

## Tech stack

- **Backend:** C#, .NET 9, ASP.NET Core MVC, ASP.NET Core Identity
- **Reporting:** DevExpress Reporting 25.1 (web designer and viewer, Skia rendering)
- **Data:** Entity Framework Core 9, Npgsql, PostgreSQL 16
- **API:** REST (`/api/v1`), Swashbuckle / Swagger UI, built-in `System.Threading.RateLimiting`
- **Cloud:** AWS Elastic Beanstalk (Amazon Linux 2023), RDS, S3, CloudFront
- **Other:** Scriban templating, Newtonsoft.Json, LibMan, BundlerMinifier

## Using the API

```http
POST /api/v1/reports/{templateId}/render
Authorization: Bearer rk_live_xxxxxxxxxxxx...
Content-Type: application/json

{
  "format": "pdf",
  "data": { "...": "your document data" }
}
```

The response is the generated PDF. If you call
`GET /api/v1/templates/{id}/render-example` first, it returns a request body already in
the right shape, so you can test before writing any integration code. Error codes, rate
limits and key management are covered in the
[API integration guide](Reporting%20System/API-INTEGRATION-GUIDE.md).

## Running it locally

### Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- PostgreSQL 16
- A **DevExpress licence** and access to the DevExpress NuGet feed. DevExpress Reporting
  is a commercial product.
- An **S3 bucket** and AWS credentials (for example, an AWS CLI profile). Templates and
  data files are always stored in S3.

### Configuration

Set these with
[user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets) or
environment variables. Never commit real values.

| Key | Purpose |
|---|---|
| `ConnectionStrings__AppDb` | PostgreSQL connection string |
| `S3__BucketName` | Bucket that stores REPX layouts and JSON data |
| `AWS__Region` | Region of the bucket, e.g. `ap-southeast-1` |
| `Admin__Email` / `Admin__Password` | The first system admin account, created when the app starts on an empty database. **Always set these.** The code has built-in fallback values for development only |

### Start the app

```bash
cd "Reporting System"
dotnet ef database update      # create the schema
dotnet run
```

Then open the URL shown in the console. Swagger is at `/swagger`.

## Deploying to AWS

1. Create an **RDS PostgreSQL 16** instance that is *not* publicly accessible, and an
   **S3 bucket**.
2. Create an **Elastic Beanstalk** environment on the *.NET 9 on Amazon Linux 2023*
   platform, with an instance profile that can read and write the bucket.
3. Add the configuration keys above as **environment properties**.
4. Publish. The `.platform/hooks/predeploy` hook installs `fontconfig`, which the
   DevExpress designer needs on Amazon Linux.
5. Put **CloudFront** in front of the environment for HTTPS.

## Project structure

```
Reporting System/
├── Controllers/          MVC controllers (templates, data sources, team, API keys, admin…)
│   └── Api/              Public REST API: ApiTemplatesController, ReportsController
├── Data/                 EF Core DbContext, entities, data seeding
├── Migrations/           EF Core migrations
├── Reporting/            DevExpress storage, report provider, render service
├── Security/             API-key authentication, template validator, rate-limit policies
├── Storage/              IReportFileStore + S3 implementation
├── Views/                Razor views
└── .platform/hooks/      Elastic Beanstalk deploy hooks
```

## Testing and process

- Run as **Scrum** over 7 sprints across 15 weeks.
- 12 functional and 5 non-functional requirements, covered by **22 use cases** with 4
  actors.
- **101 test cases** across 6 access levels, using equivalence partitioning and
  boundary-value analysis.
- **3 user-acceptance testing sessions** with target users.

## Author

**Lau Chin Ren**: [GitHub](https://github.com/LAUCHINREN)

*Academic project. DevExpress Reporting is used under its own commercial licence and is
not covered by this repository.*
