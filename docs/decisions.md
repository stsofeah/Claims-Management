# Architecture decisions

## Backend and API

One ASP.NET Core service owns claim state and exposes REST endpoints for synchronous user actions. Claim submission returns a reference immediately, tracking performs a request/response lookup, and staff actions return the validated result. The API routes and payloads remain stable; see `docs/api.md`.

## Angular and preserved client

The preferred Angular stack is now implemented in `AngularClient/`. One Angular application provides separate staff and claimant routes. Angular components own the views, `ClaimsApiService` uses `HttpClient`, and typed interfaces describe the existing REST payloads. The prior vanilla implementation remains intact in `ClaimsPortal/wwwroot/` as a fallback and continues to be served by .NET. The Angular development server runs separately on port 4200.

ASP.NET Core enables a development-only CORS policy for the exact origin `http://localhost:4200`; it permits the methods and headers required by the REST API. Production does not enable this development policy.

## Why no Kafka in this assessment slice

HTTP remains appropriate for operations where the user needs an immediate result: submitting a claim, tracking it, assigning an officer, requesting information, and recording a decision. Kafka is intentionally not installed or configured. This prototype has one service, JSON persistence, and no separate consumers; adding a broker now would add setup and delivery failure modes without completing a meaningful event-driven workflow inside the assessment timebox.

If the system grows into independently deployed consumers, useful events include:

- `ClaimSubmitted` — send acknowledgement and create an audit/read-model entry.
- `ClaimAssigned` — notify the officer and update workload projections.
- `InformationRequested` and `ClaimInformationReceived` — notify the claimant and resume review projections.
- `ClaimDecisionMade` — notify the claimant and update finance/reporting projections.

Those events should be published after durable state changes, ideally through a transactional outbox, with stable IDs, schema/versioning, idempotent consumers, and retry/dead-letter handling. The current JSON store cannot provide a reliable database-backed outbox, so claiming reliable Kafka delivery here would be misleading.

## Persistence and exposure

The local JSON store avoids a database service for this short assessment. A production version needs a transactional database, migrations, indexes, and concurrency controls. Estimated loss is currently treated as USD by the UI, with no market currency field or conversion; exposure is an indicative prototype total, not financial reserves.

## Authentication and scope

Authentication, authorization, real officer identity, email delivery, file uploads, and policy coverage rules remain out of scope for the local demonstration. The claimant and staff routes are separate views, not security boundaries; the API currently has no identity enforcement. Do not expose this prototype publicly or use real personal data.
