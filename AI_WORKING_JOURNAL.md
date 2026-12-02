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
