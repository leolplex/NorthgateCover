import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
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

  it('003:FR-010 shows the agent name field in the banner', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const root = fixture.nativeElement as HTMLElement;

    expect(root.querySelector('header app-agent-name-field')).not.toBeNull();
  });

  it('003:US3 004:FR-007 005:FR-007 006:FR-004 007:FR-007 the banner links to every page', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const links = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('header nav a'),
    ).map((link) => [link.textContent?.trim(), link.getAttribute('href')]);

    expect(links).toEqual([
      ['New quote', '/'],
      ['Find quote', '/quotes/find'],
      ['Endorse policy', '/policies/endorse'],
      ['Cancel policy', '/policies/cancel'],
      ['Policy history', '/policies/history'],
      ['Search policies', '/policies/search'],
    ]);
  });
});
