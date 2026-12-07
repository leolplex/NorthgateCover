import { TestBed } from '@angular/core/testing';
import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Observable, of, throwError } from 'rxjs';
import { App } from './app';
import { routes } from './app.routes';
import { CaseApi } from './cases/case-api';
import { CasePage } from './cases/case-page';
import { CaseSearch } from './cases/case-search';
import { Policy, QuoteSearchPage } from './core/api/api-models';
import { APP_FEATURES } from './core/features';
import { PolicyApi } from './policies/policy-api';
import { QuoteApi } from './quotes/quote-api';

describe('App, with the case view off', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: APP_FEATURES, useValue: { caseView: false } },
      ],
    }).compileComponents();
  });

  it('FR-001 US1 renders a banner with Northgate Cover and the Quotes section, and the page in main', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const root = fixture.nativeElement as HTMLElement;

    // A header outside main, article, aside, nav and section is the page's banner landmark.
    const banner = root.querySelector('header');
    expect(banner?.closest('main, article, aside, nav, section')).toBeNull();
    expect(banner?.textContent).toContain('Northgate Cover');
    expect(banner?.textContent).toContain('Quotes');
    expect(root.querySelector('main router-outlet')).not.toBeNull();
  });

  it('003:FR-010 shows the agent name field in the banner', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const root = fixture.nativeElement as HTMLElement;

    expect(root.querySelector('header app-agent-name-field')).not.toBeNull();
  });

  it('003:US3 004:FR-007 005:FR-007 006:FR-004 007:FR-007 the banner links to every page', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const links = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('header nav a'),
    ).map((link) => [link.textContent?.trim(), link.getAttribute('href')]);

    expect(links).toEqual([
      ['New quote', '/'],
      ['Find quote', '/quotes/find'],
      ['Endorse policy', '/policies/endorse'],
      ['Cancel policy', '/policies/cancel'],
      ['Policy history', '/policies/history'],
      ['Search policies', '/policies/search'],
    ]);
  });
});

describe('011:FR-013 011:EC-004 the old page addresses lead to the case or the search', () => {
  const emptyPage: QuoteSearchPage = {
    items: [],
    page: 1,
    pageSize: 20,
    totalItems: 0,
    totalPages: 0,
  };

  class FakePolicyApi {
    policyResult: Observable<Policy> = of({ quoteReference: 'Q-000028' } as Policy);
    getPolicy(): Observable<Policy> {
      return this.policyResult;
    }
    getQuoteToIssue() {
      return of();
    }
  }

  let policies: FakePolicyApi;

  async function land(url: string): Promise<{ page: unknown; url: string }> {
    policies = policies ?? new FakePolicyApi();
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes, withComponentInputBinding()),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: PolicyApi, useValue: policies },
        { provide: CaseApi, useValue: { loadCase: () => of(), searchQuotes: () => of(emptyPage) } },
        { provide: QuoteApi, useValue: { getOptions: () => of() } },
      ],
    });
    const harness = await RouterTestingHarness.create();
    const page = await harness.navigateByUrl(url);
    return { page, url: TestBed.inject(Router).url };
  }

  beforeEach(() => {
    policies = new FakePolicyApi();
  });

  it('011:EC-004 Find quote with a reference opens that case', async () => {
    const landed = await land('/quotes/find?reference=Q-000028');

    expect(landed.url).toBe('/cases/Q-000028');
    expect(landed.page).toBeInstanceOf(CasePage);
  });

  it('011:EC-004 Find quote without one opens the search', async () => {
    const landed = await land('/quotes/find');

    expect(landed.url).toBe('/cases');
    expect(landed.page).toBeInstanceOf(CaseSearch);
  });

  it('011:EC-004 Policy history with a number opens the case of its quote', async () => {
    expect((await land('/policies/history?number=P-000010')).url).toBe('/cases/Q-000028');
  });

  it('011:EC-004 Policy history without a number, or with one no policy has, opens the search', async () => {
    expect((await land('/policies/history')).url).toBe('/cases');

    TestBed.resetTestingModule();
    policies.policyResult = throwError(() => new HttpErrorResponse({ status: 404 }));
    expect((await land('/policies/history?number=P-999999')).url).toBe('/cases');
  });

  it('011:EC-004 Endorse and Cancel open the search, as the action needs a case first', async () => {
    expect((await land('/policies/endorse')).url).toBe('/cases');

    TestBed.resetTestingModule();
    expect((await land('/policies/cancel')).url).toBe('/cases');
  });

  it('011:EC-004 Search policies keeps its text in the case search', async () => {
    const landed = await land('/policies/search?q=harbour');

    expect(landed.url).toBe('/cases?q=harbour');
    expect(landed.page).toBeInstanceOf(CaseSearch);
  });
});
