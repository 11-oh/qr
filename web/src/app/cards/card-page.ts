import { Component, DestroyRef, inject, signal } from '@angular/core';
import { Meta } from '@angular/platform-browser';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { CardData } from './card-model';
import { CardView } from './card-view';
import { CardsApi } from './cards-api';

/** The page a recipient sees after scanning the QR code or opening the link. */
@Component({
  selector: 'app-card-page',
  imports: [CardView, RouterLink],
  styleUrl: './cards.css',
  template: `
    <main class="page public">
      @if (state() === 'loading') {
        <p class="status">Loading…</p>
      } @else if (state() === 'missing' || !card()) {
        <header><h1>This card isn't available</h1>
          <p>It may have been removed, or the link may be wrong.</p></header>
      } @else {
        <app-card-view [card]="card()!" />

        <div class="actions">
          @if (card()!.kind === 'business') {
            <a class="save-contact button" [href]="'/api/cards/' + id + '/contact.vcf'">Save contact</a>
          }
          <a class="make-your-own" routerLink="/cards">Make your own</a>
        </div>

        <section class="report">
          @if (reported()) {
            <p role="status">Thanks. We'll take a look.</p>
          } @else if (!reporting()) {
            <button type="button" class="report-open link" (click)="reporting.set(true)">Report this card</button>
          } @else {
            <label><span>Why are you reporting this card?</span>
              <textarea class="report-reason" rows="3" maxlength="300" [value]="reason()" (input)="reason.set($any($event.target).value)"></textarea></label>
            @if (reportError()) { <p class="form-error" role="alert">{{ reportError() }}</p> }
            <button type="button" class="report-send" [disabled]="!reason().trim() || sending()" (click)="send()">Send report</button>
            <button type="button" class="link" (click)="reporting.set(false)">Cancel</button>
          }
        </section>
      }
    </main>
  `,
})
export class CardPage {
  private readonly api = inject(CardsApi);
  protected readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id') ?? '';

  protected readonly state = signal<'loading' | 'ready' | 'missing'>('loading');
  protected readonly card = signal<CardData | null>(null);
  protected readonly reporting = signal(false);
  protected readonly reason = signal('');
  protected readonly sending = signal(false);
  protected readonly reported = signal(false);
  protected readonly reportError = signal('');

  constructor() {
    // Cards are private-by-link: keep them out of search engines.
    const meta = inject(Meta);
    meta.addTag({ name: 'robots', content: 'noindex' });
    inject(DestroyRef).onDestroy(() => meta.removeTag('name="robots"'));
    void this.load();
  }

  private async load() {
    try {
      const c = await this.api.get(this.id);
      this.card.set(c);
      this.state.set(c ? 'ready' : 'missing');
    } catch {
      this.state.set('missing');
    }
  }

  protected async send() {
    if (this.sending() || !this.reason().trim()) return;
    this.sending.set(true);
    this.reportError.set('');
    try {
      const ok = await this.api.report(this.id, this.reason().trim());
      if (ok) this.reported.set(true); else this.reportError.set("That card isn't available any more.");
    } catch (e) {
      this.reportError.set(e instanceof Error ? e.message : 'Something went wrong. Please try again.');
    } finally {
      this.sending.set(false);
    }
  }
}
