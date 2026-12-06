import { Routes } from '@angular/router';
import { QuotePage } from './quotes/quote-page';

export const routes: Routes = [
  { path: '', component: QuotePage, title: 'New quote · Northgate Cover' },
  { path: '**', redirectTo: '' },
];
