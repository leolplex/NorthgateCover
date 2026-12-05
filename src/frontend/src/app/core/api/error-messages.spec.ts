import { CLIENT_ERROR_MESSAGES, ClientErrorCode, clientErrorMessage } from './error-messages';

describe('client-check error messages', () => {
  it('FR-011 has a message for every code the form can check itself', () => {
    const clientCheckable: ClientErrorCode[] = [
      'BUSINESS_NAME_REQUIRED',
      'BUSINESS_NAME_TOO_LONG',
      'BUSINESS_TYPE_REQUIRED',
      'INSURED_VALUE_REQUIRED',
      'INSURED_VALUE_OUT_OF_RANGE',
      'INSURED_VALUE_TOO_PRECISE',
      'START_DATE_REQUIRED',
      'START_DATE_OUT_OF_WINDOW',
    ];

    expect(Object.keys(CLIENT_ERROR_MESSAGES).sort()).toEqual([...clientCheckable].sort());
    for (const code of clientCheckable) {
      expect(CLIENT_ERROR_MESSAGES[code].length).toBeGreaterThan(0);
    }
  });

  it('EC-001 uses the catalog wording for the insured value range', () => {
    expect(clientErrorMessage('INSURED_VALUE_OUT_OF_RANGE')).toBe(
      'The insured value must be between 10,000.00 and 2,000,000.00.',
    );
  });

  it('EC-007 fills the start-date window into the message', () => {
    expect(
      clientErrorMessage('START_DATE_OUT_OF_WINDOW', {
        startDateMin: '2026-12-05',
        startDateMax: '2027-02-03',
      }),
    ).toBe('The start date must be between 2026-12-05 and 2027-02-03.');
  });
});
