import { InjectionToken, inject } from '@angular/core';
import { CanMatchFn } from '@angular/router';

/** Switches for user-visible work that is built but not yet turned on (constitution II). */
export interface AppFeatures {
  /** The case view of feature 011: case pages, the header search, landing on the case. */
  readonly caseView: boolean;
}

/** The app's feature switches, all off until their feature is complete (011 research R-7). */
export const APP_FEATURES = new InjectionToken<AppFeatures>('APP_FEATURES', {
  providedIn: 'root',
  factory: () => ({ caseView: false }),
});

/** A case route matches only while the case view is on; off, its address falls through. */
export const caseViewOn: CanMatchFn = () => inject(APP_FEATURES).caseView;
