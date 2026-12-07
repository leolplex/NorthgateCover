import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  model,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Router } from '@angular/router';
import { CaseSearchOutcome, CaseSearchRule } from './case-search-rule';

/**
 * Find a case by quote reference, policy number or business name (011:FR-008), following the
 * search rule (research R-3): a case opens, names list their matches, and a reference or number
 * that is not found says no case matches, keeping the text.
 */
@Component({
  selector: 'app-case-search-box',
  imports: [MatButtonModule, MatFormFieldModule, MatInputModule],
  template: `
    <form class="search" role="search" (submit)="search($event)" novalidate>
      <mat-form-field appearance="outline" subscriptSizing="dynamic">
        <mat-label>Find a case</mat-label>
        <input
          matInput
          name="q"
          type="search"
          autocomplete="off"
          placeholder="Quote, policy or business name"
          [value]="query()"
          (input)="query.set($any($event.target).value)"
        />
      </mat-form-field>
      <button mat-stroked-button type="submit" [disabled]="busy()">Search</button>
    </form>
    @if (outcome(); as shown) {
      @if (shown.kind === 'none') {
        <p class="none" role="status">{{ shown.message }}</p>
      }
      @if (shown.kind === 'error') {
        <div class="errors" role="alert">
          @for (message of shown.messages; track $index) {
            <p>{{ message }}</p>
          }
        </div>
      }
    }
  `,
  styles: `
    :host {
      display: block;
      min-width: 0;
    }

    .search {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 0.5rem;
    }

    mat-form-field {
      flex: 1 1 14rem;
      min-width: 0;
    }

    p {
      margin: 0.25rem 0 0;
    }

    .errors {
      color: var(--mat-sys-error);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CaseSearchBox {
  /** The search text; a results page binds it so the text is kept. */
  readonly query = model('');

  private readonly rule = inject(CaseSearchRule);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly busy = signal(false);
  /** The last search that did not lead anywhere: no match, or an error. */
  protected readonly outcome = signal<CaseSearchOutcome | null>(null);

  protected search(event: Event): void {
    event.preventDefault();
    if (this.busy()) {
      return;
    }
    this.busy.set(true);
    this.outcome.set(null);
    this.rule
      .resolve(this.query())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((outcome) => {
        this.busy.set(false);
        switch (outcome.kind) {
          case 'open':
            void this.router.navigate(['/cases', outcome.reference]);
            break;
          case 'list':
            void this.router.navigate(['/cases'], { queryParams: { q: outcome.q } });
            break;
          default:
            this.outcome.set(outcome);
        }
      });
  }
}
