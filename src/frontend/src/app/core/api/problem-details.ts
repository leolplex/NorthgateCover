import { HttpErrorResponse } from '@angular/common/http';
import { Problem, ProblemError } from './api-models';
import { clientErrorMessage } from './error-messages';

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
 * Maps a failed request to what the form shows (FR-011, single error format): each server
 * error on its field with the server's message; errors with field null above the form.
 */
export function toFormErrors(error: unknown): FormErrors {
  const body = error instanceof HttpErrorResponse ? error.error : error;
  if (!isProblem(body)) {
    // Not a Problem body (network failure, proxy error page): the client-only catalog message.
    return { fieldErrors: {}, formErrors: [clientErrorMessage('QUOTE_REQUEST_FAILED')] };
  }

  const result: FormErrors = { fieldErrors: {}, formErrors: [] };
  for (const problemError of body.errors) {
    if (problemError.field === null) {
      result.formErrors.push(problemError.message);
    } else if (!(problemError.field in result.fieldErrors)) {
      result.fieldErrors[problemError.field] = problemError.message;
    }
  }
  return result;
}
