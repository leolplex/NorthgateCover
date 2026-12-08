import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { NavigationEnd, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { filter, map } from 'rxjs';
import { CaseSearchBox } from '../cases/case-search-box';
import { AgentNameField } from './agent-name-field';

/**
 * The header of the case view (011:FR-008, research R-9): the brand, one search for a quote
 * reference, policy number or business name, Cases (every case, newest first), New quote, and the
 * agent's name. Nothing else, so it fits a phone: under 600px the search takes a row of its own.
 */
@Component({
  selector: 'app-header',
  imports: [AgentNameField, CaseSearchBox, MatButtonModule, RouterLink, RouterLinkActive],
  template: `
    <header class="app-header">
      <div class="inner">
        <span class="brand">Northgate Cover</span>
        <div class="search">
          <app-case-search-box [query]="searchText()" />
        </div>
        <nav class="menu" aria-label="Main">
          <a routerLink="/cases" routerLinkActive="active" data-testid="cases-menu">Cases</a>
        </nav>
        <a mat-flat-button routerLink="/" data-testid="new-quote">New quote</a>
        <app-agent-name-field class="agent" />
      </div>
    </header>
  `,
  styles: `
    .app-header {
      background: #111827;
      color: #f3f4f6;
    }

    .inner {
      box-sizing: border-box;
      max-width: 75rem;
      margin: 0 auto;
      padding: 0.75rem 2rem;
      display: grid;
      grid-template-columns: auto minmax(0, 1fr) auto auto auto;
      grid-template-areas: 'brand search menu new agent';
      align-items: center;
      gap: 0.5rem 1.25rem;
    }

    .brand {
      grid-area: brand;
      font-size: 1rem;
      font-weight: 600;
      letter-spacing: 0.02em;
      text-transform: uppercase;
      white-space: nowrap;
    }

    /* The Material field and its button read on a light panel. */
    .search {
      grid-area: search;
      min-width: 0;
      max-width: 36rem;
      padding: 0.375rem 0.5rem;
      background: #ffffff;
      border-radius: 10px;
      color: var(--mat-sys-on-surface);
    }

    .menu {
      grid-area: menu;
    }

    .menu a {
      display: inline-block;
      padding: 0.5rem 0.25rem 0.375rem;
      color: #c5cad3;
      text-decoration: none;
      border-bottom: 2px solid transparent;
    }

    .menu a:hover,
    .menu a:focus-visible,
    .menu a.active {
      color: #f3f4f6;
    }

    .menu a.active {
      border-bottom-color: #f3f4f6;
    }

    a[mat-flat-button] {
      grid-area: new;
    }

    .agent {
      grid-area: agent;
      min-width: 0;
      flex-wrap: wrap;
    }

    @media (max-width: 600px) {
      .inner {
        padding-inline: 1rem;
        grid-template-columns: minmax(0, 1fr) auto auto;
        grid-template-areas:
          'brand menu new'
          'search search search'
          'agent agent agent';
      }

      .search {
        max-width: none;
      }
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AppHeader {
  private readonly router = inject(Router);

  /**
   * The text of the case search on the Cases page, so the one search box keeps it (011:US3-AS3);
   * empty on every other page.
   */
  protected readonly searchText = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map(() => this.casesText()),
    ),
    { initialValue: this.casesText() },
  );

  private casesText(): string {
    const tree = this.router.parseUrl(this.router.url);
    const path = tree.root.children['primary']?.segments.map((s) => s.path).join('/') ?? '';
    return path === 'cases' ? (tree.queryParamMap.get('q') ?? '') : '';
  }
}
