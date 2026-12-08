import { Policy, PremiumMovement, Quote, QuoteToIssue } from '../core/api/api-models';
import { CaseData } from './case-api';
import { caseActivity, caseSteps, changeDates, nextAction } from './case-state';

function quote(overrides: Partial<Quote> = {}): Quote {
  return {
    reference: 'Q-000028',
    businessName: 'Harbour Kitchen',
    businessType: 'RESTAURANT',
    insuredValue: 1200000,
    startDate: '2027-01-20',
    termEndDate: '2028-01-19',
    breakdown: {
      basePremium: 4080,
      largeValueLoading: 408,
      minimumAdjustment: 0,
      annualPremium: 4488,
    },
    createdOn: '2026-12-07',
    validUntil: '2027-01-06',
    review: {
      needed: false,
      threshold: null,
      decision: null,
      reviewerName: null,
      reviewedOn: null,
      reason: null,
    },
    ...overrides,
  };
}

const needsReview = { needed: true, threshold: 1000000, reviewerName: null, reviewedOn: null };

function approved(): Quote {
  return quote({
    review: {
      ...needsReview,
      decision: 'APPROVED',
      reviewerName: 'Ana Garcia',
      reviewedOn: '2026-12-08',
      reason: null,
    },
  });
}

function movement(overrides: Partial<PremiumMovement>): PremiumMovement {
  return {
    type: 'ISSUE',
    effectiveDate: '2027-01-20',
    amount: 4488,
    recordedBy: 'Luis Perez',
    recordedAt: '2026-12-09T09:00:00+00:00',
    recordedOn: '2026-12-09',
    reason: 'Issued from quote Q-000028',
    ...overrides,
  };
}

function policy(overrides: Partial<Policy> = {}): Policy {
  return {
    policyNumber: 'P-000010',
    quoteReference: 'Q-000028',
    businessName: 'Harbour Kitchen',
    businessType: 'RESTAURANT',
    insuredValue: 1200000,
    startDate: '2027-01-20',
    termEndDate: '2028-01-19',
    status: 'ACTIVE',
    premiumInForce: 4488,
    issuedOn: '2026-12-09',
    versions: [],
    movements: [movement({})],
    ...overrides,
  };
}

function data(
  q: Quote,
  status: QuoteToIssue['status'] = 'VALID',
  p: Policy | null = null,
  blockedBy: QuoteToIssue['blockedBy'] = null,
): CaseData {
  return {
    quoteToIssue: { quote: q, status, policyNumber: p?.policyNumber ?? null, blockedBy },
    policy: p,
  };
}

/** The states of the four steps, in order. */
function states(d: CaseData): string[] {
  return caseSteps(d).map((step) => step.state);
}

describe('011:FR-002 caseSteps, where a case stands (data-model.md "Case steps")', () => {
  it('011:FR-002 the steps are Quote, Review, Policy and Changes, in that order', () => {
    expect(caseSteps(data(quote())).map((step) => step.label)).toEqual([
      'Quote',
      'Review',
      'Policy',
      'Changes',
    ]);
  });

  it('011:US1-AS2 a quote that needs no review: Review not needed, Policy current', () => {
    const steps = caseSteps(data(quote()));

    expect(steps.map((step) => step.state)).toEqual(['done', 'notNeeded', 'current', 'notYet']);
    expect(steps[1].note).toBe('Not needed');
    expect(nextAction(steps)).toBe('issue');
  });

  it('011:FR-002 a quote waiting for review: Review current, Policy not yet', () => {
    const steps = caseSteps(
      data(quote({ review: { ...needsReview, decision: null, reason: null } })),
    );

    expect(steps.map((step) => step.state)).toEqual(['done', 'current', 'notYet', 'notYet']);
    expect(nextAction(steps)).toBe('review');
  });

  it('011:FR-002 an approved quote: Review done with who and when, Policy current', () => {
    const steps = caseSteps(data(approved()));

    expect(steps.map((step) => step.state)).toEqual(['done', 'done', 'current', 'notYet']);
    expect(steps[1].note).toBe('Approved by Ana Garcia on 08 Dec 2026');
  });

  it('011:US1-AS4 a declined quote stops at Review, saying who and why, and offers a new quote', () => {
    const declined = quote({
      review: {
        ...needsReview,
        decision: 'DECLINED',
        reviewerName: 'Ana Garcia',
        reviewedOn: '2026-12-08',
        reason: 'Kitchen fire risk',
      },
    });
    const steps = caseSteps(data(declined));

    expect(steps.map((step) => step.state)).toEqual(['done', 'stopped', 'notYet', 'notYet']);
    expect(steps[1].note).toBe('Declined by Ana Garcia: Kitchen fire risk');
    expect(nextAction(steps)).toBe('newQuote');
  });

  it('011:US1-AS4 a quote that expired before its review stops at Review with the date', () => {
    const waiting = quote({ review: { ...needsReview, decision: null, reason: null } });
    const steps = caseSteps(data(waiting, 'EXPIRED'));

    expect(steps.map((step) => step.state)).toEqual(['done', 'stopped', 'notYet', 'notYet']);
    expect(steps[1].note).toBe('Expired on 06 Jan 2027');
    expect(nextAction(steps)).toBe('newQuote');
  });

  it('011:US1-AS4 a quote that cannot be issued stops at Policy with the server message', () => {
    const blockedBy = {
      code: 'QUOTE_START_DATE_PASSED',
      field: 'quoteReference',
      message: 'The start date of quote Q-000028, 2027-01-20, has passed. Create a new quote.',
    };
    const steps = caseSteps(data(quote(), 'VALID', null, blockedBy));

    expect(steps.map((step) => step.state)).toEqual(['done', 'notNeeded', 'stopped', 'notYet']);
    expect(steps[2].note).toBe(blockedBy.message);
    expect(nextAction(steps)).toBe('newQuote');
  });

  it('011:US1-AS4 an expired quote with no review stops at Policy even without a server message', () => {
    expect(states(data(quote(), 'EXPIRED'))).toEqual(['done', 'notNeeded', 'stopped', 'notYet']);
    expect(caseSteps(data(quote(), 'EXPIRED'))[2].note).toBe('Expired on 06 Jan 2027');
  });

  it('011:US1-AS3 an issued quote with an active policy: Policy done, Changes current', () => {
    const steps = caseSteps(data(approved(), 'ISSUED', policy()));

    expect(steps.map((step) => step.state)).toEqual(['done', 'done', 'done', 'current']);
    expect(steps[2].note).toBe('P-000010');
    expect(nextAction(steps)).toBe('change');
  });

  it('011:US2-AS5 a cancelled policy: Changes done "Cancelled", nothing more to do', () => {
    const steps = caseSteps(data(quote(), 'ISSUED', policy({ status: 'CANCELLED' })));

    expect(steps.map((step) => step.state)).toEqual(['done', 'notNeeded', 'done', 'done']);
    expect(steps[3].note).toBe('Cancelled');
    expect(nextAction(steps)).toBe('none');
  });

  it('011:US2-AS5 a policy past its term: Changes done "Expired on" the term end', () => {
    const steps = caseSteps(data(quote(), 'ISSUED', policy({ status: 'EXPIRED' })));

    expect(steps[3].state).toBe('done');
    expect(steps[3].note).toBe('Expired on 19 Jan 2028');
    expect(nextAction(steps)).toBe('none');
  });
});

describe('011:FR-007 caseActivity, what happened to a case, oldest first', () => {
  it('011:US1-AS5 a priced quote: when it was priced, and no one, as no name is recorded', () => {
    expect(caseActivity(data(quote()))).toEqual([
      { date: '2026-12-07', text: 'Quote Q-000028 priced', who: null },
    ]);
  });

  it('011:US1-AS5 011:FR-007 priced, reviewed, issued, endorsed and cancelled, each with who', () => {
    const p = policy({
      status: 'CANCELLED',
      movements: [
        movement({}),
        movement({
          type: 'ENDORSEMENT',
          effectiveDate: '2027-03-01',
          recordedBy: 'Ana Garcia',
          recordedOn: '2027-02-20',
          reason: 'Insured value from €1,200,000.00 to €1,500,000.00',
        }),
        movement({
          type: 'CANCELLATION',
          effectiveDate: '2027-06-01',
          recordedBy: 'Luis Perez',
          recordedOn: '2027-05-15',
          reason: 'Business closed',
        }),
      ],
    });

    expect(caseActivity(data(approved(), 'ISSUED', p))).toEqual([
      { date: '2026-12-07', text: 'Quote Q-000028 priced', who: null },
      { date: '2026-12-08', text: 'Approved', who: 'Ana Garcia' },
      { date: '2026-12-09', text: 'Policy P-000010 issued', who: 'Luis Perez' },
      { date: '2027-02-20', text: 'Endorsed from 01 Mar 2027', who: 'Ana Garcia' },
      {
        date: '2027-05-15',
        text: 'Cancelled from 01 Jun 2027: Business closed',
        who: 'Luis Perez',
      },
    ]);
  });

  it('011:FR-007 a decline shows its reason', () => {
    const declined = quote({
      review: {
        ...needsReview,
        decision: 'DECLINED',
        reviewerName: 'Ana Garcia',
        reviewedOn: '2026-12-08',
        reason: 'Kitchen fire risk',
      },
    });

    expect(caseActivity(data(declined))[1]).toEqual({
      date: '2026-12-08',
      text: 'Declined: Kitchen fire risk',
      who: 'Ana Garcia',
    });
  });

  it('011:FR-007 entries recorded on the same day keep the order they happened in', () => {
    const sameDay = policy({ movements: [movement({ recordedOn: '2026-12-08' })] });

    expect(caseActivity(data(approved(), 'ISSUED', sameDay)).map((entry) => entry.text)).toEqual([
      'Quote Q-000028 priced',
      'Approved',
      'Policy P-000010 issued',
    ]);
  });
});

describe('011:FR-005 changeDates, the dates an endorsement or cancellation may take effect', () => {
  const breakdown = {
    basePremium: 4080,
    largeValueLoading: 408,
    minimumAdjustment: 0,
    annualPremium: 4488,
  };

  it('011:FR-005 before the term starts, from the start date to the term end', () => {
    const issued = policy({
      versions: [{ number: 1, effectiveDate: '2027-01-20', insuredValue: 1200000, breakdown }],
    });

    expect(changeDates(issued, '2026-12-07')).toEqual({
      earliest: '2027-01-20',
      latest: '2028-01-19',
    });
  });

  it('011:FR-005 during the term, from today', () => {
    const issued = policy({
      versions: [{ number: 1, effectiveDate: '2027-01-20', insuredValue: 1200000, breakdown }],
    });

    expect(changeDates(issued, '2027-02-01').earliest).toBe('2027-02-01');
  });

  it('011:FR-005 never before the current version starts', () => {
    const endorsed = policy({
      versions: [
        { number: 1, effectiveDate: '2027-01-20', insuredValue: 1200000, breakdown },
        { number: 2, effectiveDate: '2027-03-01', insuredValue: 1500000, breakdown },
      ],
    });

    expect(changeDates(endorsed, '2027-02-01').earliest).toBe('2027-03-01');
  });
});
