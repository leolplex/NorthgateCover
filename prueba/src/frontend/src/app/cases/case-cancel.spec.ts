import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable, of, throwError } from 'rxjs';
import { AgentName } from '../core/agent-name';
import { CancelPolicyRequest, Policy } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { PolicyApi } from '../policies/policy-api';
import { CaseCancel } from './case-cancel';

const breakdown = {
  basePremium: 4080,
  largeValueLoading: 408,
  minimumAdjustment: 0,
  annualPremium: 4488,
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

class FakePolicyApi {
  cancellations: { policyNumber: string; request: CancelPolicyRequest }[] = [];
  result: Observable<Policy> = of({ ...policy, status: 'CANCELLED' });

  cancelPolicy(policyNumber: string, request: CancelPolicyRequest): Observable<Policy> {
    this.cancellations.push({ policyNumber, request });
    return this.result;
  }
}

describe('011:FR-005 CaseCancel, cancelling from the case', () => {
  let fixture: ComponentFixture<CaseCancel>;
  let api: FakePolicyApi;
  let cancelled: Policy[];
  let closed: number;
  let refused: string[][];

  beforeEach(async () => {
    localStorage.clear();
    api = new FakePolicyApi();
    TestBed.configureTestingModule({ providers: [{ provide: PolicyApi, useValue: api }] });
    TestBed.inject(AgentName).set('Luis Perez');
    fixture = TestBed.createComponent(CaseCancel);
    fixture.componentRef.setInput('policy', policy);
    fixture.componentRef.setInput('today', '2026-12-07');
    cancelled = [];
    closed = 0;
    fixture.componentInstance.cancelled.subscribe((p) => cancelled.push(p));
    refused = [];
    fixture.componentInstance.closed.subscribe(() => closed++);
    fixture.componentInstance.refused.subscribe((m) => refused.push(m));
    await fixture.whenStable();
  });

  afterEach(() => TestBed.inject(AgentName).clear());

  function root(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  function text(selector: string): string | undefined {
    return root().querySelector(selector)?.textContent?.replace(/\s+/g, ' ').trim();
  }

  async function type(selector: string, value: string): Promise<void> {
    const field = root().querySelector<HTMLInputElement | HTMLTextAreaElement>(selector)!;
    field.value = value;
    field.dispatchEvent(new Event('input'));
    field.dispatchEvent(new Event('change'));
    await fixture.whenStable();
  }

  async function submit(): Promise<void> {
    root().querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
  }

  it('011:FR-005 011:US2-AS4 shows the current insured value and the dates it may take effect', () => {
    const date = root().querySelector<HTMLInputElement>('input[name="effectiveDate"]')!;

    expect(text('[data-testid="now-insured"]')).toBe('Now insured for €1,200,000.00');
    expect(text('[data-testid="allowed-dates"]')).toBe(
      'Takes effect between 20 Jan 2027 and 19 Jan 2028',
    );
    expect(date.getAttribute('min')).toBe('2027-01-20');
    expect(date.getAttribute('max')).toBe('2028-01-19');
  });

  it('011:US2-AS4 Cancel policy is the destructive action', () => {
    const button = root().querySelector('button[type="submit"]')!;

    expect(button.textContent?.trim()).toBe('Cancel policy');
    expect(button.classList).toContain('danger');
  });

  it('011:FR-014 011:US2-AS4 Cancel policy posts the 005 body and passes on the cancelled policy', async () => {
    await type('input[name="effectiveDate"]', '01/03/2027');
    await type('textarea[name="reason"]', 'Business closed');

    await submit();

    expect(api.cancellations).toEqual([
      {
        policyNumber: 'P-000010',
        request: {
          effectiveDate: '2027-03-01',
          agentName: 'Luis Perez',
          reason: 'Business closed',
        },
      },
    ]);
    expect(cancelled.map((p) => p.status)).toEqual(['CANCELLED']);
  });

  it('011:FR-014 an empty date is sent as nothing and the reason as typed, as in 005', async () => {
    await submit();

    expect(api.cancellations[0].request).toEqual({
      effectiveDate: null,
      agentName: 'Luis Perez',
      reason: '',
    });
  });

  it('011:US2-AS6 a refusal shows each message on its field and the rest above the form', async () => {
    api.result = throwError(
      () =>
        new HttpErrorResponse({
          status: 400,
          error: {
            status: 400,
            errors: [
              {
                code: 'EFFECTIVE_DATE_REQUIRED',
                field: 'effectiveDate',
                message: 'Enter the effective date.',
              },
              {
                code: 'CANCELLATION_REASON_REQUIRED',
                field: 'reason',
                message: 'Enter why the policy is cancelled.',
              },
              {
                code: 'POLICY_NOT_ACTIVE',
                field: null,
                message: 'Policy P-000010 is not active and cannot be changed.',
              },
            ],
          },
        }),
    );

    await submit();

    expect(text('[data-testid="effectiveDate-error"]')).toBe('Enter the effective date.');
    expect(text('[data-testid="reason-error"]')).toBe('Enter why the policy is cancelled.');
    expect(text('[data-testid="cancel-errors"]')).toBe(
      'Policy P-000010 is not active and cannot be changed.',
    );
    expect(cancelled).toEqual([]);
  });

  it('011:US2-AS6 with no readable answer, says the cancellation failed', async () => {
    api.result = throwError(() => new HttpErrorResponse({ status: 0 }));

    await submit();

    expect(text('[data-testid="cancel-errors"]')).toBe(clientErrorMessage('CANCELLATION_FAILED'));
  });

  it('011:EC-006 without an agent name nothing is sent and the name is asked for', async () => {
    TestBed.inject(AgentName).clear();

    await submit();

    expect(api.cancellations).toEqual([]);
    expect(text('[data-testid="cancel-errors"]')).toBe(clientErrorMessage('AGENT_NAME_REQUIRED'));
  });

  it('011:EC-003 a refusal about the policy itself goes to the case, not the form', async () => {
    api.result = throwError(
      () =>
        new HttpErrorResponse({
          status: 409,
          error: {
            status: 409,
            errors: [
              {
                code: 'POLICY_CHANGED_CONCURRENTLY',
                field: null,
                message: 'The policy was changed by someone else. Reload and try again.',
              },
            ],
          },
        }),
    );

    await submit();

    expect(refused).toEqual([['The policy was changed by someone else. Reload and try again.']]);
    expect(text('[data-testid="cancel-errors"]')).toBeUndefined();
  });

  it('011:FR-005 Back closes the form without sending', async () => {
    root().querySelector<HTMLButtonElement>('[data-testid="cancel-back"]')!.click();
    await fixture.whenStable();

    expect(closed).toBe(1);
    expect(api.cancellations).toEqual([]);
  });
});
