import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { App } from '../app';
import { AppHeader } from './app-header';
import { APP_FEATURES } from './features';

describe('011:FR-008 AppHeader, the header of the case view', () => {
  async function render(): Promise<HTMLElement> {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    const fixture = TestBed.createComponent(AppHeader);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('011:FR-008 has the brand, the case search, New quote and the agent name', async () => {
    const root = await render();

    expect(root.querySelector('.brand')?.textContent?.trim()).toBe('Northgate Cover');
    expect(root.querySelector('app-case-search-box label')?.textContent?.trim()).toBe(
      'Find a case',
    );
    const newQuote = root.querySelector('a[data-testid="new-quote"]');
    expect(newQuote?.textContent?.trim()).toBe('New quote');
    expect(newQuote?.getAttribute('href')).toBe('/');
    expect(root.querySelector('app-agent-name-field')).not.toBeNull();
  });

  it('011:FR-008 has no links to the pages the case view replaces', async () => {
    const root = await render();

    expect(root.querySelector('nav')).toBeNull();
    expect(Array.from(root.querySelectorAll('a')).map((a) => a.getAttribute('href'))).toEqual([
      '/',
    ]);
  });
});

describe('011 research R-9 the app shows the case view header only while the flag is on', () => {
  async function render(caseView: boolean): Promise<HTMLElement> {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: APP_FEATURES, useValue: { caseView } },
      ],
    });
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('011:FR-008 on, the banner is the case view header, outside main', async () => {
    const root = await render(true);

    const header = root.querySelector('app-header header');
    expect(header).not.toBeNull();
    expect(header?.closest('main, article, aside, nav, section')).toBeNull();
    expect(root.querySelector('.app-nav')).toBeNull();
    expect(root.querySelector('main router-outlet')).not.toBeNull();
  });

  it('011:FR-008 off, the header and its page links stay as they are', async () => {
    const root = await render(false);

    expect(root.querySelector('app-header')).toBeNull();
    expect(root.querySelector('.app-nav')).not.toBeNull();
  });
});
