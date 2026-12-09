import { Routes } from '@angular/router';
import { CardNew } from './cards/card-new';
import { CardPublished } from './cards/card-published';
import { CardsHome } from './cards/cards-home';
import { QrPage } from './qr/qr-page';

// The public card (/c/:id) and manage (/manage/:id) routes are added in the next task.
export const routes: Routes = [
  { path: '', component: QrPage, title: '11-OH QR' },
  { path: 'cards', component: CardsHome, title: '11-OH eCards' },
  { path: 'cards/new/:kind', component: CardNew, title: 'New card' },
  { path: 'cards/published/:id', component: CardPublished, title: 'Your card is live' },
  { path: '**', redirectTo: '' },
];
