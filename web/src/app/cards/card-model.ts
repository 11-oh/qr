export type CardKind = 'business' | 'birthday' | 'anniversary' | 'getwell' | 'congrats';

export interface CardData {
  id?: string;
  kind: CardKind;
  name: string;
  title: string;
  phone: string;
  email: string;
  website: string;
  toName: string;
  message: string;
  fromName: string;
  photoUrl?: string;
  logoUrl?: string;
}

export interface Template {
  kind: CardKind;
  label: string;
  blurb: string;
  palette: { bg: string; fg: string; accent: string };
}

export const TEMPLATES: Template[] = [
  { kind: 'business', label: 'Business card', blurb: 'Your name, details, photo and logo, with a save-contact button.',
    palette: { bg: '#ffffff', fg: '#1b1f24', accent: '#0f6e6e' } },
  { kind: 'birthday', label: 'Birthday', blurb: 'Balloons and confetti.',
    palette: { bg: '#fff3d6', fg: '#3a2a05', accent: '#ff5c8a' } },
  { kind: 'anniversary', label: 'Anniversary', blurb: 'Two rings, warm and golden.',
    palette: { bg: '#f6efe6', fg: '#3b2f1e', accent: '#c9a227' } },
  { kind: 'getwell', label: 'Get well soon', blurb: 'Fresh flowers and a bright note.',
    palette: { bg: '#e8f6ee', fg: '#173a28', accent: '#3aa76d' } },
  { kind: 'congrats', label: 'Congratulations', blurb: 'Streamers and stars.',
    palette: { bg: '#eaf0ff', fg: '#16204a', accent: '#4a63e7' } },
];

/** Field limits, matching the API. Counted in characters as a person sees them. */
export const LIMITS = { name: 80, title: 80, phone: 30, email: 120, website: 200, toName: 60, fromName: 60, message: 500 } as const;

export function graphemeCount(text: string): number {
  const Segmenter = (Intl as unknown as { Segmenter?: new (l?: string, o?: { granularity: string }) => { segment(s: string): Iterable<unknown> } }).Segmenter;
  if (Segmenter) {
    let n = 0;
    for (const _ of new Segmenter(undefined, { granularity: 'grapheme' }).segment(text)) n++;
    return n;
  }
  return Array.from(text).length;
}

export function isGreeting(kind: CardKind): boolean {
  return kind !== 'business';
}

export function templateFor(kind: CardKind): Template {
  return TEMPLATES.find((t) => t.kind === kind) ?? TEMPLATES[0];
}
