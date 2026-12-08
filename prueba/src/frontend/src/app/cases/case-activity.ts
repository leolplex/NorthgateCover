import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { displayBusinessDate } from '../core/business-date';
import { CaseActivityEntry } from './case-state';

/** What happened to a case, oldest first, with who where it is recorded (011:FR-007). */
@Component({
  selector: 'app-case-activity',
  template: `
    <section aria-labelledby="case-activity-heading">
      <h2 id="case-activity-heading">Case activity</h2>
      <ol>
        @for (entry of entries(); track $index) {
          <li>
            <span class="date">{{ display(entry.date) }}</span>
            <span class="what">{{ entry.text }}</span>
            @if (entry.who) {
              <span class="who">{{ entry.who }}</span>
            }
          </li>
        }
      </ol>
    </section>
  `,
  styles: `
    h2 {
      margin: 0 0 0.75rem;
      font-size: 1rem;
      font-weight: 600;
    }

    ol {
      list-style: none;
      margin: 0;
      padding: 1rem 1.125rem;
      display: flex;
      flex-direction: column;
      gap: 0.875rem;
      background: #ffffff;
      border: 1px solid var(--mat-sys-outline-variant);
      border-radius: 12px;
      font-size: 0.875rem;
    }

    li {
      display: grid;
      grid-template-columns: 6.25rem minmax(0, 1fr);
      column-gap: 0.75rem;
    }

    .date {
      grid-row: span 2;
      color: var(--mat-sys-on-surface-variant);
    }

    .what {
      font-weight: 600;
      overflow-wrap: anywhere;
    }

    .who {
      grid-column: 2;
      color: var(--mat-sys-on-surface-variant);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CaseActivity {
  readonly entries = input.required<readonly CaseActivityEntry[]>();

  protected readonly display = displayBusinessDate;
}
