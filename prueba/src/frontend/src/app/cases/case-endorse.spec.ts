import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable, of, throwError } from 'rxjs';
import { AgentName } from '../core/agent-name';
import { EndorsePolicyRequest, Policy } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { PolicyApi } from '../policies/policy-api';
import { CaseEndorse } from './case-endorse';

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
  endorsements: { policyNumber: string; request: EndorsePolicyRequest }[] = [];
  result: Observable<Policy> = of({ ...policy, insuredValue: 1500000 });

  endorsePolicy(policyNumber: string, request: EndorsePolicyRequest): Observable<Policy> {
    this.endorsements.push({ policyNumber, request });
    return this.result;
  }
}

describe('011:FR-005 CaseEndorse, endorsing from the case', () => {
  let fixture: ComponentFixture<CaseEndorse>;
  let api: FakePolicyApi;
  let endorsed: Policy[];
  let closed: number;
  let refused: string[][];

  beforeEach(async () => {
    localStorage.clear();
    api = new FakePolicyApi();
    TestBed.configureTestingModule({ providers: [{ provide: PolicyApi, useValue: api }] });
    TestBed.inject(AgentName).set('Luis Perez');
    fixture = TestBed.createComponent(CaseEndorse);
    fixture.componentRef.setInput('policy', policy);
    fixture.componentRef.setInput('today', '2026-12-07');
    endorsed = [];
    closed = 0;
    fixture.componentInstance.endorsed.subscribe((p) => endorsed.push(p));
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

  function input(name: string): HTMLInputElement {
    return root().querySelector<HTMLInputElement>(`input[name="${name}"]`)!;
  }

  async function type(name: string, value: string): Promise<void> {
    const field = input(name);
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
    expect(text('[data-testid="now-insured"]')).toBe('Now insured for €1,200,000.00');
    expect(text('[data-testid="allowed-dates"]')).toBe(
      'Takes effect between 20 Jan 2027 and 19 Jan 2028',
    );
    expect(input('effectiveDate').getAttribute('min')).toBe('2027-01-20');
    expect(input('effectiveDate').getAttribute('max')).toBe('2028-01-19');
  });

  it('011:FR-014 011:US2-AS4 Endorse policy posts the 004 body and passes on the endorsed policy', async () => {
    await type('insuredValue', '1500000');
    await type('effectiveDate', '15/02/2027');

    await submit();

    expect(api.endorsements).toEqual([
      {
        policyNumber: 'P-000010',
        request: { insuredValue: 1500000, effectiveDate: '2027-02-15', agentName: 'Luis Perez' },
      },
    ]);
    expect(endorsed.map((p) => p.insuredValue)).toEqual([1500000]);
  });

  it('011:FR-014 empty fields are sent as nothing, for the server to answer as in 004', async () => {
    await submit();

    expect(api.endorsements[0].request).toEqual({
      insuredValue: null,
      effectiveDate: null,
      agentName: 'Luis Perez',
    });
  });

  it('011:US2-AS6 a refusal shows each message on its field and the rest above the form', async () => {
    api.result = throwError(
      () =>
        new HttpErrorResponse({
          status: 422,
          error: {
            status: 422,
            errors: [
              {
                code: 'ENDORSEMENT_DATE_OUT_OF_TERM',
                field: 'effectiveDate',
                message: 'The effective date must be between 2027-01-20 and 2028-01-19.',
              },
              {
                code: 'ENDORSEMENT_NO_CHANGE',
                field: 'insuredValue',
                message: 'The insured value is already 1,200,000.00.',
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
    await type('insuredValue', '1200000');

    await submit();

    expect(text('[data-testid="effectiveDate-error"]')).toBe(
      'The effective date must be between 2027-01-20 and 2028-01-19.',
    );
    expect(text('[data-testid="insuredValue-error"]')).toBe(
      'The insured value is already 1,200,000.00.',
    );
    expect(text('[data-testid="endorse-errors"]')).toBe(
      'Policy P-000010 is not active and cannot be changed.',
    );
    expect(endorsed).toEqual([]);
  });

  it('011:US2-AS6 with no readable answer, says the endorsement failed', async () => {
    api.result = throwError(() => new HttpErrorResponse({ status: 0 }));

    await submit();

    expect(text('[data-testid="endorse-errors"]')).toBe(clientErrorMessage('ENDORSEMENT_FAILED'));
  });

  it('011:EC-006 without an agent name nothing is sent and the name is asked for', async () => {
    TestBed.inject(AgentName).clear();

    await submit();

    expect(api.endorsements).toEqual([]);
    expect(text('[data-testid="endorse-errors"]')).toBe(clientErrorMessage('AGENT_NAME_REQUIRED'));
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
    expect(text('[data-testid="endorse-errors"]')).toBeUndefined();
  });

  it('011:FR-005 Back closes the form without sending', async () => {
    root().querySelector<HTMLButtonElement>('[data-testid="endorse-back"]')!.click();
    await fixture.whenStable();

    expect(closed).toBe(1);
    expect(api.endorsements).toEqual([]);
  });
});
