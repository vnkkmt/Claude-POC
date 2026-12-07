import { TestBed } from '@angular/core/testing';
import { ProblemDetails } from '../../../core/errors/problem-details';
import { ProjectFormComponent } from './project-form.component';

/** Types a name (as the user would before submitting), then delivers the server's answer. */
async function renderWithServerProblem(problem: ProblemDetails): Promise<HTMLElement> {
  const fixture = TestBed.createComponent(ProjectFormComponent);
  await fixture.whenStable();
  const el = fixture.nativeElement as HTMLElement;

  const name = el.querySelector<HTMLInputElement>('input[formcontrolname=name]')!;
  name.value = 'Website';
  name.dispatchEvent(new Event('input'));

  fixture.componentRef.setInput('problem', problem);
  await fixture.whenStable();
  return el;
}

describe('ProjectFormComponent', () => {
  it('shows a 409 against the name field', async () => {
    const el = await renderWithServerProblem({
      status: 409,
      detail: "A project named 'Website' already exists.",
    });

    expect(el.querySelector('mat-error')?.textContent).toContain('already exists');
  });

  it('shows a 400 validation error against the name field', async () => {
    const el = await renderWithServerProblem({
      status: 400,
      errors: { Name: ['Name is taken by the server rule.'] },
    });

    expect(el.querySelector('mat-error')?.textContent).toContain('server rule');
  });

  it('does not emit save when the name is blank', async () => {
    const fixture = TestBed.createComponent(ProjectFormComponent);
    const save = vi.fn();
    fixture.componentInstance.save.subscribe(save);
    await fixture.whenStable();

    (fixture.nativeElement as HTMLElement)
      .querySelector<HTMLButtonElement>('button[type=submit]')!
      .click();

    expect(save).not.toHaveBeenCalled();
  });
});
