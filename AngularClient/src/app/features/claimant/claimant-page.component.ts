import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { Claim, CreateClaim } from '../../core/models/claim.model';
import { ClaimsApiService } from '../../core/services/claims-api.service';

@Component({
  selector: 'app-claimant-page',
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './claimant-page.component.html',
  styleUrl: './claimant-page.component.css',
})
export class ClaimantPageComponent {
  private readonly fb = inject(FormBuilder);
  private readonly api = inject(ClaimsApiService);
  private readonly route = inject(ActivatedRoute);
  readonly today = new Date().toISOString().slice(0, 10);
  mode: 'report' | 'track' = this.route.snapshot.data['mode'] ?? 'report';
  busy = false;
  error = '';
  notice = '';
  tracked: Claim | null = null;

  readonly reportForm = this.fb.nonNullable.group({
    claimantName: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    market: ['', Validators.required],
    policyNumber: ['', Validators.required],
    incidentType: ['', Validators.required],
    incidentDate: ['', Validators.required],
    estimatedLoss: [0, [Validators.required, Validators.min(0)]],
    description: ['', Validators.required],
  });

  readonly trackForm = this.fb.nonNullable.group({
    reference: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
  });

  readonly informationForm = this.fb.nonNullable.group({
    message: ['', Validators.required],
  });

  setMode(mode: 'report' | 'track'): void {
    this.mode = mode;
    this.error = '';
    this.notice = '';
  }

  submitClaim(): void {
    this.error = '';
    this.notice = '';
    if (this.reportForm.invalid) { this.reportForm.markAllAsTouched(); return; }
    const value = this.reportForm.getRawValue();
    const request: CreateClaim = {
      ...value,
      market: value.market as CreateClaim['market'],
      incidentType: value.incidentType as CreateClaim['incidentType'],
      estimatedLoss: Number(value.estimatedLoss),
    };
    this.busy = true;
    this.api.submitClaim(request).subscribe({
      next: claim => {
        this.reportForm.reset({ claimantName: '', email: '', market: '', policyNumber: '', incidentType: '', incidentDate: '', estimatedLoss: 0, description: '' });
        this.trackForm.setValue({ reference: claim.reference, email: claim.email });
        this.tracked = claim;
        this.notice = `Claim submitted. Save this reference: ${claim.reference}`;
        this.mode = 'track';
        this.busy = false;
      },
      error: error => { this.error = this.errorMessage(error); this.busy = false; },
    });
  }

  findClaim(): void {
    this.error = '';
    this.notice = '';
    this.tracked = null;
    if (this.trackForm.invalid) { this.trackForm.markAllAsTouched(); return; }
    const { reference, email } = this.trackForm.getRawValue();
    this.busy = true;
    this.api.track(reference, email).subscribe({
      next: claim => { this.tracked = claim; this.busy = false; },
      error: error => { this.error = this.errorMessage(error); this.busy = false; },
    });
  }

  submitInformation(): void {
    if (!this.tracked) return;
    this.error = '';
    if (this.informationForm.invalid) { this.informationForm.markAllAsTouched(); return; }
    this.busy = true;
    this.api.submitInformation(this.tracked.id, this.informationForm.getRawValue().message).subscribe({
      next: claim => { this.tracked = claim; this.informationForm.reset({ message: '' }); this.notice = 'Your information has been sent to the claims team.'; this.busy = false; },
      error: error => { this.error = this.errorMessage(error); this.busy = false; },
    });
  }

  statusClass(status: Claim['status']): string { return `status-${status.toLowerCase().replaceAll(' ', '-')}`; }

  private errorMessage(error: HttpErrorResponse): string {
    const body = error.error;
    if (typeof body?.error === 'string') return body.error;
    if (body?.errors) return Object.values(body.errors as Record<string, string[]>).flat().join(' ');
    return body?.title || 'The request could not be completed. Check that the .NET API is running.';
  }
}
