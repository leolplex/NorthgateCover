import { CLIENT_ERROR_MESSAGES, ClientErrorCode, clientErrorMessage } from './error-messages';

describe('client-check error messages', () => {
  it('FR-011 has a message for every code the form checks itself and every client-only code', () => {
    const clientCodes: ClientErrorCode[] = [
      'BUSINESS_NAME_REQUIRED',
      'BUSINESS_NAME_TOO_LONG',
      'BUSINESS_TYPE_REQUIRED',
      'INSURED_VALUE_REQUIRED',
      'INSURED_VALUE_OUT_OF_RANGE',
      'INSURED_VALUE_TOO_PRECISE',
      'START_DATE_REQUIRED',
      'START_DATE_OUT_OF_WINDOW',
      'QUOTE_OPTIONS_UNAVAILABLE',
      'QUOTE_REQUEST_FAILED',
    ];

    expect(Object.keys(CLIENT_ERROR_MESSAGES).sort()).toEqual([...clientCodes].sort());
    for (const code of clientCodes) {
      expect(CLIENT_ERROR_MESSAGES[code].length).toBeGreaterThan(0);
    }
  });

  it('FR-011 uses the catalog wording when no server error can be read', () => {
    expect(clientErrorMessage('QUOTE_OPTIONS_UNAVAILABLE')).toBe(
      'The quote form could not be loaded. Try again later.',
    );
    expect(clientErrorMessage('QUOTE_REQUEST_FAILED')).toBe(
      'The quote could not be created. Check your connection and try again.',
    );
  });

  it('EC-001 FR-005 fills the insured value range into the catalog wording', () => {
    expect(
      clientErrorMessage('INSURED_VALUE_OUT_OF_RANGE', {
        insuredValueMin: '10,000.00',
        insuredValueMax: '2,000,000.00',
      }),
    ).toBe('The insured value must be between 10,000.00 and 2,000,000.00.');
  });

  it('FR-007 EC-010 fills the name length limit into the catalog wording', () => {
    expect(clientErrorMessage('BUSINESS_NAME_TOO_LONG', { businessNameMaxLength: '200' })).toBe(
      'The business name must be 200 characters or fewer.',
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
