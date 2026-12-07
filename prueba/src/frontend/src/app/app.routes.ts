import { CanActivateFn, Route, Routes } from '@angular/router';
import { CasePage } from './cases/case-page';
import {
  findQuoteToCase,
  policyHistoryToCase,
  policySearchToCases,
  toCaseSearch,
} from './cases/old-addresses';
import { CaseSearch } from './cases/case-search';
import { caseViewOn } from './core/features';
import { CancelPolicy } from './policies/cancel-policy';
import { EndorsePolicy } from './policies/endorse-policy';
import { PolicyHistory } from './policies/policy-history';
import { SearchPolicies } from './policies/search-policies';
import { QuoteLookup } from './quotes/quote-lookup';
import { QuotePage } from './quotes/quote-page';

/** An old page address that, with the case view on, only redirects (011:EC-004). */
function redirect(path: string, guard: CanActivateFn): Route {
  return { path, canMatch: [caseViewOn], canActivate: [guard], children: [] };
}

export const routes: Routes = [
  { path: '', component: QuotePage, title: 'New quote · Northgate Cover' },
  redirect('quotes/find', findQuoteToCase),
  redirect('policies/history', policyHistoryToCase),
  redirect('policies/endorse', toCaseSearch),
  redirect('policies/cancel', toCaseSearch),
  redirect('policies/search', policySearchToCases),
  { path: 'quotes/find', component: QuoteLookup, title: 'Find quote · Northgate Cover' },
  { path: 'policies/endorse', component: EndorsePolicy, title: 'Endorse policy · Northgate Cover' },
  { path: 'policies/cancel', component: CancelPolicy, title: 'Cancel policy · Northgate Cover' },
  { path: 'policies/history', component: PolicyHistory, title: 'Policy history · Northgate Cover' },
  {
    path: 'policies/search',
    component: SearchPolicies,
    title: 'Search policies · Northgate Cover',
  },
  {
    path: 'cases',
    component: CaseSearch,
    canMatch: [caseViewOn],
    title: 'Find a case · Northgate Cover',
  },
  {
    path: 'cases/:reference',
    component: CasePage,
    canMatch: [caseViewOn],
    title: 'Case · Northgate Cover',
  },
  { path: '**', redirectTo: '' },
];
