import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { firstValueFrom } from 'rxjs';
import { IssuePolicyRequest, Policy } from '../core/api/api-models';
import { PolicyApi } from './policy-api';

describe('PolicyApi', () => {
  let api: PolicyApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(PolicyApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('003:FR-010 getPolicyOptions() reads GET /api/policy-options', async () => {
    const result = firstValueFrom(api.getPolicyOptions());
    const req = http.expectOne('/api/policy-options');
    expect(req.request.method).toBe('GET');
    req.flush({ agentNameMaxLength: 100 });

    expect(await result).toEqual({ agentNameMaxLength: 100 });
  });

  it('003:FR-010 issuePolicy() posts the reference and name unchanged', async () => {
    const request: IssuePolicyRequest = { quoteReference: 'Q-000001', agentName: 'Ana Garcia' };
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

    const result = firstValueFrom(api.issuePolicy(request));
    const req = http.expectOne('/api/policies');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(request);
    req.flush(policy, { status: 201, statusText: 'Created' });

    expect(await result).toEqual(policy);
  });

  it('003:FR-015 003:EC-006 getQuoteToIssue() reads GET /api/quotes/{reference}, encoded', async () => {
    const result = firstValueFrom(api.getQuoteToIssue('Q-00/1 x'));
    const req = http.expectOne('/api/quotes/Q-00%2F1%20x');
    expect(req.request.method).toBe('GET');
    req.flush({ status: 'VALID' });

    expect(await result).toEqual({ status: 'VALID' });
  });
});
