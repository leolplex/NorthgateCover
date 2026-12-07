import { CanActivateFn, Route, Routes } from '@angular/router';
import { CasePage } from './cases/case-page';
import {
  findQuoteToCase,
  policyHistoryToCase,
  policySearchToCases,
  toCaseSearch,
} from './cases/old-addresses';
import { CaseSearch } from './cases/case-search';
import { QuotePage } from './quotes/quote-page';

/** An old page address that only redirects, to the case or the case search (011:EC-004). */
function redirect(path: string, guard: CanActivateFn): Route {
  return { path, canActivate: [guard], children: [] };
}

export const routes: Routes = [
  { path: '', component: QuotePage, title: 'New quote · Northgate Cover' },
  redirect('quotes/find', findQuoteToCase),
  redirect('policies/history', policyHistoryToCase),
  redirect('policies/endorse', toCaseSearch),
  redirect('policies/cancel', toCaseSearch),
  redirect('policies/search', policySearchToCases),
  {
    path: 'cases',
    component: CaseSearch,
    title: 'Find a case · Northgate Cover',
  },
  {
    path: 'cases/:reference',
    component: CasePage,
    title: 'Case · Northgate Cover',
  },
  { path: '**', redirectTo: '' },
];
