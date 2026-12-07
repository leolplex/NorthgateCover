import { TestBed } from '@angular/core/testing';
import { APP_FEATURES } from './features';

describe('011 research R-7 APP_FEATURES, the flags for work not yet switched on', () => {
  it('011:FR-013 011 R-7 the case view is on by default since it is complete', () => {
    expect(TestBed.inject(APP_FEATURES)).toEqual({ caseView: true });
  });

  it('011 R-7 a test can switch the case view on by providing the token', () => {
    TestBed.configureTestingModule({
      providers: [{ provide: APP_FEATURES, useValue: { caseView: true } }],
    });

    expect(TestBed.inject(APP_FEATURES).caseView).toBe(true);
  });
});
