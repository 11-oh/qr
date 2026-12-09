import { Routes } from '@angular/router';
import { QrPage } from './qr/qr-page';

// The eCards routes (/cards, /cards/new/:kind, /c/:id, /manage/:id) are added by the eCards tasks.
export const routes: Routes = [
  { path: '', component: QrPage, title: '11-OH QR' },
  { path: '**', redirectTo: '' },
];
