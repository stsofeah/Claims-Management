# Claims Desk

A local full stack assessment prototype for motor and property claims workflows. The product and sample data are fictional; no Chubb branding or proprietary material is included.

## Run locally

Requirements: .NET 10 SDK, Node.js 26, and npm. Start the backend and Angular development server in separate terminals from this folder.

**Terminal 1 — REST API and preserved vanilla JavaScript app:**

```powershell
dotnet run --project .\ClaimsPortal\ClaimsPortal.csproj
```

The API listens at `http://localhost:5055`. The existing vanilla app remains available at that address.

**Terminal 2 — Angular app:**

```powershell
cd .\AngularClient
npm install
npm start
```

Open `http://localhost:4200`. The Angular client calls the API at `http://localhost:5055/api` using `HttpClient`. ASP.NET Core permits that origin only in the Development environment. The frontend and API use different local origins, so start both processes.

To produce a production Angular bundle without replacing the preserved vanilla app:

```powershell
cd .\AngularClient
npm run build
```

The bundle is written to `AngularClient/dist/claims-client`; the .NET `wwwroot` directory is not a build target.

The local JSON store is created at `ClaimsPortal/data/claims.json` after the first write. Remove it to reset the sample claims. Use fictional data only.

## Angular features

- Staff route: dashboard metrics, claim queue search and filters, detail timeline, assignment, information requests, and approve/reject decisions.
- Claimant routes: incident reporting, reference-and-email tracking, claim status and timeline, and additional information submission.
- `ClaimsApiService` is the single Angular HTTP boundary. API request/response shapes are typed in `src/app/core/models`.

## API and architecture

The REST endpoints and payloads are documented in [the API contract](docs/api.md). Architecture and communication choices are in [the decision notes](docs/decisions.md). Kafka is deliberately not included: the current app has one service and no independent asynchronous consumers. Candidate events and a transactional outbox are described as future work.

## Scope limits

No authentication/authorization, file uploads, email delivery, policy coverage rules, currency conversion, Kafka, or production database are included. The officer identity is a demo value. Exposure is an indicative sum of estimated loss, not a reserve. The JSON file store is for one local instance and does not provide multi-instance concurrency control.
