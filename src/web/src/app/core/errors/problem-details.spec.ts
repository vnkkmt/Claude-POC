import { HttpErrorResponse } from '@angular/common/http';
import { FormControl, FormGroup } from '@angular/forms';
import { applyProblemToForm, problemMessage, toProblemDetails } from './problem-details';

describe('problem-details', () => {
  it('reads the ProblemDetails body from an HttpErrorResponse', () => {
    const err = new HttpErrorResponse({
      status: 404,
      error: { title: 'Project.NotFound', detail: 'Not found.' },
    });
    expect(toProblemDetails(err)).toMatchObject({ status: 404, detail: 'Not found.' });
  });

  it('parses a JSON string body', () => {
    const err = new HttpErrorResponse({ status: 409, error: '{"title":"Conflict"}' });
    expect(toProblemDetails(err)).toMatchObject({ status: 409, title: 'Conflict' });
  });

  it('falls back to statusText for a non-JSON body', () => {
    const err = new HttpErrorResponse({ status: 500, statusText: 'Server Error', error: '<html>' });
    expect(toProblemDetails(err)).toEqual({ status: 500, title: 'Server Error' });
  });

  it('reports status 0 as unreachable', () => {
    expect(toProblemDetails(new HttpErrorResponse({ status: 0 })).title).toBe(
      'Cannot reach the server.',
    );
  });

  it('prefers detail over title in problemMessage', () => {
    expect(problemMessage({ title: 'T', detail: 'D' })).toBe('D');
    expect(problemMessage({ title: 'T' })).toBe('T');
  });

  it('maps PascalCase validation keys onto camelCase controls', () => {
    const form = new FormGroup({ name: new FormControl('') });
    const message = applyProblemToForm(form, { status: 400, errors: { Name: ['Name is required.'] } });
    expect(form.controls.name.getError('server')).toBe('Name is required.');
    expect(message).toBeNull();
  });

  it('returns errors it cannot place as a form-level message', () => {
    const form = new FormGroup({ name: new FormControl('') });
    const message = applyProblemToForm(form, { status: 400, errors: { Other: ['Bad other.'] } });
    expect(message).toBe('Bad other.');
  });

  it('puts a 409 on the conflict field', () => {
    const form = new FormGroup({ name: new FormControl('Website') });
    const message = applyProblemToForm(
      form,
      { status: 409, detail: "A project named 'Website' already exists." },
      'name',
    );
    expect(form.controls.name.getError('server')).toContain('already exists');
    expect(message).toBeNull();
  });

  it('returns a non-field problem as a form-level message', () => {
    const form = new FormGroup({ name: new FormControl('') });
    expect(applyProblemToForm(form, { status: 500, title: 'Boom' })).toBe('Boom');
  });
});
