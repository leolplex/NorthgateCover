import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { CaseStep, CaseStepState } from './case-state';

const STATE_TEXT: Record<CaseStepState, string> = {
  done: 'Done',
  current: 'Current',
  notYet: 'Not yet',
  notNeeded: 'Not needed',
  stopped: 'Stopped',
};

/**
 * The four steps of a case as a read-only list (011:FR-002, research R-6): each says in words
 * where it stands, the current one carries aria-current, and a live region announces a change
 * (EC-005). Not a mat-stepper, which would let the agent move between steps.
 */
@Component({
  selector: 'app-case-progress',
  template: `
    <ol aria-label="Case progress">
      @for (step of rows(); track step.label) {
        <li
          [class]="step.state"
          [attr.aria-current]="step.state === 'current' ? 'step' : null"
          data-testid="case-step"
        >
          <span class="marker" aria-hidden="true">
            @switch (step.state) {
              @case ('done') {
                <svg
                  width="14"
                  height="14"
                  viewBox="0 0 24 24"
                  fill="none"
                  stroke="currentColor"
                  stroke-width="3"
                >
                  <path d="M5 12l5 5 9-10" />
                </svg>
              }
              @case ('stopped') {
                !
              }
              @default {
                {{ $index + 1 }}
              }
            }
          </span>
          <span class="text">
            <span class="label">{{ step.label }}</span>
            <span class="state">{{ step.stateText }}</span>
            @if (step.showNote) {
              <span class="note">{{ step.note }}</span>
            }
          </span>
        </li>
      }
    </ol>
    <p class="sr-only" aria-live="polite">{{ announcement() }}</p>
  `,
  styles: `
    ol {
      list-style: none;
      margin: 0;
      padding: 0;
      display: flex;
      flex-wrap: wrap;
      background: #ffffff;
      border: 1px solid var(--mat-sys-outline-variant);
      border-radius: 12px;
      overflow: hidden;
    }

    li {
      flex: 1 1 10rem;
      min-width: 0;
      display: flex;
      gap: 0.625rem;
      align-items: flex-start;
      padding: 0.875rem 1rem;
      color: var(--mat-sys-on-surface-variant);
    }

    .marker {
      flex: none;
      width: 1.75rem;
      height: 1.75rem;
      border-radius: 50%;
      display: flex;
      align-items: center;
      justify-content: center;
      font-weight: 700;
      font-size: 0.8125rem;
      border: 2px solid #9ca3af;
      box-sizing: border-box;
    }

    .text {
      display: flex;
      flex-direction: column;
      min-width: 0;
      font-size: 0.875rem;
    }

    .label {
      font-weight: 600;
      color: var(--mat-sys-on-surface);
    }

    .note {
      overflow-wrap: anywhere;
    }

    .done .marker {
      background: var(--mat-sys-primary);
      border-color: var(--mat-sys-primary);
      color: #ffffff;
    }

    /* The step waiting on the agent: amber, as information, not an error (011:FR-004). */
    .current {
      background: #fdf0dc;
      box-shadow: inset 0 -3px 0 #b45309;
      color: #7c3a00;
    }

    .current .marker {
      background: #b45309;
      border-color: #b45309;
      color: #ffffff;
    }

    .stopped {
      color: var(--mat-sys-error);
    }

    .stopped .marker {
      border-color: var(--mat-sys-error);
      color: var(--mat-sys-error);
    }

    .sr-only {
      position: absolute;
      width: 1px;
      height: 1px;
      margin: -1px;
      overflow: hidden;
      clip: rect(0 0 0 0);
      white-space: nowrap;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CaseProgress {
  readonly steps = input.required<readonly CaseStep[]>();

  protected readonly rows = computed(() =>
    this.steps().map((step) => ({
      ...step,
      stateText: STATE_TEXT[step.state],
      // "Not needed" says it all; any other note adds who, what or why.
      showNote: step.note !== '' && step.state !== 'notNeeded',
    })),
  );

  /** Where the case stands, for the live region: the current step, or where it stopped. */
  protected readonly announcement = computed(() => {
    const steps = this.steps();
    const stopped = steps.find((step) => step.state === 'stopped');
    if (stopped) {
      return `Stopped at ${stopped.label}: ${stopped.note}`;
    }
    const current = steps.find((step) => step.state === 'current');
    return current ? `Current step: ${current.label}` : 'All steps done';
  });
}
