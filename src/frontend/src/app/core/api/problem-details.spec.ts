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
