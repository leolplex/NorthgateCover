import { HttpErrorResponse } from '@angular/common/http';
import { Problem, ProblemError } from './api-models';
import { ClientErrorCode, clientErrorMessage } from './error-messages';

/** Errors to show: one message per field, and form-level messages above the form. */
export interface FormErrors {
  fieldErrors: Record<string, string>;
  formErrors: string[];
}

function isProblemError(value: unknown): value is ProblemError {
  if (typeof value !== 'object' || value === null) {
    return false;
  }
  const candidate = value as Record<string, unknown>;
  return (
    typeof candidate['code'] === 'string' &&
    typeof candidate['message'] === 'string' &&
    (candidate['field'] === null || typeof candidate['field'] === 'string')
  );
}

function isProblem(value: unknown): value is Problem & { errors: ProblemError[] } {
  if (typeof value !== 'object' || value === null) {
    return false;
  }
  const errors = (value as Record<string, unknown>)['errors'];
  return Array.isArray(errors) && errors.length > 0 && errors.every(isProblemError);
}

/**
 * Maps a failed request to what the page shows (FR-011, single error format; 010 FR-005): the
 * first server message for a field the page shows goes on that field. Every other message goes
 * in the list above the form, in the order the server sent it (010 EC-001): a message with no
 * field, a further message for a field, or a message for a field not in `shownFields`. Without
 * `shownFields`, every field counts as shown. No message is dropped (010 data-model.md). A
 * response that is not a Problem gets the caller's client-only message (010 FR-006).
 */
export function toFormErrors(
  error: unknown,
  fallback: ClientErrorCode = 'QUOTE_REQUEST_FAILED',
  shownFields?: readonly string[],
): FormErrors {
  const body = error instanceof HttpErrorResponse ? error.error : error;
  if (!isProblem(body)) {
    // Not a Problem body (network failure, proxy error page): the client-only catalog message.
    return { fieldErrors: {}, formErrors: [clientErrorMessage(fallback)] };
  }

  // A Map, so a field named like an Object key ("toString") is still a field (010 review).
  const fieldErrors = new Map<string, string>();
  const formErrors: string[] = [];
  for (const { field, message } of body.errors) {
    const onField =
      field !== null && !fieldErrors.has(field) && (!shownFields || shownFields.includes(field));
    if (onField) {
      fieldErrors.set(field, message);
    } else {
      formErrors.push(message);
    }
  }
  return { fieldErrors: Object.fromEntries(fieldErrors), formErrors };
}
