// Types for the frontend-backend contract: especificacion/001-quote/contracts/openapi.yaml.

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
