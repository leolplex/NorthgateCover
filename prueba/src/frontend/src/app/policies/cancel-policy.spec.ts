import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { Observable, of, throwError } from 'rxjs';
import { CancelPolicyRequest, Policy } from '../core/api/api-models';
import { clientErrorMessage } from '../core/api/error-messages';
import { AgentName } from '../core/agent-name';
import { CancelPolicy } from './cancel-policy';
import { PolicyApi } from './policy-api';

const cancelled = {
  policyNumber: 'P-000001',
  status: 'CANCELLED',
  premiumInForce: 0,
  startDate: '2027-01-15',
  termEndDate: '2028-01-14',
  issuedOn: '2027-01-04',
  movements: [
    {
      type: 'CANCELLATION',
      effectiveDate: '2027-07-15',
      amount: -211.73,
      recordedBy: 'Ben Ruiz',
      recordedAt: '2027-07-15T08:00:00Z',
      recordedOn: '2027-07-15',
      reason: 'Policy cancelled',
    },
  ],
} as unknown as Policy;

class FakePolicyApi {
  sent: { policyNumber: string; request: CancelPolicyRequest }[] = [];
  result: Observable<Policy> = of(cancelled);

  cancelPolicy(policyNumber: string, request: CancelPolicyRequest): Observable<Policy> {
    this.sent.push({ policyNumber, request });
    return this.result;
  }
}

describe('005:US1 005:FR-007 CancelPolicy, the Cancel policy page', () => {
  let fixture: ComponentFixture<CancelPolicy>;
  let api: FakePolicyApi;

  beforeEach(async () => {
    localStorage.clear();
    api = new FakePolicyApi();
    await TestBed.configureTestingModule({
      imports: [CancelPolicy],
      providers: [{ provide: PolicyApi, useValue: api }],
    }).compileComponents();
    TestBed.inject(AgentName).set('Ben Ruiz');
    fixture = TestBed.createComponent(CancelPolicy);
    await fixture.whenStable();
  });

  afterEach(() => localStorage.clear());

  function root(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  function type(name: string, value: string): void {
    const input = root().querySelector<HTMLInputElement | HTMLTextAreaElement>(
      `input[name="${name}"], textarea[name="${name}"]`,
    )!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  async function submit(): Promise<void> {
    root().querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
  }

  it('005:US1-AS1 sends the number, the date and the name, and shows the cancelled policy', async () => {
    type('policyNumber', ' P-000001 ');
    type('effectiveDate', '2027-07-15');
    type('reason', 'Business closed');

    await submit();

    expect(api.sent).toEqual([
      {
        policyNumber: 'P-000001',
        request: { effectiveDate: '2027-07-15', agentName: 'Ben Ruiz', reason: 'Business closed' },
      },
    ]);
    const shown = root().textContent?.replace(/\s+/g, ' ') ?? '';
    expect(shown).toContain('Policy P-000001 cancelled');
    expect(shown).toContain('Cancelled');
    expect(shown).toContain('Cancellation');
    expect(shown).toContain('-€211.73');
  });

  it('005:FR-006 shows the server message', async () => {
    api.result = throwError(
      () =>
        new HttpErrorResponse({
          status: 422,
          error: {
            status: 422,
            errors: [
              {
                code: 'POLICY_NOT_ACTIVE',
                field: null,
                message: 'Policy P-000001 is not active and cannot be changed.',
              },
            ],
          },
        }),
    );

    await submit();

    expect(root().querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      'Policy P-000001 is not active and cannot be changed.',
    );
  });

  it('009:US2-AS3 009:FR-002 asks for the reason and shows its server message on the field', async () => {
    const field = root().querySelector('textarea[name="reason"]');
    expect(field?.hasAttribute('required')).toBe(true);
    // No client limit: the server counts after trimming (009:EC-002).
    expect(field?.hasAttribute('maxlength')).toBe(false);
    api.result = throwError(
      () =>
        new HttpErrorResponse({
          status: 400,
          error: {
            status: 400,
            errors: [
              {
                code: 'CANCELLATION_REASON_REQUIRED',
                field: 'reason',
                message: 'Enter why the policy is cancelled, in 500 characters or fewer.',
              },
            ],
          },
        }),
    );

    await submit();

    expect(api.sent[0].request.reason).toBe('');
    expect(root().querySelector('[data-testid="reason-error"]')?.textContent?.trim()).toBe(
      'Enter why the policy is cancelled, in 500 characters or fewer.',
    );
    expect(root().querySelector('.errors')).toBeNull();
  });

  it('005:FR-006 a failure without a Problem body shows CANCELLATION_FAILED', async () => {
    api.result = throwError(() => new HttpErrorResponse({ status: 0 }));

    await submit();

    expect(root().querySelector('[role="alert"]')?.textContent?.trim()).toBe(
      clientErrorMessage('CANCELLATION_FAILED'),
    );
  });
});
