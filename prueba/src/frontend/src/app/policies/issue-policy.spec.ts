import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable, Subject, of, throwError } from 'rxjs';
import { IssuePolicyRequest, Policy } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { AgentName } from '../core/agent-name';
import { IssuePolicy } from './issue-policy';
import { PolicyApi } from './policy-api';

/** 003 contracts/openapi.yaml issuePolicy example (US1-AS1, US1-AS2). */
const policy: Policy = {
  policyNumber: 'P-000001',
  quoteReference: 'Q-000001',
  businessName: 'Corner Books',
  businessType: 'RETAIL_SHOP',
  insuredValue: 200000,
  startDate: '2027-01-15',
  termEndDate: '2028-01-14',
  status: 'ACTIVE',
  premiumInForce: 420,
  issuedOn: '2026-12-10',
  versions: [
    {
      number: 1,
      effectiveDate: '2027-01-15',
      insuredValue: 200000,
      breakdown: {
        basePremium: 420,
        largeValueLoading: 0,
        minimumAdjustment: 0,
        annualPremium: 420,
      },
    },
  ],
  movements: [
    {
      type: 'ISSUE',
      effectiveDate: '2027-01-15',
      amount: 420,
      recordedBy: 'Ana Garcia',
      recordedAt: '2026-12-10T09:00:00+00:00',
      recordedOn: '2026-12-10',
      reason: 'Issued from quote Q-000001',
    },
  ],
};

class FakePolicyApi {
  issued: IssuePolicyRequest[] = [];
  issueResult: Observable<Policy> = of(policy);

  issuePolicy(request: IssuePolicyRequest): Observable<Policy> {
    this.issued.push(request);
    return this.issueResult;
  }
}

describe('003:US1-AS5 IssuePolicy, the Issue policy action', () => {
  let fixture: ComponentFixture<IssuePolicy>;
  let api: FakePolicyApi;

  beforeEach(async () => {
    localStorage.clear();
    api = new FakePolicyApi();
    await TestBed.configureTestingModule({
      imports: [IssuePolicy],
      providers: [{ provide: PolicyApi, useValue: api }],
    }).compileComponents();
  });

  afterEach(() => localStorage.clear());

  async function render(): Promise<void> {
    fixture = TestBed.createComponent(IssuePolicy);
    fixture.componentRef.setInput('quoteReference', 'Q-000001');
    await fixture.whenStable();
  }

  function root(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  function issueButton(): HTMLButtonElement | null {
    return root().querySelector<HTMLButtonElement>('button[data-testid="issue-policy"]');
  }

  function text(testId: string): string | undefined {
    return root()
      .querySelector(`[data-testid="${testId}"]`)
      ?.textContent?.replace(/\s+/g, ' ')
      .trim();
  }

  function alerts(): string[] {
    return Array.from(root().querySelectorAll('[role="alert"] li, p[role="alert"]')).map(
      (element) => element.textContent?.trim() ?? '',
    );
  }

  async function clickIssue(): Promise<void> {
    issueButton()!.click();
    await fixture.whenStable();
  }

  it('003:US1-AS5 003:US1-AS1 003:US1-AS2 posts the reference and the name, then shows the issued policy', async () => {
    TestBed.inject(AgentName).set('Ana Garcia');
    await render();
    expect(issueButton()?.textContent?.trim()).toBe('Issue policy');

    await clickIssue();

    expect(api.issued).toEqual([{ quoteReference: 'Q-000001', agentName: 'Ana Garcia' }]);
    expect(issueButton()).toBeNull();
    expect(text('policy-number')).toBe('P-000001');
    expect(text('policy-status')).toBe('Active');
    expect(text('policy-term')).toBe('15 Jan 2027 to 14 Jan 2028');
    expect(text('premium-in-force')).toBe('€420.00');
    expect(text('movement-type')).toBe('Issue');
    expect(text('movement-effective')).toBe('15 Jan 2027');
    expect(text('movement-amount')).toBe('€420.00');
    expect(text('movement-recorded')).toBe('Recorded by Ana Garcia on 10 Dec 2026');
    expect(text('movement-reason')).toBe('Issued from quote Q-000001');
  });

  it('003:US2-AS6 without a name asks for it and posts nothing', async () => {
    await render();

    await clickIssue();

    expect(api.issued).toEqual([]);
    expect(alerts()).toEqual([clientErrorMessage('AGENT_NAME_REQUIRED')]);
  });

  it('003:US2-AS6 the name alert goes as soon as the agent saves a name', async () => {
    await render();
    await clickIssue();

    TestBed.inject(AgentName).set('Ana');
    await fixture.whenStable();

    expect(alerts()).toEqual([]);
  });

  it('003:US1-AS1 announces the issued policy to assistive technology', async () => {
    TestBed.inject(AgentName).set('Ana Garcia');
    await render();

    await clickIssue();

    expect(root().querySelector('[role="status"]')?.textContent).toContain('P-000001');
  });

  it('003:US2-AS7 003:EC-003 a server Problem shows the server message', async () => {
    TestBed.inject(AgentName).set('Ana Garcia');
    api.issueResult = throwError(
      () =>
        new HttpErrorResponse({
          status: 409,
          error: {
            type: 'https://northgate.example/problems/quote-already-issued',
            title: 'The quote has already been issued.',
            status: 409,
            errors: [
              {
                code: 'QUOTE_ALREADY_ISSUED',
                field: 'quoteReference',
                message: 'Quote Q-000001 has already been issued as policy P-000001.',
              },
            ],
          },
        }),
    );
    await render();

    await clickIssue();

    expect(alerts()).toEqual(['Quote Q-000001 has already been issued as policy P-000001.']);
    expect(text('policy-number')).toBeUndefined();
    expect(issueButton()?.disabled).toBe(false);
  });

  it('003:US2-AS7 a failure that is not a Problem shows POLICY_ISSUE_FAILED', async () => {
    TestBed.inject(AgentName).set('Ana Garcia');
    api.issueResult = throwError(() => new HttpErrorResponse({ status: 0 }));
    await render();

    await clickIssue();

    expect(alerts()).toEqual([clientErrorMessage('POLICY_ISSUE_FAILED')]);
  });

  it('003:EC-003 while busy the button is disabled, so a double click sends one request', async () => {
    TestBed.inject(AgentName).set('Ana Garcia');
    const pending = new Subject<Policy>();
    api.issueResult = pending;
    await render();

    issueButton()!.click();
    issueButton()!.click();
    await fixture.whenStable();

    expect(api.issued.length).toBe(1);
    expect(issueButton()?.disabled).toBe(true);

    pending.next(policy);
    pending.complete();
    await fixture.whenStable();
    expect(text('policy-number')).toBe('P-000001');
  });

  describe('003:US2-AS7 refusals show the server message and issue nothing', () => {
    function refuse(
      status: number,
      ...errors: { code: string; field: string | null; message: string }[]
    ): void {
      api.issueResult = throwError(
        () =>
          new HttpErrorResponse({
            status,
            error: { type: 'about:blank', title: 'Refused', status, errors },
          }),
      );
    }

    beforeEach(() => TestBed.inject(AgentName).set('Ana Garcia'));

    it('003:US2-AS2 a 409 names the policy the quote was issued as', async () => {
      refuse(409, {
        code: 'QUOTE_ALREADY_ISSUED',
        field: 'quoteReference',
        message: 'Quote Q-000001 has already been issued as policy P-000007.',
      });
      await render();

      await clickIssue();

      expect(alerts()).toEqual(['Quote Q-000001 has already been issued as policy P-000007.']);
      expect(text('policy-number')).toBeUndefined();
    });

    it('003:US2-AS1 a 422 for an expired quote shows the date it expired', async () => {
      refuse(422, {
        code: 'QUOTE_EXPIRED',
        field: 'quoteReference',
        message: 'Quote Q-000001 expired on 2027-01-04. Create a new quote.',
      });
      await render();

      await clickIssue();

      expect(alerts()).toEqual(['Quote Q-000001 expired on 2027-01-04. Create a new quote.']);
      expect(text('policy-number')).toBeUndefined();
    });

    it('003:US2-AS5 a 422 for a start date that has passed says so', async () => {
      refuse(422, {
        code: 'QUOTE_START_DATE_PASSED',
        field: 'quoteReference',
        message: 'The start date of quote Q-000001, 2026-12-05, has passed. Create a new quote.',
      });
      await render();

      await clickIssue();

      expect(alerts()).toEqual([
        'The start date of quote Q-000001, 2026-12-05, has passed. Create a new quote.',
      ]);
    });

    it('003:US2-AS3 a 422 for an unknown quote shows the server message', async () => {
      refuse(422, {
        code: 'QUOTE_NOT_FOUND',
        field: 'quoteReference',
        message: 'No quote has this reference.',
      });
      await render();

      await clickIssue();

      expect(alerts()).toEqual(['No quote has this reference.']);
    });

    it('003:US2-AS7 003:EC-012 a 400 puts the name error on the name field and the quote error above the action', async () => {
      refuse(
        400,
        {
          code: 'AGENT_NAME_TOO_LONG',
          field: 'agentName',
          message: 'Your name must be 100 characters or fewer.',
        },
        {
          code: 'QUOTE_EXPIRED',
          field: 'quoteReference',
          message: 'Quote Q-000001 expired on 2027-01-04. Create a new quote.',
        },
      );
      await render();

      await clickIssue();

      expect(TestBed.inject(AgentName).problem()).toBe(
        'Your name must be 100 characters or fewer.',
      );
      expect(alerts()).toEqual(['Quote Q-000001 expired on 2027-01-04. Create a new quote.']);
      const alert = root().querySelector('[role="alert"]')!;
      expect(
        alert.compareDocumentPosition(issueButton()!) & Node.DOCUMENT_POSITION_FOLLOWING,
      ).toBeTruthy();
      expect(text('policy-number')).toBeUndefined();
    });

    it('010:FR-005 010:EC-001 every message shows, in server order, the first name message on the name field', async () => {
      refuse(
        400,
        { code: 'QUOTE_REFERENCE_REQUIRED', field: 'quoteReference', message: 'm1' },
        { code: 'AGENT_NAME_REQUIRED', field: 'agentName', message: 'name 1' },
        { code: 'REQUEST_MALFORMED', field: null, message: 'm2' },
        { code: 'AGENT_NAME_TOO_LONG', field: 'agentName', message: 'name 2' },
      );
      await render();

      await clickIssue();

      expect(TestBed.inject(AgentName).problem()).toBe('name 1');
      expect(alerts()).toEqual(['m1', 'm2', 'name 2']);
    });
  });
});
