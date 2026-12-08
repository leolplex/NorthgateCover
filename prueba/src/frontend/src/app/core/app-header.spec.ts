import { Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { Router, provideRouter } from '@angular/router';
import { App } from '../app';
import { CaseActivity } from '../cases/case-activity';
import { CaseCancel } from '../cases/case-cancel';
import { CaseEndorse } from '../cases/case-endorse';
import { CasePage } from '../cases/case-page';
import { CaseProgress } from '../cases/case-progress';
import { CaseSearch } from '../cases/case-search';
import { CaseSearchBox } from '../cases/case-search-box';
import { IssuePolicy } from '../policies/issue-policy';
import { PolicyTimeline } from '../policies/policy-timeline';
import { QuoteForm } from '../quotes/quote-form';
import { QuotePage } from '../quotes/quote-page';
import { QuoteResult } from '../quotes/quote-result';
import { ReviewQuote } from '../quotes/review-quote';
import { AgentNameField } from './agent-name-field';
import { AppHeader } from './app-header';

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

  it('011:FR-008 has a Cases link to every case', async () => {
    const root = await render();

    const cases = root.querySelector('nav a[data-testid="cases-menu"]');
    expect(cases?.textContent?.trim()).toBe('Cases');
    expect(cases?.getAttribute('href')).toBe('/cases');
  });

  it('011:FR-008 has no links to the pages the case view replaces', async () => {
    const root = await render();

    expect(Array.from(root.querySelectorAll('a')).map((a) => a.getAttribute('href'))).toEqual([
      '/cases',
      '/',
    ]);
  });
});

describe('011:US3-AS3 the header search keeps the text of the case search', () => {
  async function at(url: string): Promise<string> {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: 'cases', children: [] },
          { path: '**', children: [] },
        ]),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    const fixture = TestBed.createComponent(AppHeader);
    await TestBed.inject(Router).navigateByUrl(url);
    await fixture.whenStable();
    return (fixture.nativeElement as HTMLElement).querySelector<HTMLInputElement>(
      'app-case-search-box input',
    )!.value;
  }

  it('011:US3-AS3 on the Cases page the box shows the text searched', async () => {
    expect(await at('/cases?q=harbour&status=ACTIVE')).toBe('harbour');
  });

  it('011:US3-AS3 elsewhere the box starts empty', async () => {
    expect(await at('/cases')).toBe('');
    TestBed.resetTestingModule();
    expect(await at('/cases/Q-000028?q=harbour')).toBe('');
  });
});

describe('011:FR-012 011:US4-AS3 the kept pages fit a phone 390px wide, by structure', () => {
  // jsdom does no layout, so these read the compiled component styles; the 390px measurement
  // itself (SC-003) is quickstart step 6.
  const kept: [string, Type<unknown>][] = [
    ['AppHeader', AppHeader],
    ['AgentNameField', AgentNameField],
    ['CaseSearchBox', CaseSearchBox],
    ['CaseSearch', CaseSearch],
    ['CasePage', CasePage],
    ['CaseProgress', CaseProgress],
    ['CaseActivity', CaseActivity],
    ['CaseEndorse', CaseEndorse],
    ['CaseCancel', CaseCancel],
    ['ReviewQuote', ReviewQuote],
    ['IssuePolicy', IssuePolicy],
    ['PolicyTimeline', PolicyTimeline],
    ['QuoteResult', QuoteResult],
    ['QuoteForm', QuoteForm],
    ['QuotePage', QuotePage],
  ];

  function stylesOf(component: Type<unknown>): string {
    return (component as unknown as { ɵcmp: { styles: string[] } }).ɵcmp.styles.join('\n');
  }

  /** Every `width` and `min-width` in px, rem or em (not max-width), in px at 16px a rem. */
  function fixedWidths(css: string): number[] {
    return Array.from(css.matchAll(/(?<![-\w])(?:min-)?width:\s*([\d.]+)(px|rem|em)/g)).map(
      ([, value, unit]) => Number(value) * (unit === 'px' ? 1 : 16),
    );
  }

  it.each(kept)('011:FR-012 %s styles nothing wider than 390px', (_name, component) => {
    const css = stylesOf(component);

    expect(css.length).toBeGreaterThan(0);
    for (const width of fixedWidths(css)) {
      expect(width).toBeLessThanOrEqual(390);
    }
  });

  it('011:US4-AS3 under 600px the header gives the search a row of its own', () => {
    const css = stylesOf(AppHeader).replace(/\s+/g, ' ');

    expect(css).toMatch(/@media \(max-width: 600px\)/);
    // A grid row of nothing but the search, whatever the column count.
    expect(css).toMatch(/@media \(max-width: 600px\).*["']search(?: search)+["']/);
  });
});

describe('011:FR-008 the app banner is the case view header', () => {
  async function render(): Promise<HTMLElement> {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('FR-001 011:FR-008 the banner is the case view header, outside main', async () => {
    const root = await render();

    const header = root.querySelector('app-header header');
    expect(header).not.toBeNull();
    expect(header?.closest('main, article, aside, nav, section')).toBeNull();
    expect(root.querySelector('.app-nav')).toBeNull();
    expect(root.querySelector('main router-outlet')).not.toBeNull();
  });
});
