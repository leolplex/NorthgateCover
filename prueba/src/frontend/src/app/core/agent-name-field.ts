import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { PolicyApi } from '../policies/policy-api';
import { clientErrorMessage } from './api/error-messages';
import { AgentName } from './agent-name';

/**
 * The header's "Issuing as …" field (003 FR-010, EC-011, research P-14). The agent enters
 * their name once and can change it; it is checked here against the limit from
 * GET /api/policy-options, with the messages from error-messages.ts. Without that limit the
 * saved name stays visible but cannot be saved again. A name the server refused opens the
 * form with the server's message (US2-AS7).
 */
@Component({
  selector: 'app-agent-name-field',
  imports: [MatButtonModule],
  template: `
    @if (unavailable()) {
      <p class="unavailable" role="alert">{{ unavailableMessage }}</p>
    }
    @if (editing()) {
      <form class="edit" (submit)="save($event)" novalidate>
        <label for="agent-name">Your name</label>
        <input
          id="agent-name"
          name="agentName"
          type="text"
          autocomplete="name"
          [value]="draft()"
          (input)="draft.set($any($event.target).value)"
          [attr.aria-invalid]="shownError() ? 'true' : null"
          [attr.aria-describedby]="shownError() ? 'agent-name-error' : null"
        />
        <button mat-stroked-button type="submit" [disabled]="maxLength() === null">Save</button>
        @if (agentName.value() !== null && agentName.problem() === null) {
          <button mat-stroked-button type="button" (click)="cancel()">Cancel</button>
        }
        @if (shownError(); as message) {
          <p id="agent-name-error" class="error" role="alert">{{ message }}</p>
        }
      </form>
    } @else {
      <span data-testid="issuing-as">Issuing as {{ agentName.value() }}</span>
      <button mat-stroked-button type="button" (click)="edit()">Change</button>
    }
  `,
  styles: `
    /* The other-action button of research R-5, light on the dark header. */
    :host {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      font-size: 0.875rem;
      --mat-button-outlined-label-text-color: #f3f4f6;
      --mat-button-outlined-outline-color: #9ca3af;
      --mat-button-outlined-disabled-label-text-color: #9ca3af;
      --mat-button-outlined-disabled-outline-color: #4b5563;
    }

    .edit {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 0.5rem;
    }

    input {
      width: 12rem;
      padding: 0.25rem 0.5rem;
      border: 1px solid #6b7280;
      border-radius: 4px;
      background: #f9fafb;
      color: #111827;
      font: inherit;
    }

    input[aria-invalid='true'] {
      border-color: #fca5a5;
      outline: 2px solid #fca5a5;
    }

    p {
      margin: 0;
    }

    .error,
    .unavailable {
      color: #fca5a5;
      flex-basis: 100%;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AgentNameField {
  protected readonly agentName = inject(AgentName);
  private readonly api = inject(PolicyApi);

  protected readonly maxLength = signal<number | null>(null);
  protected readonly unavailable = signal(false);
  /** The form shows when the agent asked to edit, or whenever no name is saved. */
  private readonly editRequested = signal(false);
  protected readonly editing = computed(
    () =>
      this.editRequested() || this.agentName.value() === null || this.agentName.problem() !== null,
  );
  protected readonly draft = signal(this.agentName.value() ?? '');
  protected readonly error = signal<string | null>(null);
  /** This field's own check first, else the server's message about the saved name. */
  protected readonly shownError = computed(() => this.error() ?? this.agentName.problem());
  protected readonly unavailableMessage = clientErrorMessage('POLICY_OPTIONS_UNAVAILABLE');

  constructor() {
    this.api
      .getPolicyOptions()
      .pipe(takeUntilDestroyed(inject(DestroyRef)))
      .subscribe({
        next: (options) => this.maxLength.set(options.agentNameMaxLength),
        error: () => this.unavailable.set(true),
      });
  }

  protected edit(): void {
    this.draft.set(this.agentName.value() ?? '');
    this.error.set(null);
    this.editRequested.set(true);
  }

  protected cancel(): void {
    this.error.set(null);
    this.editRequested.set(false);
  }

  protected save(event: Event): void {
    event.preventDefault();
    const maxLength = this.maxLength();
    if (maxLength === null) {
      return;
    }
    const name = this.draft().trim();
    if (name.length === 0) {
      this.error.set(clientErrorMessage('AGENT_NAME_REQUIRED'));
      return;
    }
    if (name.length > maxLength) {
      this.error.set(
        clientErrorMessage('AGENT_NAME_TOO_LONG', { agentNameMaxLength: String(maxLength) }),
      );
      return;
    }
    this.agentName.set(name);
    this.error.set(null);
    this.editRequested.set(false);
  }
}
