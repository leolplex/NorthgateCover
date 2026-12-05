import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { CreateQuoteRequest, Quote, QuoteOptions } from '../core/api/api-models';

/** HTTP access to the quote endpoints (contracts/openapi.yaml). */
@Injectable({ providedIn: 'root' })
export class QuoteApi {
  private readonly http = inject(HttpClient);

  getOptions(): Observable<QuoteOptions> {
    return this.http.get<QuoteOptions>('/api/quote-options');
  }

  createQuote(request: CreateQuoteRequest): Observable<Quote> {
    return this.http.post<Quote>('/api/quotes', request);
  }
}
