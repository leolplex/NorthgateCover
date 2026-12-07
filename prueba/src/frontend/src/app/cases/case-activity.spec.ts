import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CaseActivity } from './case-activity';
import { CaseActivityEntry } from './case-state';

describe('011:FR-007 CaseActivity, what happened to a case', () => {
  let fixture: ComponentFixture<CaseActivity>;

  async function render(entries: CaseActivityEntry[]): Promise<void> {
    fixture = TestBed.createComponent(CaseActivity);
    fixture.componentRef.setInput('entries', entries);
    await fixture.whenStable();
  }

  /** Each row's parts (date, what, who), joined with a space. */
  function rows(): string[] {
    return Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('li')).map((li) =>
      Array.from(li.querySelectorAll('span'))
        .map((span) => span.textContent?.trim())
        .join(' '),
    );
  }

  it('011:US1-AS5 011:FR-007 lists each entry in the order given, with its date and who', async () => {
    await render([
      { date: '2026-12-07', text: 'Quote Q-000028 priced', who: null },
      { date: '2026-12-08', text: 'Approved', who: 'Ana Garcia' },
      { date: '2026-12-09', text: 'Policy P-000010 issued', who: 'Luis Perez' },
    ]);

    expect(rows()).toEqual([
      '07 Dec 2026 Quote Q-000028 priced',
      '08 Dec 2026 Approved Ana Garcia',
      '09 Dec 2026 Policy P-000010 issued Luis Perez',
    ]);
  });

  it('011:FR-007 has a heading that names the list', async () => {
    await render([{ date: '2026-12-07', text: 'Quote Q-000028 priced', who: null }]);
    const root = fixture.nativeElement as HTMLElement;
    const section = root.querySelector('section');
    const heading = root.querySelector('h2');

    expect(heading?.textContent?.trim()).toBe('Case activity');
    expect(section?.getAttribute('aria-labelledby')).toBe(heading?.id);
  });
});
