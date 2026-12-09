import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MAX_WIDTH, MIN_WIDTH, SIZE_PRESETS } from '../qr/qr-page';
import { CardResults, StoredResult } from './card-results';
import { CardsApi } from './cards-api';

@Component({
  selector: 'app-card-published',
  imports: [RouterLink],
  styleUrl: './cards.css',
  templateUrl: './card-published.html',
})
export class CardPublished {
  protected readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id') ?? '';
  protected readonly presets = SIZE_PRESETS;
  protected readonly minWidth = MIN_WIDTH;
  protected readonly maxWidth = MAX_WIDTH;

  private readonly api = inject(CardsApi);
  protected readonly result = this.readResult() ?? inject(CardResults).get(this.id);
  protected readonly hasLogo = signal(false);
  protected readonly withLogo = signal(false);
  protected readonly cardLink = `${location.origin}/c/${this.id}`;
  protected readonly manageLink = this.result ? `${location.origin}/manage/${this.id}#${this.result.manageToken}` : '';

  protected readonly sizeChoice = signal<string>('512');
  protected readonly customWidth = signal(512);
  protected readonly saved = signal(false);
  protected readonly copied = signal('');

  protected readonly width = computed(() => {
    if (this.sizeChoice() !== 'custom') return Number(this.sizeChoice());
    const w = Math.round(Number(this.customWidth()));
    return Math.min(MAX_WIDTH, Math.max(MIN_WIDTH, Number.isFinite(w) ? w : MIN_WIDTH));
  });

  private readonly logoQuery = computed(() => (this.withLogo() ? '&withLogo=true' : ''));
  protected readonly qrSrc = computed(() => `/api/cards/${this.id}/qr?format=png&width=${this.width()}${this.logoQuery()}`);
  protected readonly pngDownload = computed(() => `/api/cards/${this.id}/qr?format=png&width=${this.width()}&download=true${this.logoQuery()}`);
  protected readonly svgDownload = computed(() => `/api/cards/${this.id}/qr?format=svg&download=true${this.logoQuery()}`);

  constructor() {
    if (this.result) {
      // A business card with a logo can carry it in the middle of its QR code.
      this.api.get(this.id).then((c) => this.hasLogo.set(c?.kind === 'business' && !!c.logoUrl), () => undefined);
      // The manage token is only in this browser tab, so warn before the tab is closed until it is saved.
      const warn = (e: BeforeUnloadEvent) => {
        if (this.saved()) return;
        e.preventDefault();
        e.returnValue = '';
      };
      window.addEventListener('beforeunload', warn);
      inject(DestroyRef).onDestroy(() => window.removeEventListener('beforeunload', warn));
    }
  }

  protected async copy(which: 'card' | 'manage', value: string) {
    try {
      await navigator.clipboard.writeText(value);
      this.copied.set(which);
    } catch {
      this.copied.set('');
    }
  }

  protected selectAll(event: Event) {
    (event.target as HTMLInputElement).select();
  }

  private readResult(): StoredResult | null {
    try {
      const raw = sessionStorage.getItem(`ecard-result-${this.id}`);
      if (!raw) return null;
      const v = JSON.parse(raw) as StoredResult;
      return v.id === this.id && typeof v.manageToken === 'string' && v.manageToken ? v : null;
    } catch {
      return null;
    }
  }
}
