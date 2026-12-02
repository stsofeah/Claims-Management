export type ClaimStatus = 'Submitted' | 'Under review' | 'Information required' | 'Approved' | 'Rejected';
export type IncidentType = 'Auto' | 'Property';
export type Market = 'SG' | 'MY' | 'TH' | 'HK' | 'AU' | 'TW';

export interface ClaimEvent {
  title: string;
  detail: string;
  at: string;
}

export interface Claim {
  id: string;
  reference: string;
  claimantName: string;
  email: string;
  market: Market;
  policyNumber: string;
  incidentType: IncidentType;
  incidentDate: string;
  description: string;
  estimatedLoss: number;
  settlementAmount: number | null;
  status: ClaimStatus;
  assignedTo: string | null;
  informationRequest: string | null;
  decisionRationale: string | null;
  createdAt: string;
  updatedAt: string;
  timeline: ClaimEvent[];
}

export interface CreateClaim {
  claimantName: string;
  email: string;
  market: Market;
  policyNumber: string;
  incidentType: IncidentType;
  incidentDate: string;
  description: string;
  estimatedLoss: number;
}

export interface DashboardSummary {
  total: number;
  open: number;
  awaitingInformation: number;
  unassigned: number;
  estimatedExposure: number;
  approvedThisMonth: number;
  byStatus: { status: ClaimStatus; count: number }[];
  byMarket: { market: Market; count: number; exposure: number }[];
  byOfficer: OfficerMetrics[];
}

export interface OfficerMetrics {
  officer: string;
  openAssigned: number;
  approved: number;
  rejected: number;
}

export interface ClaimFilters {
  status?: string;
  market?: string;
  search?: string;
}
