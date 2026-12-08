import { inject } from '@angular/core';
import { ActivatedRouteSnapshot, CanActivateFn, Router, UrlTree } from '@angular/router';
import { Observable, catchError, map, of } from 'rxjs';
import { PolicyApi } from '../policies/policy-api';

/**
 * The addresses of the pages the case view replaces lead to the case, or to the case search
 * when they name none (011:EC-004, contracts/routes.md). Each is a guard that only redirects.
 */

function param(route: ActivatedRouteSnapshot, name: string): string | null {
  const value = route.queryParamMap.get(name)?.trim();
  return value ? value : null;
}

/** `/quotes/find?reference=` opens that case; without one, the search. */
export const findQuoteToCase: CanActivateFn = (route) => {
  const router = inject(Router);
  const reference = param(route, 'reference');
  return reference === null
    ? router.createUrlTree(['/cases'])
    : router.createUrlTree(['/cases', reference]);
};

/**
 * `/policies/history?number=` opens the case of the policy's quote; without a number, or when
 * the policy cannot be read, the search.
 */
export const policyHistoryToCase: CanActivateFn = (route): Observable<UrlTree> | UrlTree => {
  const router = inject(Router);
  const number = param(route, 'number');
  if (number === null) {
    return router.createUrlTree(['/cases']);
  }
  return inject(PolicyApi)
    .getPolicy(number)
    .pipe(
      map((policy) => router.createUrlTree(['/cases', policy.quoteReference])),
      catchError(() => of(router.createUrlTree(['/cases']))),
    );
};

/** `/policies/endorse` and `/policies/cancel`: the action starts from a case, so the search. */
export const toCaseSearch: CanActivateFn = () => inject(Router).createUrlTree(['/cases']);

/** `/policies/search?q=&status=` keeps its text and status in the case search (011:FR-015). */
export const policySearchToCases: CanActivateFn = (route) => {
  return inject(Router).createUrlTree(['/cases'], {
    queryParams: { q: param(route, 'q'), status: param(route, 'status') },
  });
};
