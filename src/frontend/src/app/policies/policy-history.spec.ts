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
      reason: 'Policy issued',
    },
    {
      type: 'ENDORSEMENT',
      effectiveDate: '2027-07-15',
      amount: 105.86,
      recordedBy: 'Ben Ruiz',
      recordedAt: '2027-07-15T08:00:00Z',
      reason: 'Insured value changed',
    },
    {
      type: 'CANCELLATION',
      effectiveDate: '2027-10-01',
      amount: -182.96,
      recordedBy: 'Ben Ruiz',
      recordedAt: '2027-07-15T08:00:00Z',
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

  it('006:US1-AS1 006:EC-001 opens the trimmed number and shows status, versions and movements', async () => {
    await open(' P-000001 ');

    expect(api.opened).toEqual(['P-000001']);
    expect(texts('policy-status')).toEqual(['Cancelled']);
    expect(texts('premium-in-force')).toEqual(['€0.00']);
    expect(texts('version')).toEqual([
      'Version 1 · from 15 Jan 2027 · insured value €200,000.00 · annual premium €420.00',
      'Version 2 · from 15 Jul 2027 · insured value €300,000.00 · annual premium €630.00',
    ]);
    expect(texts('movement-type')).toEqual(['Issue', 'Endorsement', 'Cancellation']);
    expect(texts('movement-amount')).toEqual(['€420.00', '€105.86', '-€182.96']);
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
