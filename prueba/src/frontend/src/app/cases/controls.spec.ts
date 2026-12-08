import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { DateAdapter } from '@angular/material/core';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { Observable, of, throwError } from 'rxjs';
import { AgentName } from '../core/agent-name';
import { Policy, Quote, QuoteOptions, QuoteSearchPage } from '../core/api/api-models';
import { AppHeader } from '../core/app-header';
import { BusinessDateAdapter } from '../core/business-date-adapter';
import { PolicyApi } from '../policies/policy-api';
import { QuoteApi } from '../quotes/quote-api';
import { CaseApi, CaseData } from './case-api';
import { CasePage } from './case-page';
import { CaseSearch } from './case-search';

const options = {
  today: '2026-12-07',
  businessTypes: [{ code: 'RESTAURANT', name: 'Restaurant', ratePerThousand: 3.4 }],
  rating: { largeValueThreshold: 500000, largeValueLoadingPercent: 10, minimumPremium: 150 },
  reviewThreshold: 1000000,
} as QuoteOptions;

const breakdown = {
  basePremium: 4080,
  largeValueLoading: 408,
  minimumAdjustment: 0,
  annualPremium: 4488,
};

const quote: Quote = {
  reference: 'Q-000028',
  businessName: 'Harbour Kitchen',
  businessType: 'RESTAURANT',
  insuredValue: 1200000,
  startDate: '2027-01-20',
  termEndDate: '2028-01-19',
  breakdown,
  createdOn: '2026-12-07',
  validUntil: '2027-01-06',
  review: {
    needed: true,
    threshold: 1000000,
    decision: null,
    reviewerName: null,
    reviewedOn: null,
    reason: null,
  },
};

const approved: Quote = {
  ...quote,
  review: { ...quote.review, decision: 'APPROVED', reviewerName: 'Ana', reviewedOn: '2026-12-08' },
};

const declined: Quote = {
  ...quote,
  review: { ...quote.review, decision: 'DECLINED', reviewerName: 'Ana', reason: 'Too large' },
};

const policy: Policy = {
  policyNumber: 'P-000010',
  quoteReference: 'Q-000028',
  businessName: 'Harbour Kitchen',
  businessType: 'RESTAURANT',
  insuredValue: 1200000,
  startDate: '2027-01-20',
  termEndDate: '2028-01-19',
  status: 'ACTIVE',
  premiumInForce: 4488,
  issuedOn: '2026-12-09',
  versions: [{ number: 1, effectiveDate: '2027-01-20', insuredValue: 1200000, breakdown }],
  movements: [],
};

function data(q: Quote, issued: Policy | null = null): CaseData {
  return {
    quoteToIssue: {
      quote: q,
      status: issued ? 'ISSUED' : 'VALID',
      policyNumber: issued?.policyNumber ?? null,
      blockedBy: null,
    },
    policy: issued,
  };
}

class FakeCaseApi {
  result: Observable<CaseData> = of(data(quote));
  searchResult: Observable<QuoteSearchPage> = of({
    items: [
      {
        reference: 'Q-000028',
        businessName: 'Harbour Kitchen',
        createdOn: '2026-12-07',
        annualPremium: 4488,
        reviewNeeded: true,
        reviewDecision: null,
        issueStatus: 'VALID',
        policyNumber: null,
      },
    ],
    page: 2,
    pageSize: 20,
    totalItems: 50,
    totalPages: 3,
  });

  loadCase(): Observable<CaseData> {
    return this.result;
  }

  searchQuotes(): Observable<QuoteSearchPage> {
    return this.searchResult;
  }
}

/**
 * Every button of a kept page is one of the three kinds of research R-5: main
 * (`mat-flat-button`), other (`mat-stroked-button`) or destructive (`mat-stroked-button` with
 * `danger`). The date picker's own toggle is Material's and is not counted.
 */
function buttonKinds(root: HTMLElement): string[] {
  return Array.from(root.querySelectorAll('button, a.mat-mdc-button-base'))
    .filter((element) => element.closest('mat-datepicker-toggle') === null)
    .map((element) => {
      if (element.hasAttribute('mat-flat-button')) {
        return 'main';
      }
      if (element.hasAttribute('mat-stroked-button')) {
        return element.classList.contains('danger') ? 'destructive' : 'other';
      }
      return `not one of the three: ${element.outerHTML.slice(0, 80)}`;
    });
}

describe('011:FR-011 011:US4-AS1 one set of controls on the kept pages (research R-5)', () => {
  let api: FakeCaseApi;

  beforeEach(() => {
    localStorage.clear();
    api = new FakeCaseApi();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: CaseApi, useValue: api },
        { provide: QuoteApi, useValue: { getOptions: () => of(options) } },
        {
          provide: PolicyApi,
          useValue: { getPolicyOptions: () => of({ agentNameMaxLength: 100 }) },
        },
      ],
    });
    TestBed.inject(AgentName).set('Luis Perez');
  });

  afterEach(() => TestBed.inject(AgentName).clear());

  async function casePage(result: Observable<CaseData>): Promise<ComponentFixture<CasePage>> {
    api.result = result;
    const fixture = TestBed.createComponent(CasePage);
    fixture.componentRef.setInput('reference', 'Q-000028');
    await fixture.whenStable();
    return fixture;
  }

  async function click(fixture: ComponentFixture<unknown>, testId: string): Promise<void> {
    (fixture.nativeElement as HTMLElement)
      .querySelector<HTMLButtonElement>(`[data-testid="${testId}"]`)!
      .click();
    await fixture.whenStable();
  }

  function expectOnlyTheThreeKinds(fixture: ComponentFixture<unknown>): void {
    const kinds = buttonKinds(fixture.nativeElement as HTMLElement);
    expect(kinds.length).toBeGreaterThan(0);
    for (const kind of kinds) {
      expect(['main', 'other', 'destructive']).toContain(kind);
    }
  }

  it('011:FR-011 011:SC-004 the case at Review, with the decline step open', async () => {
    const fixture = await casePage(of(data(quote)));
    expectOnlyTheThreeKinds(fixture);

    await click(fixture, 'decline');

    expect(buttonKinds(fixture.nativeElement)).toContain('destructive');
    expectOnlyTheThreeKinds(fixture);
  });

  it('011:FR-011 the case ready to issue, stopped, and not found', async () => {
    expectOnlyTheThreeKinds(await casePage(of(data(approved))));
    expectOnlyTheThreeKinds(await casePage(of(data(declined))));
    expectOnlyTheThreeKinds(
      await casePage(throwError(() => new HttpErrorResponse({ status: 404 }))),
    );
  });

  it('011:FR-011 011:US4-AS2 the change forms: their buttons, and dates in a Material picker typed day/month/year', async () => {
    for (const [start, form] of [
      ['start-endorse', 'app-case-endorse'],
      ['start-cancel', 'app-case-cancel'],
    ]) {
      const fixture = await casePage(of(data(approved, policy)));
      expectOnlyTheThreeKinds(fixture);

      await click(fixture, start);

      expectOnlyTheThreeKinds(fixture);
      const root = fixture.nativeElement as HTMLElement;
      expect(root.querySelector('input[type="date"]')).toBeNull();
      const date = root.querySelector('input[name="effectiveDate"]')!;
      expect(date.classList).toContain('mat-datepicker-input');
      expect(date.closest('mat-form-field')?.classList).toContain(
        'mat-form-field-appearance-outline',
      );
      const adapter = fixture.debugElement.query(By.css(form)).injector.get(DateAdapter);
      expect(adapter).toBeInstanceOf(BusinessDateAdapter);
    }
  });

  it('011:FR-011 the case search with its pages', async () => {
    const fixture = TestBed.createComponent(CaseSearch);
    fixture.componentRef.setInput('q', 'harbour');
    await fixture.whenStable();

    expectOnlyTheThreeKinds(fixture);
  });

  it('011:FR-011 the header, the agent name shown and being changed', async () => {
    const fixture = TestBed.createComponent(AppHeader);
    await fixture.whenStable();
    expectOnlyTheThreeKinds(fixture);

    const change = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('button'),
    ).find((b) => b.textContent?.trim() === 'Change')!;
    change.click();
    await fixture.whenStable();

    expectOnlyTheThreeKinds(fixture);
  });
});
