import { Routes } from '@angular/router';
import { StaffPageComponent } from './features/staff/staff-page.component';
import { ClaimantPageComponent } from './features/claimant/claimant-page.component';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'staff' },
  { path: 'staff', component: StaffPageComponent },
  { path: 'claimant', redirectTo: 'claimant/report', pathMatch: 'full' },
  { path: 'claimant/report', component: ClaimantPageComponent, data: { mode: 'report' } },
  { path: 'claimant/track', component: ClaimantPageComponent, data: { mode: 'track' } },
  { path: '**', redirectTo: 'staff' },
];
