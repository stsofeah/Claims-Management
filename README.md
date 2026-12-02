# Claims Desk

A local full stack assessment prototype for motor and property claims workflows. This is a generic, fictional product and contains no Chubb branding or proprietary material.

## Run locally

Requires the .NET 10 SDK. From this folder:

```powershell
dotnet run --project .\ClaimsPortal\ClaimsPortal.csproj
```

Open the local URL printed by ASP.NET Core. The UI and REST API are served from the same process. On first use, sample claims are loaded in memory and written to `ClaimsPortal/data/claims.json` when the first change is made. Delete that generated file to reset the sample data.

## Implemented flows

- Staff overview with open count, estimated exposure, information follow-ups, decisions, and market exposure.
- Search and filter claims by reference, claimant, policy, status, and market.
- Assign an unassigned claim, request more information, and approve or reject with rationale.
- Claimant incident submission, reference and email based tracking, timeline, and additional information submission.
- JSON persistence for a single local instance; input validation and REST error responses.

## API

See [the API contract](docs/api.md) for routes and payloads. `GET /api/health` is a process liveness check.

## Architecture and scope

This is a single ASP.NET Core service with a static browser client. The assessment explicitly prioritizes backend quality and asks candidates to explain service and communication choices. One process keeps the prototype easy to run and gives all workflows one authoritative claim state. Synchronous HTTP is used for user initiated actions because the UI needs an immediate validation result and claim reference. JSON persistence is a deliberate no-dependency local demo choice, not a production database. See [architecture decisions](docs/decisions.md).

The brief prefers Angular. To keep the prototype runnable without installing packages or relying on a network connection, the UI is a small dependency free JavaScript client. This is the main technology tradeoff to explain or replace with Angular if time and package access allow. Kafka is not included: this one-process slice has no independent consumers or durable cross-service event requirements. A production design could publish versioned claim events through an outbox to Kafka for notifications, audit projection, and analytics.

## Deliberate limits

No authentication/authorization, file uploads, real email delivery, policy coverage rules, currency conversion, external services, or production-grade persistence are included. The officer identity is a demo value. Use fictional data only. The liability figures are user-entered estimates and are not reserves. `data/claims.json` is suitable for a local walkthrough, not concurrent multi-instance use.
