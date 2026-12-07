import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { Observable, of, throwError } from 'rxjs';
import { PolicySearchPage, PolicySearchQuery, PolicySummary } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { PolicyApi } from './policy-api';
import { SearchPolicies } from './search-policies';

function summary(n: number, status: PolicySummary['status'] = 'ACTIVE'): PolicySummary {
  return {
    policyNumber: `P-${String(n).padStart(6, '0')}`,
    businessName: n === 1 ? 'Corner Books' : 'Bella Pasta',
    status,
    startDate: '2027-01-15',
    termEndDate: '2028-01-14',
    premiumInForce: status === 'ACTIVE' ? 420 : 0,
  };
}

function page(items: PolicySummary[], pageNumber = 1, totalItems = items.length): PolicySearchPage {
  return {
    items,
    page: pageNumber,
    pageSize: 20,
    totalItems,
    totalPages: Math.ceil(totalItems / 20),
  };
}

class FakePolicyApi {
  queries: PolicySearchQuery[] = [];
  result: Observable<PolicySearchPage> = of(page([summary(2, 'CANCELLED'), summary(1)]));

  searchPolicies(query: PolicySearchQuery): Observable<PolicySearchPage> {
    this.queries.push(query);
    return this.result;
  }
}

describe('007:US1 007:FR-007 SearchPolicies, the Search policies page', () => {
  let fixture: ComponentFixture<SearchPolicies>;
  let api: FakePolicyApi;

  beforeEach(async () => {
    api = new FakePolicyApi();
    await TestBed.configureTestingModule({
      imports: [SearchPolicies],
      providers: [provideRouter([]), { provide: PolicyApi, useValue: api }],
    }).compileComponents();
    fixture = TestBed.createComponent(SearchPolicies);
    await fixture.whenStable();
  });

  function root(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  function rows(): string[] {
    return [...root().querySelectorAll('[data-testid="search-row"]')].map((row) =>
      [...row.querySelectorAll('td')].map((cell) => cell.textContent?.trim() ?? '').join(' '),
    );
  }

  function text(testId: string): string | undefined {
    return root()
      .querySelector(`[data-testid="${testId}"]`)
      ?.textContent?.replace(/\s+/g, ' ')
      .trim();
  }

  async function search(q: string, status = ''): Promise<void> {
    const input = root().querySelector<HTMLInputElement>('input[name="q"]')!;
    input.value = q;
    input.dispatchEvent(new Event('input'));
    const select = root().querySelector<HTMLSelectElement>('select[name="status"]')!;
    select.value = status;
    select.dispatchEvent(new Event('change'));
    root().querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
  }

  it('007:FR-004 lists every policy on load with number, business, status, term and premium', () => {
    expect(api.queries).toEqual([{ q: '', status: '', page: 1 }]);
    expect(rows()).toEqual([
      'P-000002 Bella Pasta Cancelled 15 Jan 2027 – 14 Jan 2028 €0.00',
      'P-000001 Corner Books Active 15 Jan 2027 – 14 Jan 2028 €420.00',
    ]);
    expect(text('search-summary')).toBe('2 policies, page 1 of 1');
  });

  it('007:FR-004 each policy number opens its history', () => {
    const link = root().querySelector<HTMLAnchorElement>('[data-testid="search-row"] a')!;

    expect(link.getAttribute('href')).toBe('/policies/history?number=P-000002');
  });

  it('007:US1-AS1 007:US1-AS3 sends the text and the status from page 1', async () => {
    api.result = of(page([summary(1)]));

    await search(' corner ', 'ACTIVE');

    expect(api.queries.at(-1)).toEqual({ q: ' corner ', status: 'ACTIVE', page: 1 });
    expect(rows()).toEqual(['P-000001 Corner Books Active 15 Jan 2027 – 14 Jan 2028 €420.00']);
    expect(text('search-summary')).toBe('1 policy, page 1 of 1');
  });

  it('007:US1-AS4 007:FR-003 moves between pages with the same search', async () => {
    api.result = of(page([summary(1)], 1, 25));
    await search('');

    (root().querySelector('[data-testid="next-page"]') as HTMLButtonElement).click();
    await fixture.whenStable();

    expect(api.queries.at(-1)).toEqual({ q: '', status: '', page: 2 });
    expect(
      (root().querySelector('[data-testid="previous-page"]') as HTMLButtonElement).disabled,
    ).toBe(true);
  });

  it('007:US1-AS5 no match says so, with no pages', async () => {
    api.result = of(page([]));

    await search('nowhere');

    expect(text('no-results')).toBe('No policies match your search.');
    expect(root().querySelector('[data-testid="next-page"]')).toBeNull();
  });

  it('007:FR-006 a 400 shows the server message', async () => {
    api.result = throwError(
      () =>
        new HttpErrorResponse({
          status: 400,
          error: {
            type: 'https://northgate.example/problems/validation',
            title: 'The request has invalid fields.',
            status: 400,
            errors: [
              {
                code: 'SEARCH_STATUS_INVALID',
                field: 'status',
                message: 'The status must be ACTIVE, CANCELLED or EXPIRED.',
              },
            ],
          },
        }),
    );

    await search('', 'EXPIRED');

    expect(root().querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      'The status must be ACTIVE, CANCELLED or EXPIRED.',
    );
  });

  it('007:FR-006 a network failure shows POLICY_SEARCH_FAILED', async () => {
    api.result = throwError(() => new HttpErrorResponse({ status: 0 }));

    await search('corner');

    expect(root().querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      clientErrorMessage('POLICY_SEARCH_FAILED'),
    );
  });
});
