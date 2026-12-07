import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { Observable, of } from 'rxjs';
import { CaseSearchBox } from './case-search-box';
import { CaseSearchOutcome, CaseSearchRule, NO_CASE_MATCHES } from './case-search-rule';

class FakeRule {
  asked: string[] = [];
  outcome: CaseSearchOutcome = { kind: 'open', reference: 'Q-000028' };

  resolve(text: string): Observable<CaseSearchOutcome> {
    this.asked.push(text);
    return of(this.outcome);
  }
}

describe('011:FR-008 CaseSearchBox, finding a case by reference, policy or name', () => {
  let fixture: ComponentFixture<CaseSearchBox>;
  let rule: FakeRule;
  let navigated: unknown[];

  beforeEach(async () => {
    rule = new FakeRule();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: CaseSearchRule, useValue: rule }],
    });
    navigated = [];
    const router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockImplementation((commands, extras) => {
      navigated.push(extras ? [commands, extras] : [commands]);
      return Promise.resolve(true);
    });
    fixture = TestBed.createComponent(CaseSearchBox);
    await fixture.whenStable();
  });

  function root(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  async function search(text: string): Promise<void> {
    const field = root().querySelector<HTMLInputElement>('input[name="q"]')!;
    field.value = text;
    field.dispatchEvent(new Event('input'));
    root().querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
  }

  it('011:FR-008 is labelled for finding a case', () => {
    expect(root().querySelector('label')?.textContent?.trim()).toBe('Find a case');
    expect(root().querySelector('input[name="q"]')?.getAttribute('placeholder')).toBe(
      'Quote, policy or business name',
    );
  });

  it('011:US3-AS1 a reference or policy number opens the case', async () => {
    await search('P-000010');

    expect(rule.asked).toEqual(['P-000010']);
    expect(navigated).toEqual([[['/cases', 'Q-000028']]]);
  });

  it('011:US3-AS2 a name opens the search results', async () => {
    rule.outcome = { kind: 'list', q: 'harbour' };

    await search('harbour');

    expect(navigated).toEqual([[['/cases'], { queryParams: { q: 'harbour' } }]]);
  });

  it('011:EC-002 no match says so and keeps the text', async () => {
    rule.outcome = { kind: 'none', message: NO_CASE_MATCHES };

    await search('Q-999999');

    expect(navigated).toEqual([]);
    expect(root().querySelector('[role="status"]')?.textContent?.trim()).toBe(NO_CASE_MATCHES);
    expect(root().querySelector<HTMLInputElement>('input[name="q"]')!.value).toBe('Q-999999');
  });

  it('011:FR-008 a failed search shows why', async () => {
    rule.outcome = { kind: 'error', messages: ['The search could not be run.'] };

    await search('P-000010');

    expect(root().querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      'The search could not be run.',
    );
  });
});
