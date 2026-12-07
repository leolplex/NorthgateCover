import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  CancelPolicyRequest,
  EndorsePolicyRequest,
  IssuePolicyRequest,
  Policy,
  PolicyOptions,
  PolicySearchPage,
  PolicySearchQuery,
  QuoteToIssue,
} from '../core/api/api-models';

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

  searchPolicies(query: PolicySearchQuery): Observable<PolicySearchPage> {
    let params = new HttpParams().set('page', query.page);
    if (query.q.trim().length > 0) {
      params = params.set('q', query.q.trim());
    }
    if (query.status !== '') {
      params = params.set('status', query.status);
    }
    return this.http.get<PolicySearchPage>('/api/policies', { params });
  }

  getPolicy(policyNumber: string): Observable<Policy> {
    return this.http.get<Policy>(`/api/policies/${encodeURIComponent(policyNumber)}`);
  }

  cancelPolicy(policyNumber: string, request: CancelPolicyRequest): Observable<Policy> {
    return this.http.post<Policy>(
      `/api/policies/${encodeURIComponent(policyNumber)}/cancellation`,
      request,
    );
  }

  endorsePolicy(policyNumber: string, request: EndorsePolicyRequest): Observable<Policy> {
    return this.http.post<Policy>(
      `/api/policies/${encodeURIComponent(policyNumber)}/endorsements`,
      request,
    );
  }
}
