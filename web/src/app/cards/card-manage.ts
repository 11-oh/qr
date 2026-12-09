import { Component, DestroyRef, inject, signal } from '@angular/core';
import { Meta } from '@angular/platform-browser';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { CardData } from './card-model';
import { CardView } from './card-view';
import { CardsApi } from './cards-api';

type State = 'loading' | 'ready' | 'confirm' | 'deleting' | 'deleted' | 'invalid';

/**
 * Where a creator deletes their card. The private token lives in the URL fragment (after #), which browsers never
 * send to the server. A wrong token and an unknown card look exactly the same, so nothing can be probed.
 */
@Component({
  selector: 'app-card-manage',
  imports: [CardView, RouterLink],
  styleUrl: './cards.css',
  template: `
    <main class="page public">
      @switch (state()) {
        @case ('loading') { <p class="status">Loading…</p> }
        @case ('invalid') {
          <header><h1>That link is no longer valid</h1>
            <p>Check that you copied the whole manage link, including the part after the #.</p></header>
        }
        @case ('deleted') {
          <header><h1>Your card has been deleted</h1>
            <p>The link and QR code no longer work.</p>
            <p><a routerLink="/cards">Make another card</a></p></header>
        }
        @default {
          <header><h1>Manage your card</h1></header>
          @if (card(); as c) { <app-card-view [card]="c" /> }
          <section class="panel warn">
            @if (state() === 'ready') {
              <p>Deleting removes the card and its QR code for good. This can't be undone.</p>
              <button type="button" class="delete-open" (click)="state.set('confirm')">Delete this card</button>
            } @else {
              <p><strong>Are you sure?</strong> Anyone with the link will no longer see this card.</p>
              <button type="button" class="delete-confirm" [disabled]="state() === 'deleting'" (click)="remove()">Yes, delete it</button>
              <button type="button" class="delete-cancel" [disabled]="state() === 'deleting'" (click)="state.set('ready')">Keep it</button>
            }
          </section>
        }
      }
    </main>
  `,
})
export class CardManage {
  private readonly api = inject(CardsApi);
  private readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id') ?? '';
  private readonly token = location.hash.replace(/^#/, '');

  protected readonly state = signal<State>('loading');
  protected readonly card = signal<CardData | null>(null);

  constructor() {
    const meta = inject(Meta);
    meta.addTag({ name: 'robots', content: 'noindex' });
    inject(DestroyRef).onDestroy(() => meta.removeTag('name="robots"'));
    void this.load();
  }

  private async load() {
    if (!this.token) { this.state.set('invalid'); return; }
    try {
      const c = await this.api.get(this.id);
      this.card.set(c);
      this.state.set(c ? 'ready' : 'invalid');
    } catch {
      this.state.set('invalid');
    }
  }

  protected async remove() {
    if (this.state() === 'deleting') return;
    this.state.set('deleting');
    try {
      const ok = await this.api.remove(this.id, this.token);
      if (ok) { this.card.set(null); this.state.set('deleted'); } else this.state.set('invalid');
    } catch {
      this.state.set('invalid');
    }
  }
}
