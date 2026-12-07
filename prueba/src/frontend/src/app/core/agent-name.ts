import { Injectable, signal } from '@angular/core';

/** Where this browser remembers the agent's name (003 research P-08). */
export const AGENT_NAME_STORAGE_KEY = 'northgate.agentName';

function readStored(): string | null {
  try {
    const stored = localStorage.getItem(AGENT_NAME_STORAGE_KEY)?.trim();
    return stored ? stored : null;
  } catch {
    // Storage blocked by the browser: the agent enters the name for this page only.
    return null;
  }
}

function writeStored(name: string | null): void {
  try {
    if (name === null) {
      localStorage.removeItem(AGENT_NAME_STORAGE_KEY);
    } else {
      localStorage.setItem(AGENT_NAME_STORAGE_KEY, name);
    }
  } catch {
    // As above: the signal still holds the name until the page is closed.
  }
}

/**
 * The agent's name, entered once and remembered by this browser (003 FR-010, EC-011). It is
 * trusted, not verified; the server trims and checks it again and records it on the movement.
 */
@Injectable({ providedIn: 'root' })
export class AgentName {
  private readonly name = signal<string | null>(readStored());

  private readonly serverProblem = signal<string | null>(null);

  /** The trimmed name, or null when the agent has not entered one. */
  readonly value = this.name.asReadonly();

  /** The server's message about the saved name, until the agent saves a new one (US2-AS7). */
  readonly problem = this.serverProblem.asReadonly();

  reportProblem(message: string): void {
    this.serverProblem.set(message);
  }

  /** Saves the name trimmed; a name of spaces clears it. Length is the field's check. */
  set(name: string): void {
    const trimmed = name.trim();
    if (trimmed.length === 0) {
      this.clear();
      return;
    }
    writeStored(trimmed);
    this.name.set(trimmed);
    this.serverProblem.set(null);
  }

  clear(): void {
    writeStored(null);
    this.name.set(null);
    this.serverProblem.set(null);
  }
}
