import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MAX_LOGO_BYTES } from '../qr/qr-page';
import { CardData, CardKind, TEMPLATES, isGreeting } from './card-model';
import { CardView } from './card-view';
import { CardsApi } from './cards-api';

const PICTURE_TYPES = ['image/png', 'image/jpeg'];

@Component({
  selector: 'app-card-new',
  imports: [CardView, RouterLink],
  styleUrl: './cards.css',
  templateUrl: './card-new.html',
})
export class CardNew {
  private readonly api = inject(CardsApi);
  private readonly router = inject(Router);

  protected readonly kind = signal<CardKind | null>(null);
  protected readonly label = computed(() => TEMPLATES.find((t) => t.kind === this.kind())?.label ?? '');
  protected readonly greeting = computed(() => { const k = this.kind(); return k !== null && isGreeting(k); });

  protected readonly name = signal('');
  protected readonly title = signal('');
  protected readonly phone = signal('');
  protected readonly email = signal('');
  protected readonly website = signal('');
  protected readonly toName = signal('');
  protected readonly message = signal('');
  protected readonly fromName = signal('');

  protected readonly photoFile = signal<File | null>(null);
  protected readonly logoFile = signal<File | null>(null);
  protected readonly photoPreview = signal<string | undefined>(undefined);
  protected readonly logoPreview = signal<string | undefined>(undefined);
  protected readonly photoError = signal('');
  protected readonly logoError = signal('');

  protected readonly accepted = signal(false);
  protected readonly busy = signal(false);
  protected readonly error = signal('');

  protected readonly preview = computed<CardData>(() => ({
    kind: this.kind() ?? 'business',
    name: this.name(), title: this.title(), phone: this.phone(), email: this.email(), website: this.website(),
    toName: this.toName(), message: this.message(), fromName: this.fromName(),
    photoUrl: this.photoPreview(), logoUrl: this.logoPreview(),
  }));

  protected readonly valid = computed(() =>
    this.kind() !== null && (this.greeting() ? this.message().trim().length > 0 : this.name().trim().length > 0));
  protected readonly canPublish = computed(() => this.valid() && this.accepted() && !this.busy());

  constructor() {
    const raw = inject(ActivatedRoute).snapshot.paramMap.get('kind');
    const known = TEMPLATES.find((t) => t.kind === raw);
    if (known) this.kind.set(known.kind);
    else void this.router.navigate(['/cards']);

    inject(DestroyRef).onDestroy(() => {
      for (const u of [this.photoPreview(), this.logoPreview()]) if (u) URL.revokeObjectURL(u);
    });
  }

  protected set(target: { set(v: string): void }, event: Event) {
    target.set((event.target as HTMLInputElement | HTMLTextAreaElement).value);
  }

  protected onFile(which: 'photo' | 'logo', event: Event) {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0] ?? null;
    const [fileSig, previewSig, errorSig] = which === 'photo'
      ? [this.photoFile, this.photoPreview, this.photoError]
      : [this.logoFile, this.logoPreview, this.logoError];

    const old = previewSig();
    if (old) URL.revokeObjectURL(old);
    fileSig.set(null);
    previewSig.set(undefined);
    errorSig.set('');
    if (!file) return;

    if (!PICTURE_TYPES.includes(file.type)) { errorSig.set('Choose a PNG or JPG image.'); return; }
    if (file.size > MAX_LOGO_BYTES) { errorSig.set('That image is over 1 MB. Choose a smaller one.'); return; }
    fileSig.set(file);
    previewSig.set(URL.createObjectURL(file));
  }

  protected async publish() {
    if (!this.canPublish()) return; // also blocks a second click while a request is in flight
    this.busy.set(true);
    this.error.set('');
    const fields: Record<string, string> = this.greeting()
      ? { kind: this.kind()!, toName: this.toName(), message: this.message(), fromName: this.fromName() }
      : { kind: this.kind()!, name: this.name(), title: this.title(), phone: this.phone(), email: this.email(), website: this.website() };
    try {
      const made = await this.api.create(fields, this.photoFile(), this.logoFile());
      try {
        // Kept for this tab only, so a refresh of the next page doesn't lose the one-time manage token.
        sessionStorage.setItem(`ecard-result-${made.id}`, JSON.stringify({ id: made.id, manageToken: made.manageToken }));
      } catch { /* storage blocked: the token is still shown once on the next page */ }
      await this.router.navigate(['/cards/published', made.id]);
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : 'Something went wrong. Please try again.');
    } finally {
      this.busy.set(false);
    }
  }
}
