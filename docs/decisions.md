# Architecture decisions

## One service first

Claim submission, review, follow-up, and decisions share a small domain model and lifecycle. A single ASP.NET Core service avoids premature service boundaries and keeps changes to claim state atomic for this scope. If the organization grows, notification delivery and reporting projections are natural independent consumers.

## HTTP for commands and queries

The browser needs immediate field validation, a claim reference, and the result of staff actions. These operations use REST over HTTP. The frontend contract is documented in `docs/api.md` and the server is the source of truth for validation and status updates.

## Why no Kafka in the prototype

There is no independent service to consume events yet. Introducing Kafka would add local infrastructure and operational failure modes without improving this walkthrough. In a production multi-service deployment, state-changing transactions could write an outbox record; a publisher would deliver versioned events such as `ClaimSubmitted`, `InformationRequested`, and `ClaimDecided` to Kafka. Notifications, audit history, and analytics can then consume asynchronously. The outbox avoids committing claim state while losing its event.

## Storage and exposure

The prototype uses a local JSON file to avoid package setup and database services. A database with transactions, migrations, indexes, and concurrency control is required before multiple users or instances. Exposure is the sum of estimated loss for non-terminal claims and is explicitly indicative; market currencies are not converted, so the prototype does not claim a consolidated financial exposure in production terms.

## Frontend

One browser app presents an operational staff view and claimant flows. The requested Angular preference was weighed against the assessment's local run requirement and the environment's lack of cached Angular packages. The implemented dependency free client is an expedient prototype, not a claim that Angular is unsuitable. The API boundary supports replacing it with Angular without moving domain rules into the browser.
