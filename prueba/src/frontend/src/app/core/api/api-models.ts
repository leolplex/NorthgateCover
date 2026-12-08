// Types for the frontend-backend contract: especificacion/001-quote/contracts/openapi.yaml and
// especificacion/003-issue-policy/contracts/openapi.yaml, with 008's review of quotes.

export type BusinessTypeCode = 'OFFICE' | 'RETAIL_SHOP' | 'RESTAURANT' | 'WORKSHOP';

/** ISO yyyy-MM-dd business date in the insurer's business time zone. */
export type BusinessDate = string;

export interface BusinessTypeOption {
  code: BusinessTypeCode;
  name: string;
  ratePerThousand: number;
}

/** The rating rules' parameters, for each breakdown line's working (FR-002). */
export interface RatingParameters {
  largeValueThreshold: number;
  largeValueLoadingPercent: number;
  minimumPremium: number;
}

export interface QuoteOptions {
  today: BusinessDate;
  startDateMin: BusinessDate;
  startDateMax: BusinessDate;
  insuredValueMin: number;
  insuredValueMax: number;
  businessNameMaxLength: number;
  businessTypes: BusinessTypeOption[];
  rating: RatingParameters;
  /** Quotes at or above this insured value need review before issue (008:FR-002). */
  reviewThreshold: number;
}

export interface CreateQuoteRequest {
  businessName: string | null;
  businessType: string | null;
  insuredValue: number | null;
  startDate: BusinessDate | null;
}

export interface PremiumBreakdown {
  basePremium: number;
  largeValueLoading: number;
  minimumAdjustment: number;
  annualPremium: number;
}

export interface Quote {
  reference: string;
  businessName: string;
  businessType: BusinessTypeCode;
  insuredValue: number;
  startDate: BusinessDate;
  termEndDate: BusinessDate;
  breakdown: PremiumBreakdown;
  createdOn: BusinessDate;
  validUntil: BusinessDate;
  review: QuoteReview;
}

/** Whether a quote needs review and why, and once reviewed who decided what (008). */
export interface QuoteReview {
  needed: boolean;
  /** The threshold when the quote was created, if it needed review. */
  threshold: number | null;
  decision: 'APPROVED' | 'DECLINED' | null;
  reviewerName: string | null;
  reviewedOn: BusinessDate | null;
  reason: string | null;
}

/** The body of POST /api/quotes/{reference}/review (008). */
export interface ReviewQuoteRequest {
  decision: 'APPROVE' | 'DECLINE';
  reviewerName: string | null;
  reason: string | null;
}

/** Limits the issue form needs (003 PolicyOptions). */
export interface PolicyOptions {
  agentNameMaxLength: number;
}

/** The body of POST /api/policies/{policyNumber}/cancellation (005). */
export interface CancelPolicyRequest {
  effectiveDate: string | null;
  agentName: string | null;
  /** Why the policy is cancelled, 1–500 characters (009:FR-002). */
  reason: string | null;
}

/** The body of POST /api/policies/{policyNumber}/endorsements (004). */
export interface EndorsePolicyRequest {
  insuredValue: number | null;
  effectiveDate: string | null;
  agentName: string | null;
}

export interface IssuePolicyRequest {
  quoteReference: string | null;
  agentName: string | null;
}

/** R04 adds CANCELLED, R06 EXPIRED. */
export type PolicyStatus = 'ACTIVE' | 'CANCELLED' | 'EXPIRED';

export type PremiumMovementType = 'ISSUE' | 'ENDORSEMENT' | 'CANCELLATION';

export interface PolicyVersion {
  number: number;
  effectiveDate: BusinessDate;
  insuredValue: number;
  breakdown: PremiumBreakdown;
}

export interface PremiumMovement {
  type: PremiumMovementType;
  effectiveDate: BusinessDate;
  amount: number;
  recordedBy: string;
  /** Instant the movement was recorded, UTC (ISO 8601). */
  recordedAt: string;
  /** Business date of recordedAt (Europe/Madrid), from the server (009:FR-004). */
  recordedOn: BusinessDate;
  reason: string;
}

export interface Policy {
  policyNumber: string;
  quoteReference: string;
  businessName: string;
  businessType: BusinessTypeCode;
  insuredValue: number;
  startDate: BusinessDate;
  termEndDate: BusinessDate;
  status: PolicyStatus;
  premiumInForce: number;
  issuedOn: BusinessDate;
  versions: PolicyVersion[];
  movements: PremiumMovement[];
}

/** ISSUED when a policy exists, else EXPIRED after the validity date, else VALID (003 FR-015). */
/** One policy in a search page (007). */
export interface PolicySummary {
  policyNumber: string;
  businessName: string;
  status: PolicyStatus;
  startDate: BusinessDate;
  termEndDate: BusinessDate;
  premiumInForce: number;
}

/** A page of search results, newest first (007 FR-003). */
export interface PolicySearchPage {
  items: PolicySummary[];
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
}

/** A policy search: text (number or business name), status, page (007). */
export interface PolicySearchQuery {
  q: string;
  status: PolicyStatus | '';
  page: number;
}

export type QuoteIssueStatus = 'VALID' | 'EXPIRED' | 'ISSUED';

/** One quote in a case search (011 searchQuotes). */
export interface QuoteSearchItem {
  reference: string;
  businessName: string;
  createdOn: BusinessDate;
  annualPremium: number;
  reviewNeeded: boolean;
  reviewDecision: 'APPROVED' | 'DECLINED' | null;
  issueStatus: QuoteIssueStatus;
  /** Set when issueStatus is ISSUED. */
  policyNumber: string | null;
}

/** A page of quotes, newest first (011 searchQuotes). */
export interface QuoteSearchPage {
  items: QuoteSearchItem[];
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
}

/** A quote with its issue status (003 QuoteToIssue). */
export interface QuoteToIssue {
  quote: Quote;
  status: QuoteIssueStatus;
  /** Set when status is ISSUED. */
  policyNumber: string | null;
  /** The error an issue attempt would get now, or null. */
  blockedBy: ProblemError | null;
}

export interface ProblemError {
  code: string;
  field: string | null;
  message: string;
}

/** RFC 9457 Problem Details with the errors extension. */
export interface Problem {
  type: string;
  title: string;
  status: number;
  detail?: string | null;
  errors?: ProblemError[];
}
