import { Component, DestroyRef, inject, signal } from '@angular/core';
import { Meta } from '@angular/platform-browser';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { CardData } from './card-model';
import { CardView } from './card-view';
import { CardsApi } from './cards-api';

type State = 'loading' | 'ready' | 'confirm' | 'deleting' | 'deleted' | 'invalid' | 'loadfailed';

/**
 * Where a creator deletes their card. The private token lives in the URL fragment (after #), which browsers never
 * send to the server. A wrong token and an unknown card look exactly the same, so nothing can be probed.
 * Only a real "not found" means the link is bad: a busy server or a dropped connection says "try again" and keeps
 * the link usable.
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
        @case ('loadfailed') {
          <header><h1>We couldn't load your card</h1>
            <p>This is usually a connection problem. Your link is fine, so try again.</p>
            <p><button type="button" class="retry" (click)="load()">Try again</button></p></header>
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
            @if (problem()) { <p class="form-error" role="alert">{{ problem() }}</p> }
            @if (state() === 'ready') {
              <p>Deleting removes the card and its QR code for good. This can't be undone.</p>
              <button type="button" class="delete-open danger" (click)="state.set('confirm')">Delete this card</button>
            } @else {
              <p><strong>Are you sure?</strong> Anyone with the link will no longer see this card.</p>
              <button type="button" class="delete-confirm danger" [disabled]="state() === 'deleting'" (click)="remove()">Yes, delete it</button>
              <button type="button" class="delete-cancel" [disabled]="state() === 'deleting'" (click)="cancel()">Keep it</button>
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
  protected readonly problem = signal('');

  constructor() {
    const meta = inject(Meta);
    meta.addTag({ name: 'robots', content: 'noindex' });
    inject(DestroyRef).onDestroy(() => meta.removeTag('name="robots"'));
    void this.load();
  }

  protected async load() {
    if (!this.token) { this.state.set('invalid'); return; }
    this.state.set('loading');
    try {
      const c = await this.api.get(this.id);
      this.card.set(c);
      this.state.set(c ? 'ready' : 'invalid');
    } catch {
      this.state.set('loadfailed');
    }
  }

  protected cancel() {
    this.problem.set('');
    this.state.set('ready');
  }

  protected async remove() {
    if (this.state() === 'deleting') return;
    this.state.set('deleting');
    this.problem.set('');
    try {
      const ok = await this.api.remove(this.id, this.token);
      if (ok) { this.card.set(null); this.state.set('deleted'); } else this.state.set('invalid');
    } catch (e) {
      // The link may still be fine: keep it usable and let the creator try again.
      this.problem.set((e instanceof Error ? e.message : 'Something went wrong.') + ' Your card has not been deleted. Please try again.');
      this.state.set('confirm');
    }
  }
}
