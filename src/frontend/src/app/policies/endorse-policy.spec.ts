import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable, of, throwError } from 'rxjs';
import { EndorsePolicyRequest, Policy } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { AgentName } from '../core/agent-name';
import { EndorsePolicy } from './endorse-policy';
import { PolicyApi } from './policy-api';

const endorsed: Policy = {
  policyNumber: 'P-000001',
  quoteReference: 'Q-000001',
  businessName: 'Corner Books',
  businessType: 'RETAIL_SHOP',
  insuredValue: 300000,
  startDate: '2027-01-15',
  termEndDate: '2028-01-14',
  status: 'ACTIVE',
  premiumInForce: 630,
  issuedOn: '2027-01-04',
  versions: [],
  movements: [
    {
      type: 'ISSUE',
      effectiveDate: '2027-01-15',
      amount: 420,
      recordedBy: 'Ana Garcia',
      recordedAt: '2027-01-04T09:00:00Z',
      recordedOn: '2027-01-04',
      reason: 'Issued from quote Q-000001',
    },
    {
      type: 'ENDORSEMENT',
      effectiveDate: '2027-07-15',
      amount: 105.86,
      recordedBy: 'Ben Ruiz',
      recordedAt: '2027-07-15T08:00:00Z',
      recordedOn: '2027-07-15',
      reason: 'Insured value changed from 200,000.00 to 300,000.00',
    },
  ],
};

class FakePolicyApi {
  sent: { policyNumber: string; request: EndorsePolicyRequest }[] = [];
  result: Observable<Policy> = of(endorsed);

  endorsePolicy(policyNumber: string, request: EndorsePolicyRequest): Observable<Policy> {
    this.sent.push({ policyNumber, request });
    return this.result;
  }
}

describe('004:US1 004:FR-007 EndorsePolicy, the Endorse policy page', () => {
  let fixture: ComponentFixture<EndorsePolicy>;
  let api: FakePolicyApi;

  beforeEach(async () => {
    localStorage.clear();
    api = new FakePolicyApi();
    await TestBed.configureTestingModule({
      imports: [EndorsePolicy],
      providers: [{ provide: PolicyApi, useValue: api }],
    }).compileComponents();
    TestBed.inject(AgentName).set('Ben Ruiz');
    fixture = TestBed.createComponent(EndorsePolicy);
    await fixture.whenStable();
  });

  afterEach(() => localStorage.clear());

  function root(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  function type(name: string, value: string): void {
    const input = root().querySelector<HTMLInputElement>(`input[name="${name}"]`)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  async function submit(): Promise<void> {
    root().querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
  }

  function text(testId: string): string[] {
    return [...root().querySelectorAll(`[data-testid="${testId}"]`)].map((element) =>
      (element.textContent ?? '').replace(/\s+/g, ' ').trim(),
    );
  }

  it('004:US1-AS1 009:FR-004 sends the trimmed number, the value, the date and the name, and shows the result', async () => {
    type('policyNumber', ' P-000001 ');
    type('insuredValue', '300000');
    type('effectiveDate', '2027-07-15');

    await submit();

    expect(api.sent).toEqual([
      {
        policyNumber: 'P-000001',
        request: { insuredValue: 300000, effectiveDate: '2027-07-15', agentName: 'Ben Ruiz' },
      },
    ]);
    expect(root().querySelector('h3')?.textContent?.replace(/\s+/g, ' ').trim()).toBe(
      'Policy P-000001 endorsed',
    );
    expect(text('premium-in-force')).toEqual(['€630.00']);
    expect(text('movement-type')).toEqual(['Issue', 'Endorsement']);
    expect(text('movement-amount')).toEqual(['€420.00', '€105.86']);
    expect(text('movement-recorded')[1]).toBe('Recorded by Ben Ruiz on 15 Jul 2027');
  });

  it('004:FR-006 004:US2-AS2 shows the server messages and no policy', async () => {
    api.result = throwError(
      () =>
        new HttpErrorResponse({
          status: 422,
          error: {
            type: 'https://northgate.example/problems/policy-not-endorsable',
            title: 'The policy cannot be endorsed.',
            status: 422,
            errors: [
              {
                code: 'ENDORSEMENT_DATE_OUT_OF_TERM',
                field: 'effectiveDate',
                message: 'The effective date must be between 2027-07-15 and 2028-01-14.',
              },
            ],
          },
        }),
    );

    await submit();

    expect(root().querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      'The effective date must be between 2027-07-15 and 2028-01-14.',
    );
    expect(root().querySelector('app-issued-policy')).toBeNull();
  });

  it('004:FR-006 empty fields are sent as null for the server to report', async () => {
    await submit();

    expect(api.sent[0].request).toEqual({
      insuredValue: null,
      effectiveDate: null,
      agentName: 'Ben Ruiz',
    });
  });

  it('004:FR-006 a failure without a Problem body shows ENDORSEMENT_FAILED', async () => {
    api.result = throwError(() => new HttpErrorResponse({ status: 0 }));

    await submit();

    expect(root().querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      clientErrorMessage('ENDORSEMENT_FAILED'),
    );
  });

  it('004:US2-AS7 without a saved name asks for it and sends nothing', async () => {
    TestBed.inject(AgentName).clear();

    await submit();

    expect(api.sent).toEqual([]);
    expect(root().querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      clientErrorMessage('AGENT_NAME_REQUIRED'),
    );
  });
});
