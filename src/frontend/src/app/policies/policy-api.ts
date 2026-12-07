import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { IssuePolicyRequest, Policy, PolicyOptions, QuoteToIssue } from '../core/api/api-models';

/** HTTP access to the policy endpoints (003 contracts/openapi.yaml). */
@Injectable({ providedIn: 'root' })
export class PolicyApi {
  private readonly http = inject(HttpClient);

  getPolicyOptions(): Observable<PolicyOptions> {
    return this.http.get<PolicyOptions>('/api/policy-options');
  }

  getQuoteToIssue(reference: string): Observable<QuoteToIssue> {
    return this.http.get<QuoteToIssue>(`/api/quotes/${encodeURIComponent(reference)}`);
  }

  issuePolicy(request: IssuePolicyRequest): Observable<Policy> {
    return this.http.post<Policy>('/api/policies', request);
  }
}
