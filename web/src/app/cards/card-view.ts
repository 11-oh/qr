import { Component, computed, input } from '@angular/core';
import { AnniversaryArt } from './art/anniversary-art';
import { BirthdayArt } from './art/birthday-art';
import { CongratsArt } from './art/congrats-art';
import { GetWellArt } from './art/getwell-art';
import { CardData, templateFor } from './card-model';

/**
 * Draws one card exactly as a recipient sees it. All text goes in through Angular's text bindings (never innerHTML),
 * so anything a creator types is shown as plain text.
 */
@Component({
  selector: 'app-card-view',
  imports: [BirthdayArt, AnniversaryArt, GetWellArt, CongratsArt],
  styleUrl: './card-view.css',
  templateUrl: './card-view.html',
  host: {
    '[style.--bg]': 'palette().bg',
    '[style.--fg]': 'palette().fg',
    '[style.--accent]': 'palette().accent',
  },
})
export class CardView {
  readonly card = input.required<CardData>();

  protected readonly palette = computed(() => templateFor(this.card().kind).palette);

  /** tel: link: digits only, keeping a leading +, and dropping any extension. */
  protected readonly telHref = computed(() => {
    const raw = this.card().phone.split(/ext\.?/i)[0].trim();
    const digits = raw.replace(/[^0-9]/g, '');
    if (!digits) return null;
    return 'tel:' + (raw.startsWith('+') ? '+' : '') + digits;
  });

  /** Only plain addresses become mailto: links; anything that could add ?cc= or &body= parameters is shown as text. */
  protected readonly mailHref = computed(() => {
    const e = this.card().email.trim();
    return /^[^@\s?&%/#]+@[^@\s?&%/#]+\.[^@\s?&%/#]{2,}$/.test(e) ? 'mailto:' + e : null;
  });

  /** Only real web addresses become links. */
  protected readonly siteHref = computed(() => {
    const w = this.card().website.trim();
    return /^https?:\/\//i.test(w) ? w : null;
  });
}
