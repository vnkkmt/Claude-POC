import { HttpErrorResponse } from '@angular/common/http';
import { FormGroup } from '@angular/forms';
import { HttpValidationProblemDetails } from '../api/models';

/** RFC 7807 body from the API. Generated type; never redeclare it by hand. */
export type ProblemDetails = HttpValidationProblemDetails;

const FALLBACK = 'Something went wrong. Please try again.';

export function toProblemDetails(err: unknown): ProblemDetails {
  if (err instanceof HttpErrorResponse) {
    let body: unknown = err.error;
    if (typeof body === 'string') {
      try {
        body = JSON.parse(body);
      } catch {
        body = null;
      }
    }
    if (body && typeof body === 'object' && ('title' in body || 'errors' in body)) {
      return { status: err.status, ...(body as ProblemDetails) };
    }
    return {
      status: err.status,
      title: err.status === 0 ? 'Cannot reach the server.' : err.statusText || FALLBACK,
    };
  }
  return { title: FALLBACK };
}

export function problemMessage(problem: ProblemDetails): string {
  return problem.detail ?? problem.title ?? FALLBACK;
}

/**
 * Puts server errors on form controls as `{ server: message }`.
 * - `errors` keys match controls by name, ignoring case (`Name` → `name`).
 * - A 409 with no `errors` goes on `conflictField`, if given.
 * Returns a form-level message for anything it couldn't place, else null.
 * Server errors clear by themselves when the user edits the control.
 */
export function applyProblemToForm(
  form: FormGroup,
  problem: ProblemDetails,
  conflictField?: string,
): string | null {
  const controlNames = Object.keys(form.controls);
  const unplaced: string[] = [];

  for (const [key, messages] of Object.entries(problem.errors ?? {})) {
    const name = controlNames.find((c) => c.toLowerCase() === key.toLowerCase());
    const control = name ? form.controls[name] : null;
    if (control) {
      control.setErrors({ ...control.errors, server: messages.join(' ') });
      control.markAsTouched();
    } else {
      unplaced.push(...messages);
    }
  }

  // The generated type allows status as number | string | null.
  const status = Number(problem.status);
  if (!problem.errors && status === 409 && conflictField && form.controls[conflictField]) {
    const control = form.controls[conflictField];
    control.setErrors({ ...control.errors, server: problemMessage(problem) });
    control.markAsTouched();
    return null;
  }

  if (unplaced.length) return unplaced.join(' ');
  return problem.errors ? null : problemMessage(problem);
}
