// Messages for the checks the form makes itself, before submitting, and for the client-only
// codes shown when no server error can be read. Copied from especificacion/001-quote and
// 003-issue-policy contracts/error-codes.md; scripts/check-error-catalog.ps1 keeps them
// identical. Errors returned by the server are shown with the server's own message.

export type ClientErrorCode =
  | 'BUSINESS_NAME_REQUIRED'
  | 'BUSINESS_NAME_TOO_LONG'
  | 'BUSINESS_TYPE_REQUIRED'
  | 'INSURED_VALUE_REQUIRED'
  | 'INSURED_VALUE_OUT_OF_RANGE'
  | 'INSURED_VALUE_TOO_PRECISE'
  | 'START_DATE_REQUIRED'
  | 'START_DATE_OUT_OF_WINDOW'
  | 'QUOTE_OPTIONS_UNAVAILABLE'
  | 'QUOTE_REQUEST_FAILED'
  | 'QUOTE_REFERENCE_REQUIRED'
  | 'AGENT_NAME_REQUIRED'
  | 'AGENT_NAME_TOO_LONG'
  | 'POLICY_OPTIONS_UNAVAILABLE'
  | 'QUOTE_LOOKUP_FAILED'
  | 'POLICY_ISSUE_FAILED'
  | 'ENDORSEMENT_FAILED'
  | 'CANCELLATION_FAILED'
  | 'POLICY_LOAD_FAILED'
  | 'POLICY_SEARCH_FAILED'
  | 'QUOTE_REVIEW_FAILED'
  | 'CASE_SEARCH_FAILED'
  | 'CASE_LOAD_FAILED';

export const CLIENT_ERROR_MESSAGES: Readonly<Record<ClientErrorCode, string>> = {
  BUSINESS_NAME_REQUIRED: 'Enter the business name.',
  BUSINESS_NAME_TOO_LONG: 'The business name must be {businessNameMaxLength} characters or fewer.',
  BUSINESS_TYPE_REQUIRED: 'Choose a business type.',
  INSURED_VALUE_REQUIRED: 'Enter the insured value.',
  INSURED_VALUE_OUT_OF_RANGE:
    'The insured value must be between {insuredValueMin} and {insuredValueMax}.',
  INSURED_VALUE_TOO_PRECISE: 'The insured value can have at most 2 decimals.',
  START_DATE_REQUIRED: 'Enter a valid start date.',
  START_DATE_OUT_OF_WINDOW: 'The start date must be between {startDateMin} and {startDateMax}.',
  QUOTE_OPTIONS_UNAVAILABLE: 'The quote form could not be loaded. Try again later.',
  QUOTE_REQUEST_FAILED: 'The quote could not be created. Check your connection and try again.',
  QUOTE_REFERENCE_REQUIRED: 'Enter the quote reference.',
  AGENT_NAME_REQUIRED: 'Enter your name.',
  AGENT_NAME_TOO_LONG: 'Your name must be {agentNameMaxLength} characters or fewer.',
  POLICY_OPTIONS_UNAVAILABLE: 'Issuing is not available right now. Try again later.',
  QUOTE_LOOKUP_FAILED: 'The quote could not be loaded. Check your connection and try again.',
  POLICY_ISSUE_FAILED: 'The policy could not be issued. Check your connection and try again.',
  ENDORSEMENT_FAILED: 'The policy could not be endorsed. Check your connection and try again.',
  CANCELLATION_FAILED: 'The policy could not be cancelled. Check your connection and try again.',
  POLICY_LOAD_FAILED: 'The policy could not be loaded. Check your connection and try again.',
  POLICY_SEARCH_FAILED: 'The search could not be run. Check your connection and try again.',
  QUOTE_REVIEW_FAILED: 'The review could not be saved. Check your connection and try again.',
  CASE_SEARCH_FAILED: 'The search could not be run. Check your connection and try again.',
  CASE_LOAD_FAILED: 'The case could not be loaded. Check your connection and try again.',
};

/** The message for a client-side check, with {placeholders} filled from params. */
export function clientErrorMessage(
  code: ClientErrorCode,
  params: Readonly<Record<string, string>> = {},
): string {
  return CLIENT_ERROR_MESSAGES[code].replace(/\{(\w+)\}/g, (match, name: string) =>
    name in params ? params[name] : match,
  );
}
