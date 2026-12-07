import { TestBed } from '@angular/core/testing';
import { AGENT_NAME_STORAGE_KEY, AgentName } from './agent-name';

describe('003:FR-010 003:EC-011 AgentName', () => {
  beforeEach(() => localStorage.clear());
  afterEach(() => localStorage.clear());

  function fresh(): AgentName {
    // A new injector is what a page reload gives: the store reads localStorage again.
    TestBed.resetTestingModule();
    return TestBed.inject(AgentName);
  }

  it('003:FR-010 starts with no name in a browser that has none', () => {
    expect(fresh().value()).toBeNull();
  });

  it('003:FR-010 003:EC-011 saves the name trimmed and reads it back after a reload', () => {
    fresh().set('  Ana Garcia  ');

    expect(localStorage.getItem(AGENT_NAME_STORAGE_KEY)).toBe('Ana Garcia');
    expect(fresh().value()).toBe('Ana Garcia');
  });

  it('003:FR-010 the key is northgate.agentName', () => {
    expect(AGENT_NAME_STORAGE_KEY).toBe('northgate.agentName');
  });

  it('003:FR-010 updates the signal at once when the agent changes the name', () => {
    const agentName = fresh();
    agentName.set('Ana');

    agentName.set('Luis');

    expect(agentName.value()).toBe('Luis');
    expect(localStorage.getItem(AGENT_NAME_STORAGE_KEY)).toBe('Luis');
  });

  it('003:FR-010 can be cleared, so the next reload asks again', () => {
    const agentName = fresh();
    agentName.set('Ana');

    agentName.clear();

    expect(agentName.value()).toBeNull();
    expect(fresh().value()).toBeNull();
  });

  it('003:EC-011 a stored name of spaces counts as no name', () => {
    localStorage.setItem(AGENT_NAME_STORAGE_KEY, '   ');

    expect(fresh().value()).toBeNull();
  });

  it('003:US2-AS7 holds the server message about the name until a new name is saved', () => {
    const agentName = fresh();
    agentName.set('Ana');

    agentName.reportProblem('Your name must be 100 characters or fewer.');
    expect(agentName.problem()).toBe('Your name must be 100 characters or fewer.');

    agentName.set('Ana Garcia');
    expect(agentName.problem()).toBeNull();
  });
});
