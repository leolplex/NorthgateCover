import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { provideRouter, withComponentInputBinding } from '@angular/router';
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

  /** Each status chip: its text, its link, whether it is the chosen one, and its button kind. */
  function chips(): { text: string; href: string | null; chosen: boolean; main: boolean }[] {
    return Array.from(root().querySelectorAll('nav[aria-label="Status"] a')).map((a) => ({
      text: a.textContent?.trim() ?? '',
      href: a.getAttribute('href'),
      chosen: a.getAttribute('aria-current') === 'true',
      main: a.hasAttribute('mat-flat-button'),
    }));
  }

  function root(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  function rows(): string[] {
    return Array.from(root().querySelectorAll('.results li')).map((li) =>
      Array.from(li.querySelectorAll('.business, .refs, .term, .premium, .stands'))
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

  it('011:US3-AS2 with search text it is still Cases, saying what it matches, with one search box: the header one', async () => {
    await render('harbour');

    expect(root().querySelector('h1')?.textContent?.trim()).toBe('Cases');
    expect(
      root().querySelector('[data-testid="matching"]')?.textContent?.replace(/\s+/g, ' ').trim(),
    ).toBe('Matching “harbour” · clear search');
    expect(root().querySelector('app-case-search-box')).toBeNull();
  });

  it('011:US3-AS2 clear search lists every case again, keeping the status', async () => {
    await render('harbour');
    expect(root().querySelector('[data-testid="clear-search"]')?.getAttribute('href')).toBe(
      '/cases',
    );

    await render('harbour', undefined, 'ACTIVE');
    expect(root().querySelector('[data-testid="clear-search"]')?.getAttribute('href')).toBe(
      '/cases?status=ACTIVE',
    );
  });

  it('011:FR-008 with no search text there is nothing to clear', async () => {
    await render('');

    expect(root().querySelector('[data-testid="matching"]')).toBeNull();
  });

  it('011:US3-AS3 no match says so and keeps the search text', async () => {
    await render('nothing like this');

    expect(root().querySelector('[data-testid="no-match"]')?.textContent?.trim()).toBe(
      NO_CASE_MATCHES,
    );
    expect(root().querySelector('[data-testid="matching"]')?.textContent).toContain(
      '“nothing like this”',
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

  describe('011:FR-015 007:FR-007 the status chips', () => {
    it('011:FR-015 offers every case or the policies of one status as chips, every case by default', async () => {
      await render();

      expect(chips()).toEqual([
        { text: 'All cases', href: '/cases?q=harbour', chosen: true, main: true },
        { text: 'Active', href: '/cases?q=harbour&status=ACTIVE', chosen: false, main: false },
        {
          text: 'Cancelled',
          href: '/cases?q=harbour&status=CANCELLED',
          chosen: false,
          main: false,
        },
        { text: 'Expired', href: '/cases?q=harbour&status=EXPIRED', chosen: false, main: false },
      ]);
      expect(root().querySelector('nav[aria-label="Status"] a[aria-current] svg')).not.toBeNull();
      expect(policies.searched).toEqual([]);
    });

    it('011:FR-015 a chip starts again from page 1, keeping the text; with no text it sends none', async () => {
      await render('harbour', '3', 'ACTIVE');
      expect(chips().map((chip) => [chip.href, chip.chosen])).toEqual([
        ['/cases?q=harbour', false],
        ['/cases?q=harbour&status=ACTIVE', true],
        ['/cases?q=harbour&status=CANCELLED', false],
        ['/cases?q=harbour&status=EXPIRED', false],
      ]);

      await render('');
      expect(chips()[1].href).toBe('/cases?status=ACTIVE');
    });

    it('011:FR-015 007:FR-007 a status lists its policies with the text and the page, each opening its case', async () => {
      policies.result = of({
        items: [
          policy({
            policyNumber: 'P-000012',
            businessName: 'Harbour Books',
            status: 'CANCELLED',
            premiumInForce: 0,
          }),
          policy({ status: 'CANCELLED', premiumInForce: 0 }),
        ],
        page: 2,
        pageSize: 20,
        totalItems: 45,
        totalPages: 3,
      });

      await render('harbour', '2', 'CANCELLED');

      expect(policies.searched).toEqual([{ q: 'harbour', status: 'CANCELLED', page: 2 }]);
      expect(api.searched).toEqual([]);
      expect(rows()).toEqual([
        'Harbour Books | P-000012 | 20 Jan 2027 – 19 Jan 2028 | €0.00 | Cancelled',
        'Harbour Kitchen | P-000010 | 20 Jan 2027 – 19 Jan 2028 | €0.00 | Cancelled',
      ]);
      expect(
        Array.from(root().querySelectorAll('.results a')).map((a) => a.getAttribute('href')),
      ).toEqual(['/cases/P-000012', '/cases/P-000010']);
      expect(root().querySelector('a[data-testid="next"]')?.getAttribute('href')).toBe(
        '/cases?q=harbour&page=3&status=CANCELLED',
      );
    });

    it('011:FR-015 policy rows have column headings for term and premium in force', async () => {
      policies.result = of({
        items: [policy({})],
        page: 1,
        pageSize: 20,
        totalItems: 1,
        totalPages: 1,
      });

      await render('', undefined, 'ACTIVE');

      expect(
        Array.from(root().querySelectorAll('.columns span')).map((span) =>
          span.textContent?.trim(),
        ),
      ).toEqual(['Business · policy', 'Term', 'Premium in force', 'Status']);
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
        'Harbour Kitchen | P-000010 | 20 Jan 2027 – 19 Jan 2028 | €4,488.00 | Active',
        'Harbour Kitchen | P-000011 | 20 Jan 2027 – 19 Jan 2028 | €4,488.00 | Expired',
      ]);
      // In force reads as good news, ended as stopped (design B).
      expect(
        Array.from(root().querySelectorAll('.results .stands')).map((pill) =>
          ['ok', 'stopped'].filter((tone) => pill.classList.contains(tone)),
        ),
      ).toEqual([['ok'], ['stopped']]);
    });

    it('011:FR-015 quote rows keep no column headings', async () => {
      api.result = of(page([item({})]));

      await render();

      expect(root().querySelector('.columns')).toBeNull();
    });

    it('011:FR-015 a status no policy can have lists every case', async () => {
      await render('harbour', undefined, 'LAPSED');

      expect(api.searched).toEqual([{ q: 'harbour', page: 1 }]);
      expect(policies.searched).toEqual([]);
      expect(chips()[0].chosen).toBe(true);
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
