import { inject, Injectable, signal } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';

/** What this server has switched on. Anything we cannot confirm counts as off. */
@Injectable({ providedIn: 'root' })
export class Features {
  readonly ecards = signal(false);
  private loading?: Promise<void>;

  load(): Promise<void> {
    return (this.loading ??= this.fetchFeatures());
  }

  private async fetchFeatures(): Promise<void> {
    try {
      const response = await fetch('/api/features');
      this.ecards.set(response.ok && (await response.json()).ecards === true);
    } catch {
      this.ecards.set(false);
    }
  }
}

export const ecardsOnly: CanActivateFn = async () => {
  const features = inject(Features);
  const router = inject(Router);
  await features.load();
  return features.ecards() || router.parseUrl('/');
};
