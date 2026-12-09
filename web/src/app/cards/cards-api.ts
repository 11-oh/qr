import { Injectable } from '@angular/core';
import { CardData, CardKind } from './card-model';

export interface Created {
  id: string;
  url: string;
  manageToken: string;
}

interface ApiCard {
  id: string;
  kind: CardKind;
  name: string;
  title: string;
  phone: string;
  email: string;
  website: string;
  toName: string;
  message: string;
  fromName: string;
  hasPhoto: boolean;
  hasLogo: boolean;
}

const OFFLINE = "Couldn't connect. Check your internet connection and try again.";

/** Talks to /api/cards. Failures throw Error(message) with the API's own text when it sent one. */
@Injectable({ providedIn: 'root' })
export class CardsApi {
  async create(fields: Record<string, string>, photo?: File | null, logo?: File | null): Promise<Created> {
    const form = new FormData();
    for (const [k, v] of Object.entries(fields)) form.append(k, v);
    if (photo) form.append('photo', photo);
    if (logo) form.append('logo', logo);
    const res = await this.send('/api/cards', { method: 'POST', body: form });
    if (!res.ok) throw new Error(await this.errorText(res));
    return (await res.json()) as Created;
  }

  async get(id: string): Promise<CardData | null> {
    const res = await this.send(`/api/cards/${encodeURIComponent(id)}`, {});
    if (res.status === 404) return null;
    if (!res.ok) throw new Error(await this.errorText(res));
    const c = (await res.json()) as ApiCard;
    const base = `/api/cards/${encodeURIComponent(c.id)}`;
    return {
      id: c.id, kind: c.kind, name: c.name, title: c.title, phone: c.phone, email: c.email, website: c.website,
      toName: c.toName, message: c.message, fromName: c.fromName,
      photoUrl: c.hasPhoto ? `${base}/photo` : undefined,
      logoUrl: c.hasLogo ? `${base}/logo` : undefined,
    };
  }

  async remove(id: string, token: string): Promise<boolean> {
    const res = await this.send(`/api/cards/${encodeURIComponent(id)}`, { method: 'DELETE', headers: { 'X-Manage-Token': token } });
    if (res.ok) return true;
    if (res.status === 404) return false; // wrong token or no such card: the link is no good
    throw new Error(await this.errorText(res)); // rate limit, server trouble: the link may still be fine
  }

  async report(id: string, reason: string): Promise<boolean> {
    const form = new FormData();
    form.append('reason', reason);
    const res = await this.send(`/api/cards/${encodeURIComponent(id)}/report`, { method: 'POST', body: form });
    if (res.status === 400 || res.status === 429) throw new Error(await this.errorText(res));
    return res.ok;
  }

  private async send(url: string, init: RequestInit): Promise<Response> {
    try {
      return await fetch(url, init);
    } catch {
      throw new Error(OFFLINE);
    }
  }

  private async errorText(res: Response): Promise<string> {
    try {
      const body = (await res.json()) as { error?: string };
      if (body.error) return body.error;
    } catch {
      /* fall through */
    }
    return `Something went wrong (${res.status}). Please try again.`;
  }
}
