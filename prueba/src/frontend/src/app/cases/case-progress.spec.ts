import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CaseStep } from './case-state';
import { CaseProgress } from './case-progress';

const atReview: CaseStep[] = [
  { label: 'Quote', state: 'done', note: 'Q-000028' },
  { label: 'Review', state: 'current', note: 'Needs a decision' },
  { label: 'Policy', state: 'notYet', note: '' },
  { label: 'Changes', state: 'notYet', note: '' },
];

const atPolicy: CaseStep[] = [
  { label: 'Quote', state: 'done', note: 'Q-000028' },
  { label: 'Review', state: 'done', note: 'Approved by Ana Garcia on 08 Dec 2026' },
  { label: 'Policy', state: 'current', note: 'Ready to issue' },
  { label: 'Changes', state: 'notYet', note: '' },
];

describe('011:FR-002 CaseProgress, the four steps of a case (research R-6)', () => {
  let fixture: ComponentFixture<CaseProgress>;

  async function render(steps: CaseStep[]): Promise<void> {
    fixture.componentRef.setInput('steps', steps);
    await fixture.whenStable();
  }

  function root(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  function items(): HTMLLIElement[] {
    return Array.from(root().querySelectorAll<HTMLLIElement>('ol > li'));
  }

  function text(element: Element | null | undefined): string {
    return element?.textContent?.replace(/\s+/g, ' ').trim() ?? '';
  }

  beforeEach(() => {
    fixture = TestBed.createComponent(CaseProgress);
  });

  it('011:FR-002 is a list named "Case progress" of the four steps, each saying where it stands', async () => {
    await render(atReview);

    expect(root().querySelector('ol')?.getAttribute('aria-label')).toBe('Case progress');
    expect(items().map((item) => text(item.querySelector('.label')))).toEqual([
      'Quote',
      'Review',
      'Policy',
      'Changes',
    ]);
    expect(items().map((item) => text(item.querySelector('.state')))).toEqual([
      'Done',
      'Current',
      'Not yet',
      'Not yet',
    ]);
    expect(text(items()[1].querySelector('.note'))).toBe('Needs a decision');
  });

  it('011:EC-005 marks only the current step as the current one for assistive technology', async () => {
    await render(atReview);

    expect(items().map((item) => item.getAttribute('aria-current'))).toEqual([
      null,
      'step',
      null,
      null,
    ]);
  });

  it('011:FR-002 a step that is not needed or has stopped says so, with the reason', async () => {
    await render([
      { label: 'Quote', state: 'done', note: 'Q-000028' },
      { label: 'Review', state: 'stopped', note: 'Declined by Ana Garcia: Kitchen fire risk' },
      { label: 'Policy', state: 'notYet', note: '' },
      { label: 'Changes', state: 'notYet', note: '' },
    ]);

    expect(text(items()[1].querySelector('.state'))).toBe('Stopped');
    expect(text(items()[1].querySelector('.note'))).toBe(
      'Declined by Ana Garcia: Kitchen fire risk',
    );

    await render([{ label: 'Review', state: 'notNeeded', note: 'Not needed' }]);
    expect(text(items()[0].querySelector('.state'))).toBe('Not needed');
    expect(items()[0].querySelector('.note')).toBeNull();
  });

  it('011:EC-005 announces where the case now stands in a polite live region', async () => {
    await render(atReview);
    const live = root().querySelector('[aria-live="polite"]');
    expect(text(live)).toBe('Current step: Review');

    await render(atPolicy);
    expect(text(live)).toBe('Current step: Policy');

    await render([{ label: 'Review', state: 'stopped', note: 'Expired on 06 Jan 2027' }]);
    expect(text(live)).toBe('Stopped at Review: Expired on 06 Jan 2027');
  });
});
