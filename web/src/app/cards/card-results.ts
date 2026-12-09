import { Injectable } from '@angular/core';

export interface StoredResult { id: string; manageToken: string }

/**
 * Keeps a new card's private manage token in memory too. sessionStorage is the main copy (it survives a refresh),
 * but browsers can block it, and without this the creator would never see the only way to delete their card.
 */
@Injectable({ providedIn: 'root' })
export class CardResults {
  private readonly results = new Map<string, StoredResult>();

  set(result: StoredResult) { this.results.set(result.id, result); }
  get(id: string): StoredResult | null { return this.results.get(id) ?? null; }
}
