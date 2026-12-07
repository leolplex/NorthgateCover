import { TestBed } from '@angular/core/testing';
import { APP_FEATURES } from './features';

describe('011 research R-7 APP_FEATURES, the flags for work not yet switched on', () => {
  it('011 R-7 the case view is off by default, so the app behaves as before it', () => {
    expect(TestBed.inject(APP_FEATURES)).toEqual({ caseView: false });
  });

  it('011 R-7 a test can switch the case view on by providing the token', () => {
    TestBed.configureTestingModule({
      providers: [{ provide: APP_FEATURES, useValue: { caseView: true } }],
    });

    expect(TestBed.inject(APP_FEATURES).caseView).toBe(true);
  });
});
