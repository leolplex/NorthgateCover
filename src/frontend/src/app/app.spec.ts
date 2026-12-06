import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter([])],
    }).compileComponents();
  });

  it('FR-001 US1 renders a banner with Northgate Cover and the Quotes section, and the page in main', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const root = fixture.nativeElement as HTMLElement;

    // A header outside main, article, aside, nav and section is the page's banner landmark.
    const banner = root.querySelector('header');
    expect(banner?.closest('main, article, aside, nav, section')).toBeNull();
    expect(banner?.textContent).toContain('Northgate Cover');
    expect(banner?.textContent).toContain('Quotes');
    expect(root.querySelector('main router-outlet')).not.toBeNull();
  });
});
