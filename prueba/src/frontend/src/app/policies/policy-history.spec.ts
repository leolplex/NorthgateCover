import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable, of, throwError } from 'rxjs';
import { Policy } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { PolicyApi } from './policy-api';
import { PolicyHistory } from './policy-history';

const breakdown = (annualPremium: number) => ({
  basePremium: annualPremium,
  largeValueLoading: 0,
  minimumAdjustment: 0,
  annualPremium,
});

const cancelled = {
  policyNumber: 'P-000001',
  status: 'CANCELLED',
  premiumInForce: 0,
  startDate: '2027-01-15',
  termEndDate: '2028-01-14',
  quoteReference: 'Q-000001',
  businessName: 'Corner Books',
  issuedOn: '2027-01-04',
  versions: [
    { number: 1, effectiveDate: '2027-01-15', insuredValue: 200000, breakdown: breakdown(420) },
    { number: 2, effectiveDate: '2027-07-15', insuredValue: 300000, breakdown: breakdown(630) },
  ],
  movements: [
    {
      type: 'ISSUE',
      effectiveDate: '2027-01-15',
      amount: 420,
      recordedBy: 'Ana Garcia',
      recordedAt: '2027-01-04T09:00:00Z',
      recordedOn: '2027-01-04',
      reason: 'Policy issued',
    },
    {
      type: 'ENDORSEMENT',
      effectiveDate: '2027-07-15',
      amount: 105.86,
      recordedBy: 'Ben Ruiz',
      recordedAt: '2027-07-15T08:00:00Z',
      recordedOn: '2027-07-15',
      reason: 'Insured value changed',
    },
    {
      type: 'CANCELLATION',
      effectiveDate: '2027-10-01',
      amount: -182.96,
      recordedBy: 'Ben Ruiz',
      recordedAt: '2027-07-15T08:00:00Z',
      recordedOn: '2027-07-15',
      reason: 'Policy cancelled',
    },
  ],
} as unknown as Policy;

class FakePolicyApi {
  opened: string[] = [];
  result: Observable<Policy> = of(cancelled);

  getPolicy(policyNumber: string): Observable<Policy> {
    this.opened.push(policyNumber);
    return this.result;
  }
}

describe('006:US1 006:FR-004 PolicyHistory, the Policy history page', () => {
  let fixture: ComponentFixture<PolicyHistory>;
  let api: FakePolicyApi;

  beforeEach(async () => {
    api = new FakePolicyApi();
    await TestBed.configureTestingModule({
      imports: [PolicyHistory],
      providers: [{ provide: PolicyApi, useValue: api }],
    }).compileComponents();
    fixture = TestBed.createComponent(PolicyHistory);
    await fixture.whenStable();
  });

  function root(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  function texts(testId: string): string[] {
    return [...root().querySelectorAll(`[data-testid="${testId}"]`)].map(
      (element) => element.textContent?.replace(/\s+/g, ' ').trim() ?? '',
    );
  }

  async function open(policyNumber: string): Promise<void> {
    const input = root().querySelector<HTMLInputElement>('input[name="policyNumber"]')!;
    input.value = policyNumber;
    input.dispatchEvent(new Event('input'));
    root().querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
  }

  it('006:US1-AS1 006:EC-001 009:US1-AS1 009:FR-004 opens the trimmed number and shows status, versions and movements', async () => {
    await open(' P-000001 ');

    expect(api.opened).toEqual(['P-000001']);
    expect(texts('policy-status')).toEqual(['Cancelled from 01 Oct 2027']);
    expect(texts('premium-in-force')).toEqual(['€0.00']);
    expect(texts('current-insured-value')).toEqual(['€300,000.00']);
    expect(texts('policy-term')).toEqual(['15 Jan 2027 – 14 Jan 2028']);
    expect(texts('net-premium')).toEqual(['€342.90']);
    expect(texts('event-date')).toEqual(['15 Jan 2027', '15 Jul 2027', '01 Oct 2027']);
    expect(texts('event-title')).toEqual([
      'Issued · version 1',
      'Endorsed · version 2',
      'Cancelled',
    ]);
    expect(texts('event-detail')).toEqual([
      'Insured value €200,000.00 · annual premium €420.00',
      'Insured value €200,000.00 → €300,000.00 · annual premium €420.00 → €630.00',
      'Refund of the premium for the rest of the term',
    ]);
    expect(texts('event-recorded')).toEqual([
      'Ana Garcia on 04 Jan 2027 · Policy issued',
      'Ben Ruiz on 15 Jul 2027 · Insured value changed',
      'Ben Ruiz on 15 Jul 2027 · Policy cancelled',
    ]);
    expect(texts('event-amount')).toEqual(['+€420.00', '+€105.86', '-€182.96']);
  });

  it('006:FR-004 an active policy shows Active and its single issue', async () => {
    api.result = of({
      ...cancelled,
      status: 'ACTIVE',
      premiumInForce: 420,
      versions: cancelled.versions.slice(0, 1),
      movements: cancelled.movements.slice(0, 1),
    });

    await open('P-000001');

    expect(texts('policy-status')).toEqual(['Active']);
    expect(texts('net-premium')).toEqual(['€420.00']);
    expect(texts('event-title')).toEqual(['Issued · version 1']);
  });

  it('007:FR-005 an expired policy says so after its term end date', async () => {
    api.result = of({
      ...cancelled,
      status: 'EXPIRED',
      premiumInForce: 0,
      versions: cancelled.versions.slice(0, 1),
      movements: cancelled.movements.slice(0, 1),
    });

    await open('P-000001');

    expect(texts('policy-status')).toEqual(['Expired after 14 Jan 2028']);
    expect(texts('premium-in-force')).toEqual(['€0.00']);
  });

  it('007:FR-004 opens the policy named in ?number= on load', async () => {
    fixture = TestBed.createComponent(PolicyHistory);
    fixture.componentRef.setInput('number', 'P-000001');
    await fixture.whenStable();

    expect(api.opened.at(-1)).toBe('P-000001');
    expect(texts('event-title')).toEqual([
      'Issued · version 1',
      'Endorsed · version 2',
      'Cancelled',
    ]);
  });

  it('006:US1-AS2 a 404 shows the server message and no policy', async () => {
    api.result = throwError(
      () =>
        new HttpErrorResponse({
          status: 404,
          error: {
            type: 'https://northgate.example/problems/policy-not-found',
            title: 'Policy not found.',
            status: 404,
            errors: [
              { code: 'POLICY_NOT_FOUND', field: null, message: 'No policy has this number.' },
            ],
          },
        }),
    );

    await open('P-999999');

    expect(root().querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      'No policy has this number.',
    );
    expect(root().querySelector('app-issued-policy')).toBeNull();
  });

  it('006:FR-002 a network failure shows POLICY_LOAD_FAILED', async () => {
    api.result = throwError(() => new HttpErrorResponse({ status: 0 }));

    await open('P-000001');

    expect(root().querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      clientErrorMessage('POLICY_LOAD_FAILED'),
    );
  });

  it('006:US1-AS1 an empty number sends nothing', async () => {
    await open('   ');

    expect(api.opened).toEqual([]);
  });
});
