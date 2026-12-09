import { Component, computed, effect, signal } from '@angular/core';
import { ThemeToggle } from './theme-toggle';

type Format = 'png' | 'svg';
type Ecc = 'L' | 'M' | 'Q' | 'H';

@Component({
  selector: 'app-root',
  imports: [ThemeToggle],
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {
  protected readonly text = signal('https://example.com');
  protected readonly format = signal<Format>('png');
  protected readonly size = signal(10);
  protected readonly dark = signal('#000000');
  protected readonly light = signal('#ffffff');
  protected readonly ecc = signal<Ecc>('M');

  protected readonly error = signal<string | null>(null);

  // Debounced copy of the text so we don't call the API on every keystroke.
  private readonly debouncedText = signal(this.text());

  constructor() {
    effect((onCleanup) => {
      const value = this.text();
      const handle = setTimeout(() => this.debouncedText.set(value), 300);
      onCleanup(() => clearTimeout(handle));
    });
  }

  private query(download: boolean): string {
    const params = new URLSearchParams({
      text: this.debouncedText(),
      format: this.format(),
      size: String(this.size()),
      dark: this.dark().replace('#', ''),
      light: this.light().replace('#', ''),
      ecc: this.ecc(),
    });
    if (download) params.set('download', 'true');
    return `/api/qr?${params.toString()}`;
  }

  protected readonly previewUrl = computed(() =>
    this.debouncedText().trim() ? this.query(false) : null,
  );
  protected readonly downloadUrl = computed(() =>
    this.debouncedText().trim() ? this.query(true) : null,
  );

  protected onInput(signalRef: { set(v: string): void }, event: Event) {
    signalRef.set((event.target as HTMLInputElement).value);
  }

  protected setSize(event: Event) {
    this.size.set(Number((event.target as HTMLInputElement).value));
  }

  protected onLoad() {
    this.error.set(null);
  }

  protected async onError() {
    const url = this.previewUrl();
    if (!url) return;
    try {
      const res = await fetch(url);
      const body = await res.json();
      this.error.set(body.error ?? 'Could not generate the QR code.');
    } catch {
      this.error.set('Could not reach the QR code service. Is the API running?');
    }
  }
}
