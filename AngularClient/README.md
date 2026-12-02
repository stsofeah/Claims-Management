# Angular client

This client is served by Angular CLI at `http://localhost:4200` and calls the ASP.NET Core API at `http://localhost:5055/api`. Start the API from the repository root, then run `npm install` and `npm start` from this directory.

`src/app/core/services/claims-api.service.ts` contains all HTTP calls. The staff route is `/staff`; claimant report and tracking routes are `/claimant/report` and `/claimant/track`.
