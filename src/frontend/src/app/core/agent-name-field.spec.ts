import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { NEVER, Observable, of, throwError } from 'rxjs';
import { PolicyOptions } from './api/api-models';
import { clientErrorMessage } from './api/error-messages';
import { PolicyApi } from '../policies/policy-api';
import { AgentName } from './agent-name';
import { AgentNameField } from './agent-name-field';

class FakePolicyApi {
  optionsResult: Observable<PolicyOptions> = of({ agentNameMaxLength: 100 });

  getPolicyOptions(): Observable<PolicyOptions> {
    return this.optionsResult;
  }
}

describe('003:FR-010 003:EC-011 AgentNameField', () => {
  let fixture: ComponentFixture<AgentNameField>;
  let api: FakePolicyApi;

  beforeEach(async () => {
    localStorage.clear();
    api = new FakePolicyApi();
    await TestBed.configureTestingModule({
      imports: [AgentNameField],
      providers: [{ provide: PolicyApi, useValue: api }],
    }).compileComponents();
  });

  afterEach(() => localStorage.clear());

  async function render(): Promise<void> {
    fixture = TestBed.createComponent(AgentNameField);
    await fixture.whenStable();
  }

  function root(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  function input(): HTMLInputElement | null {
    return root().querySelector<HTMLInputElement>('input[name="agentName"]');
  }

  function button(label: string): HTMLButtonElement | undefined {
    return Array.from(root().querySelectorAll('button')).find(
      (candidate) => candidate.textContent?.trim() === label,
    );
  }

  async function enter(name: string): Promise<void> {
    const field = input()!;
    field.value = name;
    field.dispatchEvent(new Event('input'));
    root().querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
  }

  function alertText(): string | undefined {
    return root().querySelector('[role="alert"]')?.textContent?.trim();
  }

  it('003:FR-010 003:US2-AS6 asks for the name when the browser has none', async () => {
    await render();

    expect(input()).not.toBeNull();
    expect(root().querySelector('label')?.textContent?.trim()).toBe('Your name');
    expect(button('Cancel')).toBeUndefined();
  });

  it('003:FR-010 shows "Issuing as Ana" when the name is remembered', async () => {
    TestBed.inject(AgentName).set('Ana');

    await render();

    expect(root().querySelector('[data-testid="issuing-as"]')?.textContent?.trim()).toBe(
      'Issuing as Ana',
    );
    expect(input()).toBeNull();
  });

  it('003:FR-010 003:EC-011 saves an entered name trimmed and shows it', async () => {
    await render();

    await enter('  Ana Garcia ');

    expect(TestBed.inject(AgentName).value()).toBe('Ana Garcia');
    expect(root().querySelector('[data-testid="issuing-as"]')?.textContent?.trim()).toBe(
      'Issuing as Ana Garcia',
    );
  });

  it('003:FR-010 lets the agent change the name, or cancel and keep the old one', async () => {
    TestBed.inject(AgentName).set('Ana');
    await render();

    button('Change')!.click();
    await fixture.whenStable();
    expect(input()?.value).toBe('Ana');
    await enter('Luis');
    expect(TestBed.inject(AgentName).value()).toBe('Luis');

    button('Change')!.click();
    await fixture.whenStable();
    button('Cancel')!.click();
    await fixture.whenStable();
    expect(root().querySelector('[data-testid="issuing-as"]')?.textContent?.trim()).toBe(
      'Issuing as Luis',
    );
  });

  it('003:EC-011 003:US2-AS6 refuses an empty or whitespace name with the catalogue message', async () => {
    await render();

    await enter('   ');

    expect(alertText()).toBe(clientErrorMessage('AGENT_NAME_REQUIRED'));
    expect(alertText()).toBe('Enter your name.');
    expect(input()?.getAttribute('aria-invalid')).toBe('true');
    expect(TestBed.inject(AgentName).value()).toBeNull();
  });

  it('003:EC-011 refuses a name over the limit from GET /api/policy-options', async () => {
    // A limit other than 100 proves the field reads it and does not hard-code it.
    api.optionsResult = of({ agentNameMaxLength: 5 });
    await render();

    await enter(' Ana Garcia ');

    expect(alertText()).toBe('Your name must be 5 characters or fewer.');
    expect(TestBed.inject(AgentName).value()).toBeNull();

    await enter(' Luisa ');
    expect(TestBed.inject(AgentName).value()).toBe('Luisa');
  });

  it('003:FR-010 shows POLICY_OPTIONS_UNAVAILABLE when the options cannot be loaded, and cannot save', async () => {
    api.optionsResult = throwError(() => new HttpErrorResponse({ status: 0 }));

    await render();

    expect(alertText()).toBe(clientErrorMessage('POLICY_OPTIONS_UNAVAILABLE'));
    expect(alertText()).toBe('Issuing is not available right now. Try again later.');
    expect(button('Save')?.disabled).toBe(true);
  });

  it('003:FR-010 003:EC-011 keeps showing the saved name when the options cannot be loaded', async () => {
    TestBed.inject(AgentName).set('Ana');
    api.optionsResult = throwError(() => new HttpErrorResponse({ status: 0 }));

    await render();

    expect(alertText()).toBe(clientErrorMessage('POLICY_OPTIONS_UNAVAILABLE'));
    expect(root().querySelector('[data-testid="issuing-as"]')?.textContent?.trim()).toBe(
      'Issuing as Ana',
    );
  });

  it('003:FR-010 cannot save before the limit is known', async () => {
    api.optionsResult = NEVER;
    await render();

    expect(button('Save')?.disabled).toBe(true);
    await enter('Ana');
    expect(TestBed.inject(AgentName).value()).toBeNull();
  });

  it('003:FR-010 003:US2-AS6 asks again as soon as the saved name is cleared', async () => {
    TestBed.inject(AgentName).set('Ana');
    await render();

    TestBed.inject(AgentName).clear();
    await fixture.whenStable();

    expect(input()).not.toBeNull();
    expect(root().querySelector('[data-testid="issuing-as"]')).toBeNull();
  });

  it('003:US2-AS7 opens with the server message when the server refuses the name', async () => {
    TestBed.inject(AgentName).set('Ana');
    await render();

    TestBed.inject(AgentName).reportProblem('Your name must be 100 characters or fewer.');
    await fixture.whenStable();

    expect(input()?.value).toBe('Ana');
    expect(alertText()).toBe('Your name must be 100 characters or fewer.');
    expect(input()?.getAttribute('aria-invalid')).toBe('true');

    await enter('Ana Garcia');
    expect(root().querySelector('[role="alert"]')).toBeNull();
    expect(root().querySelector('[data-testid="issuing-as"]')?.textContent?.trim()).toBe(
      'Issuing as Ana Garcia',
    );
  });
});
