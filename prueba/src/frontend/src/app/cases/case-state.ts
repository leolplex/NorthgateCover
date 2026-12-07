import { BusinessDate, Policy, PremiumMovement } from '../core/api/api-models';
import { displayBusinessDate } from '../core/business-date';
import { CaseData } from './case-api';

export type CaseStepLabel = 'Quote' | 'Review' | 'Policy' | 'Changes';

/** Where a step stands; `stopped` means the case cannot go on, and `note` says why. */
export type CaseStepState = 'done' | 'current' | 'notYet' | 'notNeeded' | 'stopped';

export interface CaseStep {
  readonly label: CaseStepLabel;
  readonly state: CaseStepState;
  /** A short line under the label: who decided, the policy number, or why the case stopped. */
  readonly note: string;
}

/** The one action the case page offers now (011:FR-003). */
export type CaseAction = 'review' | 'issue' | 'change' | 'newQuote' | 'none';

export interface CaseActivityEntry {
  readonly date: BusinessDate;
  readonly text: string;
  /** Who did it, or null where nothing records a name (a priced quote: spec Assumptions). */
  readonly who: string | null;
}

/**
 * The four steps of a case, worked out from the quote and its policy (011:FR-002,
 * data-model.md "Case steps"). Display only: the server still decides every action.
 */
export function caseSteps({ quoteToIssue, policy }: CaseData): CaseStep[] {
  const { quote, status, blockedBy } = quoteToIssue;
  const expiredOn = `Expired on ${displayBusinessDate(quote.validUntil)}`;
  const { review } = quote;

  const reviewStep = ((): CaseStep => {
    if (!review.needed) {
      return { label: 'Review', state: 'notNeeded', note: 'Not needed' };
    }
    if (review.decision === 'APPROVED') {
      const on = review.reviewedOn ? ` on ${displayBusinessDate(review.reviewedOn)}` : '';
      return { label: 'Review', state: 'done', note: `Approved by ${review.reviewerName}${on}` };
    }
    if (review.decision === 'DECLINED') {
      const note = `Declined by ${review.reviewerName}: ${review.reason}`;
      return { label: 'Review', state: 'stopped', note };
    }
    if (status === 'EXPIRED') {
      return { label: 'Review', state: 'stopped', note: expiredOn };
    }
    return { label: 'Review', state: 'current', note: 'Needs a decision' };
  })();

  const policyStep = ((): CaseStep => {
    if (status === 'ISSUED') {
      return { label: 'Policy', state: 'done', note: quoteToIssue.policyNumber ?? '' };
    }
    if (reviewStep.state === 'current' || reviewStep.state === 'stopped') {
      return { label: 'Policy', state: 'notYet', note: '' };
    }
    if (blockedBy) {
      return { label: 'Policy', state: 'stopped', note: blockedBy.message };
    }
    if (status === 'EXPIRED') {
      return { label: 'Policy', state: 'stopped', note: expiredOn };
    }
    return { label: 'Policy', state: 'current', note: 'Ready to issue' };
  })();

  const changesStep = ((): CaseStep => {
    if (status !== 'ISSUED' || policy === null) {
      return { label: 'Changes', state: 'notYet', note: '' };
    }
    if (policy.status === 'ACTIVE') {
      return { label: 'Changes', state: 'current', note: 'Endorse or cancel' };
    }
    if (policy.status === 'CANCELLED') {
      return { label: 'Changes', state: 'done', note: 'Cancelled' };
    }
    return {
      label: 'Changes',
      state: 'done',
      note: `Expired on ${displayBusinessDate(policy.termEndDate)}`,
    };
  })();

  const quoteStep: CaseStep = { label: 'Quote', state: 'done', note: quote.reference };
  return [quoteStep, reviewStep, policyStep, changesStep];
}

/** The action the current step calls for, or a new quote when the case has stopped. */
export function nextAction(steps: readonly CaseStep[]): CaseAction {
  const actions: Record<CaseStepLabel, CaseAction> = {
    Quote: 'none',
    Review: 'review',
    Policy: 'issue',
    Changes: 'change',
  };
  const current = steps.find((step) => step.state === 'current');
  if (current) {
    return actions[current.label];
  }
  return steps.some((step) => step.state === 'stopped') ? 'newQuote' : 'none';
}

/**
 * What happened to the case, oldest first, from what is already recorded (011:FR-007).
 * Entries of the same day keep the order they happened in: priced, reviewed, then movements.
 */
export function caseActivity({ quoteToIssue, policy }: CaseData): CaseActivityEntry[] {
  const { quote } = quoteToIssue;
  const entries: CaseActivityEntry[] = [
    { date: quote.createdOn, text: `Quote ${quote.reference} priced`, who: null },
  ];
  const { review } = quote;
  if (review.decision !== null && review.reviewedOn !== null) {
    const text = review.decision === 'APPROVED' ? 'Approved' : `Declined: ${review.reason}`;
    entries.push({ date: review.reviewedOn, text, who: review.reviewerName });
  }
  for (const movement of policy?.movements ?? []) {
    entries.push({
      date: movement.recordedOn,
      text: movementText(movement, policy?.policyNumber ?? ''),
      who: movement.recordedBy,
    });
  }
  // Array.prototype.sort is stable, so same-day entries keep the order pushed above.
  return entries.sort((a, b) => a.date.localeCompare(b.date));
}

function movementText(movement: PremiumMovement, policyNumber: string): string {
  const from = displayBusinessDate(movement.effectiveDate);
  switch (movement.type) {
    case 'ISSUE':
      return `Policy ${policyNumber} issued`;
    case 'ENDORSEMENT':
      return `Endorsed from ${from}`;
    case 'CANCELLATION':
      return `Cancelled from ${from}: ${movement.reason}`;
  }
}

/** The dates an endorsement or cancellation may take effect on, as yyyy-MM-dd (research R-8). */
export interface ChangeDates {
  readonly earliest: BusinessDate;
  readonly latest: BusinessDate;
}

/**
 * From the latest of today, the start date and the current version's effective date, to the
 * term end. Shown to guide the agent; the server still checks and its message wins.
 */
export function changeDates(policy: Policy, today: BusinessDate): ChangeDates {
  // yyyy-MM-dd text sorts as dates do.
  const current = policy.versions.reduce<BusinessDate>(
    (latest, version) => (version.effectiveDate > latest ? version.effectiveDate : latest),
    policy.startDate,
  );
  const earliest = [today, policy.startDate, current].reduce((a, b) => (b > a ? b : a));
  return { earliest, latest: policy.termEndDate };
}
