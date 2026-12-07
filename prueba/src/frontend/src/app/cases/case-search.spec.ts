import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Observable, of, throwError } from 'rxjs';
import { QuoteSearchItem, QuoteSearchPage } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { routes } from '../app.routes';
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

describe('011:US3-AS2 CaseSearch, the cases matching a search', () => {
  let fixture: ComponentFixture<CaseSearch>;
  let api: FakeCaseApi;

  beforeEach(() => {
    api = new FakeCaseApi();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: CaseApi, useValue: api }],
    });
  });

  async function render(q = 'harbour', pageNumber?: string): Promise<void> {
    fixture = TestBed.createComponent(CaseSearch);
    fixture.componentRef.setInput('q', q);
    if (pageNumber !== undefined) {
      fixture.componentRef.setInput('page', pageNumber);
    }
    await fixture.whenStable();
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
