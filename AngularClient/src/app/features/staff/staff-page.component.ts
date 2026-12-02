import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { Claim, ClaimStatus, DashboardSummary } from '../../core/models/claim.model';
import { ClaimsApiService } from '../../core/services/claims-api.service';

@Component({
  selector: 'app-staff-page',
  imports: [CommonModule, FormsModule],
  templateUrl: './staff-page.component.html',
  styleUrl: './staff-page.component.css',
})
export class StaffPageComponent implements OnInit {
  private readonly api = inject(ClaimsApiService);
  dashboard: DashboardSummary | null = null;
  claims: Claim[] = [];
  selected: Claim | null = null;
  search = '';
  statusFilter = '';
  marketFilter = '';
  loading = true;
  busy = false;
  error = '';
  notice = '';

  ngOnInit(): void { this.refresh(); }

  get filteredClaims(): Claim[] {
    const query = this.search.trim().toLowerCase();
    return this.claims.filter(c =>
      (!query || `${c.reference} ${c.claimantName} ${c.policyNumber}`.toLowerCase().includes(query)) &&
      (!this.statusFilter || c.status === this.statusFilter) &&
      (!this.marketFilter || c.market === this.marketFilter));
  }

  refresh(): void {
    this.loading = true;
    this.error = '';
    forkJoin({ dashboard: this.api.dashboard(), claims: this.api.claims() }).subscribe({
      next: result => {
        this.dashboard = result.dashboard;
        this.claims = result.claims;
        if (this.selected) this.selected = this.claims.find(c => c.id === this.selected?.id) ?? null;
        this.loading = false;
      },
      error: error => { this.error = this.errorMessage(error); this.loading = false; },
    });
  }

  select(claim: Claim): void {
    this.error = '';
    this.api.claim(claim.id).subscribe({
      next: detail => this.selected = detail,
      error: error => this.error = this.errorMessage(error),
    });
  }

  assignToMe(): void {
    if (!this.selected) return;
    this.runAction(this.api.assign(this.selected.id, 'Alex Rahman'), 'Claim assigned to Alex Rahman.');
  }

  requestInformation(): void {
    if (!this.selected) return;
    const message = window.prompt('What information should the claimant provide?');
    if (!message?.trim()) return;
    this.runAction(this.api.requestInformation(this.selected.id, message.trim()), 'Information request sent.');
  }

  decide(outcome: 'Approved' | 'Rejected'): void {
    if (!this.selected) return;
    const rationale = window.prompt(`Reason for ${outcome.toLowerCase()}:`);
    if (!rationale?.trim()) return;
    let amount: number | null = null;
    if (outcome === 'Approved') {
      const value = window.prompt('Settlement amount (USD):', String(this.selected.estimatedLoss));
      if (value === null || value.trim() === '' || !Number.isFinite(Number(value)) || Number(value) < 0) {
        this.error = 'Enter a valid non-negative settlement amount.';
        return;
      }
      amount = Number(value);
    }
    this.runAction(this.api.decide(this.selected.id, outcome, rationale.trim(), amount), `Claim ${outcome.toLowerCase()}.`);
  }

  private runAction(request: ReturnType<ClaimsApiService['assign']>, message: string): void {
    this.busy = true;
    this.error = '';
    this.notice = '';
    request.subscribe({
      next: claim => {
        this.selected = claim;
        this.busy = false;
        this.notice = message;
        this.refresh();
      },
      error: error => { this.error = this.errorMessage(error); this.busy = false; },
    });
  }

  statusClass(status: ClaimStatus): string { return `status-${status.toLowerCase().replaceAll(' ', '-')}`; }

  private errorMessage(error: any): string {
    const body = error?.error;
    if (typeof body?.error === 'string') return body.error;
    if (body?.errors) return Object.values(body.errors as Record<string, string[]>).flat().join(' ');
    return body?.title || error?.message || 'The request could not be completed.';
  }
}
