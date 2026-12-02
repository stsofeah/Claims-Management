# AI working journal

Running log for the assessment. Entries distinguish the candidate's request from requirements quoted in the supplied assessment brief. Review every generated change and update this journal with your own acceptance, challenge, and override before submission; the current implementation is AI generated and has not yet been reviewed by the candidate.

## 2026-12-02 — Initial implementation

- **Candidate request:** “help me to finish this assessment, help me from backend, frontend and also api”.
- **Assessment instructions treated as task context:** build a locally runnable claims platform; prioritize backend; include claimant and staff journeys; document AI use; do not use Chubb branding/material; Angular is preferred; Kafka is a design option.
- **AI action:** inspected the project and assessment, then created a single ASP.NET Core service, REST API, static browser client, API contract, architecture notes, and this journal.
- **Accepted implementation choices (AI-selected; candidate review pending):** one service; same-origin REST; local JSON storage; fake sample claims; staff overview/queue and claimant report/track/update; no Kafka in the local prototype.
- **Reasoning:** the assessment prioritizes the backend and a locally runnable slice; one service gives a clear source of truth and avoids extra infrastructure in a short assessment.
- **Challenge/override:** none supplied yet. No candidate decision should be inferred from this entry.
- **Known gap:** the brief prefers Angular, while the generated UI uses dependency free JavaScript so the project can start without package installation. The candidate should decide whether to retain this tradeoff or convert the client to Angular.

## 2026-12-02 — Enforce claim lifecycle transitions

- **Candidate direction:** requested that approved/rejected claims be terminal, assignment must not reopen them, information requests and decisions must require valid workflow statuses, and invalid transitions return clear errors.
- **AI action:** made claim status validation and mutation atomic under the store lock; limited assignment to active statuses; preserved `Information required` during assignment; limited information requests and decisions to `Under review`; returned assigned claims to review after claimant follow-up; documented the transition rules in the API contract.
- **Reasoning:** keeping the check and update in one locked operation prevents concurrent requests from bypassing transition validation. The `409 Conflict` response identifies the status rule that blocked the request.
- **Verification:** the normal build output was locked by a running ClaimsPortal process; a build to a separate output directory succeeded with zero warnings and errors. No application tests were added or run at that stage.
- **Candidate review:** the candidate explicitly requested this fix; implementation review remains the candidate's responsibility.

## Candidate review log

Add entries here as you inspect and change the work:

```text
Date — What the AI proposed — Accepted / challenged / overridden — Why — Follow-up
```

## 2026-12-02 — Approved Angular migration

- **Candidate direction:** approved the side-by-side Angular migration plan, requested claimant and staff views, Angular `HttpClient`, end-to-end claim flows, restricted development CORS, refreshed documentation, no Kafka, preservation of the existing application, and no unapproved commits or pushes.
- **AI action:** added Angular 22.3.0 client files under `AngularClient/`; kept the existing vanilla app in `ClaimsPortal/wwwroot/`; added typed API models and `ClaimsApiService`; wired staff dashboard/queue/actions and claimant report/track/information forms; added development-only CORS for `http://localhost:4200`; updated README, API/architecture notes, and this journal.
- **Accepted decisions (candidate-approved plan):** both clients remain available; Angular runs separately on port 4200 and calls the existing API on port 5055; REST stays synchronous for the current operations; Kafka is not introduced.
- **Challenge/override:** the candidate's request for Angular superseded the initial AI-selected vanilla JavaScript frontend. The candidate approved a side-by-side Angular client, preserving the existing UI rather than replacing it.
- **Reasoning:** the separate client protects the existing working implementation and avoids coupling API contracts to the frontend migration. The current one-service JSON backend has no reliable event outbox or separate consumers, so a Kafka broker would not add a complete reliable flow in this assessment window.
- **Dependencies:** Angular framework, CLI, TypeScript, and RxJS only; the unused scaffolded Prettier dependency was removed. No Kafka client, component library, or state-management package was added.
- **Candidate review:** the migration plan was approved; review of the generated implementation and the AI-authored journal entry remains pending.

## 2026-12-02 — Add assigned-officer dashboard metrics

- **Candidate direction:** requested dynamic claims-assigned and approved/rejected counts per officer, preserving the existing dashboard design and avoiding invented or merged identities.
- **AI action:** extended `GET /api/dashboard` with counts grouped by the exact `AssignedTo` value; added a typed Angular response model and an “Outcomes by Assigned Officer” dashboard table; documented the calculation and attribution limits.
- **Reasoning:** open non-terminal claims represent current assigned workload. Approved and rejected counts summarize all claim records currently attributed to each assigned officer. The model does not record the decision maker, so the UI explicitly describes assigned-officer outcomes and does not claim decision ownership.
- **Scope:** no new endpoint, dependency, identity mapping, or data migration was added. Unassigned claims remain in the existing top-level unassigned metric.
- **Verification:** `npm.cmd run build` succeeded. `dotnet build ClaimsPortal\ClaimsPortal.csproj -p:UseAppHost=false -p:OutputPath=bin\dashboard-metrics-check\` succeeded with zero warnings and errors. Isolated API smoke checks used fictional records and passed submission validation, submission, reference/email tracking, assignment, information request/response, approval, rejection, invalid-status decisions/requests, terminal-state guards, and a comparison of dashboard metrics against an independent grouping of `/api/claims`. The isolated backend was restarted; the created approved and rejected claims remained in its local JSON store. Browser interaction with the Angular UI remains for the candidate to verify.
- **Limitations:** the dashboard attributes outcomes to the currently assigned officer because the claim record does not preserve a decision actor. API smoke checks do not replace a candidate's visual/usability review. No Kafka, authentication, notifications, or production deployment was added, consistent with the approved scope.
