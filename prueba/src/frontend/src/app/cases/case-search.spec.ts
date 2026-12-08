import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Observable, of, throwError } from 'rxjs';
import {
  PolicySearchPage,
  PolicySearchQuery,
  PolicySummary,
  QuoteSearchItem,
  QuoteSearchPage,
} from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { routes } from '../app.routes';
import { PolicyApi } from '../policies/policy-api';
import { QuoteApi } from '../quotes/quote-api';
import { CaseApi } from './case-api';
import { CaseSearch } from './case-search';
import { NO_CASE_MATCHES } from './case-search-rule';

function item(overrides: Partial<QuoteSearchItem>): QuoteSearchItem {
  return {
    reference: 'Q-000028',
    businessName: 'Harbour Kitchen',
    createdOn: '2026-12-07',
    annualPremium: 4488,
    reviewNeeded: false,
    reviewDecision: null,
    issueStatus: 'VALID',
    policyNumber: null,
    ...overrides,
  };
}

function page(items: QuoteSearchItem[], overrides: Partial<QuoteSearchPage> = {}): QuoteSearchPage {
  return { items, page: 1, pageSize: 20, totalItems: items.length, totalPages: 1, ...overrides };
}

class FakeCaseApi {
  searched: { q: string; page: number }[] = [];
  result: Observable<QuoteSearchPage> = of(page([]));

  searchQuotes(q: string, pageNumber: number): Observable<QuoteSearchPage> {
    this.searched.push({ q, page: pageNumber });
    return this.result;
  }
}

function policy(overrides: Partial<PolicySummary>): PolicySummary {
  return {
    policyNumber: 'P-000010',
    businessName: 'Harbour Kitchen',
    status: 'ACTIVE',
    startDate: '2027-01-20',
    termEndDate: '2028-01-19',
    premiumInForce: 4488,
    ...overrides,
  };
}

class FakePolicyApi {
  searched: PolicySearchQuery[] = [];
  result: Observable<PolicySearchPage> = of({
    items: [],
    page: 1,
    pageSize: 20,
    totalItems: 0,
    totalPages: 0,
  });

  searchPolicies(query: PolicySearchQuery): Observable<PolicySearchPage> {
    this.searched.push(query);
    return this.result;
  }
}

describe('011:US3-AS2 CaseSearch, the cases matching a search', () => {
  let fixture: ComponentFixture<CaseSearch>;
  let api: FakeCaseApi;
  let policies: FakePolicyApi;

  beforeEach(() => {
    api = new FakeCaseApi();
    policies = new FakePolicyApi();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: CaseApi, useValue: api },
        { provide: PolicyApi, useValue: policies },
      ],
    });
  });

  async function render(q = 'harbour', pageNumber?: string, status?: string): Promise<void> {
    fixture = TestBed.createComponent(CaseSearch);
    fixture.componentRef.setInput('q', q);
    if (pageNumber !== undefined) {
      fixture.componentRef.setInput('page', pageNumber);
    }
    if (status !== undefined) {
      fixture.componentRef.setInput('status', status);
    }
    await fixture.whenStable();
  }

  function statusField(): HTMLSelectElement {
    return root().querySelector<HTMLSelectElement>('select[name="status"]')!;
  }

  function root(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  function rows(): string[] {
    return Array.from(root().querySelectorAll('.results li')).map((li) =>
      Array.from(li.querySelectorAll('.business, .refs, .stands'))
        .map((part) => part.textContent?.replace(/\s+/g, ' ').trim())
        .join(' | '),
    );
  }

  it('011:US3-AS2 011:FR-010 lists each case once with business, references and where it stands', async () => {
    api.result = of(
      page([
        item({ reference: 'Q-000031', businessName: 'Harbour Bakery', reviewNeeded: true }),
        item({
          reference: 'Q-000030',
          businessName: 'Harbour Books',
          reviewNeeded: true,
          reviewDecision: 'DECLINED',
        }),
        item({ reference: 'Q-000029', businessName: 'Harbour Cafe', issueStatus: 'EXPIRED' }),
        item({ reference: 'Q-000028', issueStatus: 'ISSUED', policyNumber: 'P-000010' }),
        item({ reference: 'Q-000027', businessName: 'Harbour Deli' }),
      ]),
    );

    await render();

    expect(api.searched).toEqual([{ q: 'harbour', page: 1 }]);
    expect(rows()).toEqual([
      'Harbour Bakery | Q-000031 | Needs review',
      'Harbour Books | Q-000030 | Declined',
      'Harbour Cafe | Q-000029 | Expired',
      'Harbour Kitchen | Q-000028 · P-000010 | Issued',
      'Harbour Deli | Q-000027 | Ready to issue',
    ]);
    expect(root().querySelector('.results li a')?.getAttribute('href')).toBe('/cases/Q-000031');
  });

  it('011:FR-008 with no search text it is the Cases page: every case, newest first', async () => {
    api.result = of(page([item({ reference: 'Q-000031' }), item({ reference: 'Q-000030' })]));

    await render('');

    expect(api.searched).toEqual([{ q: '', page: 1 }]);
    expect(root().querySelector('h1')?.textContent?.trim()).toBe('Cases');
    expect(rows()).toHaveLength(2);
  });

  it('011:US3-AS2 with search text the heading says it is a search', async () => {
    await render('harbour');

    expect(root().querySelector('h1')?.textContent?.trim()).toBe('Find a case');
  });

  it('011:US3-AS3 no match says so and keeps the search text', async () => {
    await render('nothing like this');

    expect(root().querySelector('[data-testid="no-match"]')?.textContent?.trim()).toBe(
      NO_CASE_MATCHES,
    );
    expect(root().querySelector<HTMLInputElement>('app-case-search-box input')!.value).toBe(
      'nothing like this',
    );
  });

  it('011:US3-AS2 results come in pages, with Previous and Next', async () => {
    api.result = of(page([item({})], { page: 2, totalItems: 45, totalPages: 3 }));

    await render('harbour', '2');

    expect(api.searched).toEqual([{ q: 'harbour', page: 2 }]);
    expect(root().querySelector('[data-testid="page-of"]')?.textContent?.trim()).toBe(
      'Page 2 of 3',
    );
    expect(root().querySelector('a[data-testid="previous"]')?.getAttribute('href')).toBe(
      '/cases?q=harbour&page=1',
    );
    expect(root().querySelector('a[data-testid="next"]')?.getAttribute('href')).toBe(
      '/cases?q=harbour&page=3',
    );
  });

  it('011:US3-AS2 the first page has no Previous and the last no Next', async () => {
    api.result = of(page([item({})]));

    await render();

    expect(root().querySelector('[data-testid="previous"]')).toBeNull();
    expect(root().querySelector('[data-testid="next"]')).toBeNull();
  });

  it('011:US3-AS2 a page that is not a number is asked for as page 1', async () => {
    await render('harbour', 'x');

    expect(api.searched).toEqual([{ q: 'harbour', page: 1 }]);
  });

  describe('011:FR-015 007:FR-007 the status filter', () => {
    it('011:FR-015 offers every case or the policies of one status, every case by default', async () => {
      await render();

      expect(
        Array.from(statusField().options).map((o) => [o.value, o.textContent?.trim()]),
      ).toEqual([
        ['', 'All cases'],
        ['ACTIVE', 'Active policies'],
        ['CANCELLED', 'Cancelled policies'],
        ['EXPIRED', 'Expired policies'],
      ]);
      expect(statusField().value).toBe('');
      expect(statusField().closest('mat-form-field')?.classList).toContain(
        'mat-form-field-appearance-outline',
      );
      expect(policies.searched).toEqual([]);
    });

    it('011:FR-015 007:FR-007 a status lists its policies with the text and the page, each opening its case', async () => {
      policies.result = of({
        items: [
          policy({ policyNumber: 'P-000012', businessName: 'Harbour Books', status: 'CANCELLED' }),
          policy({ status: 'CANCELLED' }),
        ],
        page: 2,
        pageSize: 20,
        totalItems: 45,
        totalPages: 3,
      });

      await render('harbour', '2', 'CANCELLED');

      expect(policies.searched).toEqual([{ q: 'harbour', status: 'CANCELLED', page: 2 }]);
      expect(api.searched).toEqual([]);
      expect(statusField().value).toBe('CANCELLED');
      expect(rows()).toEqual([
        'Harbour Books | P-000012 | Cancelled',
        'Harbour Kitchen | P-000010 | Cancelled',
      ]);
      expect(
        Array.from(root().querySelectorAll('.results a')).map((a) => a.getAttribute('href')),
      ).toEqual(['/cases/P-000012', '/cases/P-000010']);
      expect(root().querySelector('a[data-testid="next"]')?.getAttribute('href')).toBe(
        '/cases?q=harbour&page=3&status=CANCELLED',
      );
    });

    it('011:FR-015 Active and Expired read as such', async () => {
      policies.result = of({
        items: [
          policy({ status: 'ACTIVE' }),
          policy({ policyNumber: 'P-000011', status: 'EXPIRED' }),
        ],
        page: 1,
        pageSize: 20,
        totalItems: 2,
        totalPages: 1,
      });

      await render('', undefined, 'ACTIVE');

      expect(rows()).toEqual([
        'Harbour Kitchen | P-000010 | Active',
        'Harbour Kitchen | P-000011 | Expired',
      ]);
    });

    it('011:FR-015 choosing a status searches again from page 1, keeping the text', async () => {
      await render('harbour', '3');
      const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

      statusField().value = 'EXPIRED';
      statusField().dispatchEvent(new Event('change'));
      statusField().value = '';
      statusField().dispatchEvent(new Event('change'));

      expect(navigate.mock.calls).toEqual([
        [['/cases'], { queryParams: { q: 'harbour', status: 'EXPIRED' } }],
        [['/cases'], { queryParams: { q: 'harbour', status: null } }],
      ]);
    });

    it('011:FR-015 a status no policy can have lists every case', async () => {
      await render('harbour', undefined, 'LAPSED');

      expect(api.searched).toEqual([{ q: 'harbour', page: 1 }]);
      expect(policies.searched).toEqual([]);
      expect(statusField().value).toBe('');
    });

    it('011:FR-015 no policy in that status says no case matches', async () => {
      await render('harbour', undefined, 'ACTIVE');

      expect(root().querySelector('[data-testid="no-match"]')?.textContent?.trim()).toBe(
        NO_CASE_MATCHES,
      );
    });
  });

  it('011:FR-009 a refusal shows the server message', async () => {
    api.result = throwError(
      () =>
        new HttpErrorResponse({
          status: 400,
          error: {
            status: 400,
            errors: [
              {
                code: 'SEARCH_PAGE_INVALID',
                field: 'page',
                message: 'The page must be 1 or more and the page size from 1 to 100.',
              },
            ],
          },
        }),
    );

    await render();

    expect(root().querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      'The page must be 1 or more and the page size from 1 to 100.',
    );
  });

  it('011:FR-008 when the server cannot be reached, says the search could not be run', async () => {
    api.result = throwError(() => new HttpErrorResponse({ status: 0 }));

    await render();

    expect(root().querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      clientErrorMessage('CASE_SEARCH_FAILED'),
    );
  });
});

describe('011:FR-008 the case search route', () => {
  async function landOn(): Promise<unknown> {
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes, withComponentInputBinding()),
        { provide: CaseApi, useClass: FakeCaseApi },
        { provide: QuoteApi, useValue: { getOptions: () => of() } },
      ],
    });
    const harness = await RouterTestingHarness.create();
    return harness.navigateByUrl('/cases?q=harbour');
  }

  it('011:FR-008 /cases opens the case search', async () => {
    expect(await landOn()).toBeInstanceOf(CaseSearch);
  });
});
