import { HttpErrorResponse } from '@angular/common/http';
import { Problem, ProblemError } from './api-models';

/** Errors to show: one message per field, and form-level messages above the form. */
export interface FormErrors {
  fieldErrors: Record<string, string>;
  formErrors: string[];
}

/** Shown when the response is not a Problem body (network failure, proxy error page). */
export const GENERIC_FORM_ERROR =
  'The quote could not be created. Check your connection and try again.';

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
    return { fieldErrors: {}, formErrors: [GENERIC_FORM_ERROR] };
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
