import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TEMPLATES } from './card-model';

@Component({
  selector: 'app-cards-home',
  imports: [RouterLink],
  styleUrl: './cards.css',
  template: `
    <main class="page">
      <header>
        <h1>11-OL eCards</h1>
        <p>Make a business card or a greeting card, get a link and a QR code, and share it. No sign-up.</p>
      </header>
      <ul class="tiles">
        @for (t of templates; track t.kind) {
          <li>
            <a class="tile" [routerLink]="['/cards/new', t.kind]"
               [style.--bg]="t.palette.bg" [style.--fg]="t.palette.fg" [style.--accent]="t.palette.accent">
              <strong>{{ t.label }}</strong>
              <span>{{ t.blurb }}</span>
            </a>
          </li>
        }
      </ul>
    </main>
  `,
})
export class CardsHome {
  protected readonly templates = TEMPLATES;
}
