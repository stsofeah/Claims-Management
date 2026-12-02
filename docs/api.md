# REST API contract

Routes are served by the ASP.NET Core API at `http://localhost:5055/api` for local development. The Angular development UI at `http://localhost:4200` calls this API through Angular `HttpClient`; ASP.NET Core enables restricted Development-only CORS for that exact origin. The preserved vanilla UI remains same-origin under `wwwroot`. JSON uses camelCase. Dates are ISO 8601 (`YYYY-MM-DD`); timestamps are UTC ISO 8601. Validation failures return `400`; missing claims return `404`; invalid lifecycle transitions return `409`.

## Routes

| Method | Path | Purpose |
|---|---|---|
| GET | `/api/health` | Liveness |
| GET | `/api/dashboard` | Operational counts, active estimated exposure by market, and workload/outcomes grouped by assigned officer |
| GET | `/api/claims?status=&market=&search=` | List/filter claims |
| GET | `/api/claims/{id}` | Claim detail and timeline |
| GET | `/api/track?reference=&email=` | Claimant detail lookup requiring both reference and email |
| POST | `/api/claims` | Submit a claim |
| POST | `/api/claims/{id}/assign` | Assign an officer |
| POST | `/api/claims/{id}/request-information` | Ask claimant for additional details |
| POST | `/api/claims/{id}/information` | Submit claimant follow-up |
| POST | `/api/claims/{id}/decision` | Approve or reject a claim |

## Example payloads

`POST /api/claims`

```json
{
  "claimantName": "Jamie Tan",
  "email": "jamie@example.test",
  "market": "SG",
  "policyNumber": "POL-482910",
  "incidentType": "Auto",
  "incidentDate": "2026-11-30",
  "description": "Rear-end collision at a junction.",
  "estimatedLoss": 4200
}
```

`POST /api/claims/{id}/assign`

```json
{ "officer": "Alex Rahman" }
```

`POST /api/claims/{id}/request-information` and `/information`

```json
{ "message": "Please attach the repair estimate." }
```

`POST /api/claims/{id}/decision`

```json
{ "outcome": "Approved", "settlementAmount": 3900, "rationale": "Assessment supports repair costs." }
```

For rejection, set `outcome` to `Rejected` and `settlementAmount` to `null`; a rationale is required.

## Claim transition rules

- `Approved` and `Rejected` are terminal. Assignment, information requests, and decisions cannot change a closed claim; invalid transitions return `409 Conflict` with an `error` message.
- Assignment is allowed for `Submitted`, `Under review`, and `Information required` claims. It moves `Submitted` to `Under review` and preserves the other two statuses.
- Information can be requested only while a claim is `Under review`; it moves the claim to `Information required`.
- A claimant can submit additional information only while the claim is `Information required`. The claim returns to `Under review` if assigned, otherwise to `Submitted`.
- Approval or rejection is allowed only while a claim is `Under review`.

`GET /api/dashboard` includes `byOfficer`, calculated from the current claim records. Each row contains `officer`, `openAssigned`, `approved`, and `rejected`. `openAssigned` counts non-terminal claims; `approved` and `rejected` count all claims with those outcomes. Claims without an assigned officer are omitted from this breakdown and remain represented by the top-level `unassigned` count. Names are grouped exactly as stored; outcome counts reflect the claim's current assigned officer, not necessarily the person who made the decision.
