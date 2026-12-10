import { Routes } from '@angular/router';
import { CardManage } from './cards/card-manage';
import { CardNew } from './cards/card-new';
import { CardPage } from './cards/card-page';
import { CardPublished } from './cards/card-published';
import { CardsHome } from './cards/cards-home';
import { QrPage } from './qr/qr-page';
import { ecardsOnly } from './features';

export const routes: Routes = [
  { path: '', component: QrPage, title: '11-OL QR' },
  { path: 'cards', component: CardsHome, canActivate: [ecardsOnly], title: '11-OL eCards' },
  { path: 'cards/new/:kind', component: CardNew, canActivate: [ecardsOnly], title: 'New card' },
  { path: 'cards/published/:id', component: CardPublished, canActivate: [ecardsOnly], title: 'Your card is live' },
  { path: 'c/:id', component: CardPage, canActivate: [ecardsOnly], title: 'eCard' },
  { path: 'manage/:id', component: CardManage, canActivate: [ecardsOnly], title: 'Manage your card' },
  { path: '**', redirectTo: '' },
];
