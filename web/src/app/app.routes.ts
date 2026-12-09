import { Routes } from '@angular/router';
import { CardManage } from './cards/card-manage';
import { CardNew } from './cards/card-new';
import { CardPage } from './cards/card-page';
import { CardPublished } from './cards/card-published';
import { CardsHome } from './cards/cards-home';
import { QrPage } from './qr/qr-page';

export const routes: Routes = [
  { path: '', component: QrPage, title: '11-OH QR' },
  { path: 'cards', component: CardsHome, title: '11-OH eCards' },
  { path: 'cards/new/:kind', component: CardNew, title: 'New card' },
  { path: 'cards/published/:id', component: CardPublished, title: 'Your card is live' },
  { path: 'c/:id', component: CardPage, title: 'eCard' },
  { path: 'manage/:id', component: CardManage, title: 'Manage your card' },
  { path: '**', redirectTo: '' },
];
