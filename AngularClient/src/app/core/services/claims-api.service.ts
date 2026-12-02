import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { Claim, ClaimFilters, CreateClaim, DashboardSummary } from '../models/claim.model';

@Injectable({ providedIn: 'root' })
export class ClaimsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = 'http://localhost:5055/api';

  dashboard(): Observable<DashboardSummary> {
    return this.http.get<DashboardSummary>(`${this.baseUrl}/dashboard`);
  }

  claims(filters: ClaimFilters = {}): Observable<Claim[]> {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(filters)) {
      if (value) params = params.set(key, value);
    }
    return this.http.get<Claim[]>(`${this.baseUrl}/claims`, { params });
  }

  claim(id: string): Observable<Claim> {
    return this.http.get<Claim>(`${this.baseUrl}/claims/${id}`);
  }

  track(reference: string, email: string): Observable<Claim> {
    const params = new HttpParams().set('reference', reference).set('email', email);
    return this.http.get<Claim>(`${this.baseUrl}/track`, { params });
  }

  submitClaim(request: CreateClaim): Observable<Claim> {
    return this.http.post<Claim>(`${this.baseUrl}/claims`, request);
  }

  assign(id: string, officer: string): Observable<Claim> {
    return this.http.post<Claim>(`${this.baseUrl}/claims/${id}/assign`, { officer });
  }

  requestInformation(id: string, message: string): Observable<Claim> {
    return this.http.post<Claim>(`${this.baseUrl}/claims/${id}/request-information`, { message });
  }

  submitInformation(id: string, message: string): Observable<Claim> {
    return this.http.post<Claim>(`${this.baseUrl}/claims/${id}/information`, { message });
  }

  decide(id: string, outcome: 'Approved' | 'Rejected', rationale: string, settlementAmount: number | null): Observable<Claim> {
    return this.http.post<Claim>(`${this.baseUrl}/claims/${id}/decision`, { outcome, rationale, settlementAmount });
  }
}
