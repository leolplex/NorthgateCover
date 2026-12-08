import { TestBed } from '@angular/core/testing';
import { Policy } from '../core/api/api-models';
import { PolicyTimeline } from './policy-timeline';

const breakdown = (annualPremium: number) => ({
  basePremium: annualPremium,
  largeValueLoading: 0,
  minimumAdjustment: 0,
  annualPremium,
});

const cancelled = {
  policyNumber: 'P-000001',
  status: 'CANCELLED',
  premiumInForce: 0,
  startDate: '2027-01-15',
  termEndDate: '2028-01-14',
  quoteReference: 'Q-000001',
  businessName: 'Corner Books',
  issuedOn: '2027-01-04',
  versions: [
    { number: 1, effectiveDate: '2027-01-15', insuredValue: 200000, breakdown: breakdown(420) },
    { number: 2, effectiveDate: '2027-07-15', insuredValue: 300000, breakdown: breakdown(630) },
  ],
  movements: [
    {
      type: 'ISSUE',
      effectiveDate: '2027-01-15',
      amount: 420,
      recordedBy: 'Ana Garcia',
      recordedAt: '2027-01-04T09:00:00Z',
      recordedOn: '2027-01-04',
      reason: 'Policy issued',
    },
    {
      type: 'ENDORSEMENT',
      effectiveDate: '2027-07-15',
      amount: 105.86,
      recordedBy: 'Ben Ruiz',
      recordedAt: '2027-07-15T08:00:00Z',
      recordedOn: '2027-07-15',
      reason: 'Insured value changed',
    },
    {
      type: 'CANCELLATION',
      effectiveDate: '2027-10-01',
      amount: -182.96,
      recordedBy: 'Ben Ruiz',
      recordedAt: '2027-07-15T08:00:00Z',
      recordedOn: '2027-07-15',
      reason: 'Policy cancelled',
    },
  ],
} as unknown as Policy;

/** The policy's summary and history, shown on the case (006:FR-004, kept by 011). */
describe('006:FR-004 PolicyTimeline, the policy summary and its history', () => {
  async function render(policy: Policy): Promise<(testId: string) => string[]> {
    const fixture = TestBed.createComponent(PolicyTimeline);
    fixture.componentRef.setInput('policy', policy);
    await fixture.whenStable();
    const root = fixture.nativeElement as HTMLElement;
    return (testId) =>
      [...root.querySelectorAll(`[data-testid="${testId}"]`)].map(
        (element) => element.textContent?.replace(/\s+/g, ' ').trim() ?? '',
      );
  }

  it('006:US1-AS1 009:US1-AS1 009:FR-004 shows status, versions and movements', async () => {
    const texts = await render(cancelled);

    expect(texts('policy-status')).toEqual(['Cancelled from 01 Oct 2027']);
    expect(texts('premium-in-force')).toEqual(['€0.00']);
    expect(texts('current-insured-value')).toEqual(['€300,000.00']);
    expect(texts('policy-term')).toEqual(['15 Jan 2027 – 14 Jan 2028']);
    expect(texts('net-premium')).toEqual(['€342.90']);
    expect(texts('event-date')).toEqual(['15 Jan 2027', '15 Jul 2027', '01 Oct 2027']);
    expect(texts('event-title')).toEqual([
      'Issued · version 1',
      'Endorsed · version 2',
      'Cancelled',
    ]);
    expect(texts('event-detail')).toEqual([
      'Insured value €200,000.00 · annual premium €420.00',
      'Insured value €200,000.00 → €300,000.00 · annual premium €420.00 → €630.00',
      'Refund of the premium for the rest of the term',
    ]);
    expect(texts('event-recorded')).toEqual([
      'Ana Garcia on 04 Jan 2027 · Policy issued',
      'Ben Ruiz on 15 Jul 2027 · Insured value changed',
      'Ben Ruiz on 15 Jul 2027 · Policy cancelled',
    ]);
    expect(texts('event-amount')).toEqual(['+€420.00', '+€105.86', '-€182.96']);
  });

  it('006:FR-004 an active policy shows Active and its single issue', async () => {
    const texts = await render({
      ...cancelled,
      status: 'ACTIVE',
      premiumInForce: 420,
      versions: cancelled.versions.slice(0, 1),
      movements: cancelled.movements.slice(0, 1),
    });

    expect(texts('policy-status')).toEqual(['Active']);
    expect(texts('net-premium')).toEqual(['€420.00']);
    expect(texts('event-title')).toEqual(['Issued · version 1']);
  });

  it('007:FR-005 an expired policy says so after its term end date', async () => {
    const texts = await render({
      ...cancelled,
      status: 'EXPIRED',
      premiumInForce: 0,
      versions: cancelled.versions.slice(0, 1),
      movements: cancelled.movements.slice(0, 1),
    });

    expect(texts('policy-status')).toEqual(['Expired after 14 Jan 2028']);
    expect(texts('premium-in-force')).toEqual(['€0.00']);
  });
});
