import { HttpErrorResponse } from '@angular/common/http';
import { Problem } from './api-models';
import { clientErrorMessage } from './error-messages';
import { toFormErrors } from './problem-details';

const validation: Problem = {
  type: 'https://northgate.example/problems/validation',
  title: 'The request has invalid fields.',
  status: 400,
  detail: '2 fields are invalid.',
  errors: [
    { code: 'BUSINESS_NAME_REQUIRED', field: 'businessName', message: 'Enter the business name.' },
    {
      code: 'INSURED_VALUE_OUT_OF_RANGE',
      field: 'insuredValue',
      message: 'The insured value must be between 10,000.00 and 2,000,000.00.',
    },
  ],
};

describe('toFormErrors', () => {
  it('FR-011 US2-AS3 US2-AS4 maps each server error to its field with the server message', () => {
    const errors = toFormErrors(new HttpErrorResponse({ status: 400, error: validation }));

    expect(errors).toEqual({
      fieldErrors: {
        businessName: 'Enter the business name.',
        insuredValue: 'The insured value must be between 10,000.00 and 2,000,000.00.',
      },
      formErrors: [],
    });
  });

  it('EC-015 puts errors without a field above the form', () => {
    const errors = toFormErrors(
      new HttpErrorResponse({
        status: 400,
        error: {
          type: 'https://northgate.example/problems/malformed',
          title: 'The request could not be read.',
          status: 400,
          errors: [
            {
              code: 'REQUEST_MALFORMED',
              field: null,
              message: 'The request could not be read. Check the values and try again.',
            },
          ],
        } satisfies Problem,
      }),
    );

    expect(errors).toEqual({
      fieldErrors: {},
      formErrors: ['The request could not be read. Check the values and try again.'],
    });
  });

  it('US2-AS4 keeps the first message when a field has more than one', () => {
    const errors = toFormErrors(
      new HttpErrorResponse({
        status: 400,
        error: {
          ...validation,
          errors: [
            { code: 'A', field: 'businessName', message: 'first' },
            { code: 'B', field: 'businessName', message: 'second' },
          ],
        },
      }),
    );

    expect(errors.fieldErrors).toEqual({ businessName: 'first' });
  });

  it('US2-AS4 turns a response that is not a Problem into one generic form error', () => {
    expect(
      toFormErrors(new HttpErrorResponse({ status: 0, error: new ProgressEvent('error') })),
    ).toEqual({
      fieldErrors: {},
      formErrors: [clientErrorMessage('QUOTE_REQUEST_FAILED')],
    });
    expect(
      toFormErrors(new HttpErrorResponse({ status: 502, error: '<html>Bad gateway</html>' })),
    ).toEqual({
      fieldErrors: {},
      formErrors: [clientErrorMessage('QUOTE_REQUEST_FAILED')],
    });
  });

  it('003:US2-AS7 uses the client-only code it is given when the response is not a Problem', () => {
    expect(toFormErrors(new HttpErrorResponse({ status: 0 }), 'POLICY_ISSUE_FAILED')).toEqual({
      fieldErrors: {},
      formErrors: [clientErrorMessage('POLICY_ISSUE_FAILED')],
    });
  });
});

function refusal(errors: { field: string | null; message: string }[]): HttpErrorResponse {
  return new HttpErrorResponse({
    status: 400,
    error: {
      ...validation,
      errors: errors.map((error, index) => ({ code: `CODE_${index}`, ...error })),
    } satisfies Problem,
  });
}

describe('010:FR-005 toFormErrors keeps every message', () => {
  it('010:US2-AS3 a second message for the same field goes to formErrors', () => {
    const errors = toFormErrors(
      refusal([
        { field: 'businessName', message: 'm1' },
        { field: 'businessName', message: 'm2' },
      ]),
    );

    expect(errors).toEqual({ fieldErrors: { businessName: 'm1' }, formErrors: ['m2'] });
  });

  it('010:US2-AS2 with shownFields, a field the page does not show goes to formErrors', () => {
    const errors = toFormErrors(
      refusal([
        { field: 'businessName', message: 'name' },
        { field: 'agentName', message: 'agent' },
      ]),
      'QUOTE_REQUEST_FAILED',
      ['businessName'],
    );

    expect(errors).toEqual({ fieldErrors: { businessName: 'name' }, formErrors: ['agent'] });
  });

  it('010:US2-AS2 without shownFields, every field goes to fieldErrors as today', () => {
    const errors = toFormErrors(
      refusal([
        { field: 'businessName', message: 'name' },
        { field: 'agentName', message: 'agent' },
      ]),
    );

    expect(errors).toEqual({
      fieldErrors: { businessName: 'name', agentName: 'agent' },
      formErrors: [],
    });
  });

  it('010:EC-001 formErrors keeps the order the server sent', () => {
    const errors = toFormErrors(
      refusal([
        { field: 'x', message: 'm1' },
        { field: null, message: 'm2' },
        { field: 'x', message: 'm3' },
        { field: null, message: 'm4' },
      ]),
    );

    expect(errors).toEqual({ fieldErrors: { x: 'm1' }, formErrors: ['m2', 'm3', 'm4'] });
  });

  it('010:FR-005 a field named like an Object key is still a field', () => {
    const errors = toFormErrors(refusal([{ field: 'toString', message: 'm1' }]));

    expect(errors).toEqual({ fieldErrors: { toString: 'm1' }, formErrors: [] });
  });

  it('010:FR-005 every message of the Problem is in fieldErrors or formErrors', () => {
    const errors = toFormErrors(
      refusal([
        { field: 'businessName', message: 'a' },
        { field: 'businessName', message: 'b' },
        { field: null, message: 'c' },
        { field: 'agentName', message: 'd' },
        { field: 'startDate', message: 'e' },
      ]),
      'QUOTE_REQUEST_FAILED',
      ['businessName', 'startDate'],
    );

    const shown = [...Object.values(errors.fieldErrors), ...errors.formErrors];
    expect(shown).toHaveLength(5);
    expect(shown.sort()).toEqual(['a', 'b', 'c', 'd', 'e']);
  });
});

describe('010:FR-006 no readable Problem', () => {
  const unreadable: [string, HttpErrorResponse][] = [
    [
      'an unreachable server',
      new HttpErrorResponse({ status: 0, error: new ProgressEvent('error') }),
    ],
    [
      'an HTML error page',
      new HttpErrorResponse({ status: 502, error: '<html>Bad gateway</html>' }),
    ],
    ['a Problem with no errors', new HttpErrorResponse({ status: 400, error: { errors: [] } })],
  ];

  for (const fallback of ['QUOTE_REQUEST_FAILED', 'POLICY_ISSUE_FAILED'] as const) {
    for (const [name, response] of unreadable) {
      it(`010:US2-AS4 ${name} gives the ${fallback} client message`, () => {
        expect(toFormErrors(response, fallback)).toEqual({
          fieldErrors: {},
          formErrors: [clientErrorMessage(fallback)],
        });
      });
    }
  }
});
