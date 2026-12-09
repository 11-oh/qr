import { TestBed } from '@angular/core/testing';
import { CardView } from './card-view';
import { CardData, TEMPLATES } from './card-model';

const base: CardData = {
  kind: 'business', name: '', title: '', phone: '', email: '', website: '', toName: '', message: '', fromName: '',
};

function render(card: CardData) {
  const fixture = TestBed.createComponent(CardView);
  fixture.componentRef.setInput('card', card);
  fixture.detectChanges();
  return fixture.nativeElement as HTMLElement;
}

describe('CardView', () => {
  it('business_card_shows_its_fields_with_call_email_and_website_links', () => {
    const el = render({
      ...base, name: 'Jane Smith', title: 'Engineer', phone: '(816) 555-0100', email: 'jane@example.com',
      website: 'https://example.com', photoUrl: '/p.png', logoUrl: '/l.png',
    });
    expect(el.textContent).toContain('Jane Smith');
    expect(el.textContent).toContain('Engineer');
    expect(el.querySelector('a[href="tel:+8165550100"], a[href^="tel:"]')?.textContent).toContain('(816) 555-0100');
    expect(el.querySelector('a[href^="tel:"]')?.getAttribute('href')).toBe('tel:8165550100');
    expect(el.querySelector('a[href="mailto:jane@example.com"]')).not.toBeNull();
    const site = el.querySelector('a[href="https://example.com"]')!;
    expect(site.getAttribute('target')).toBe('_blank');
    expect(site.getAttribute('rel')).toContain('noopener');
    expect(site.getAttribute('rel')).toContain('noreferrer');
    expect(el.querySelector('img.photo')?.getAttribute('src')).toBe('/p.png');
    expect(el.querySelector('img.logo')?.getAttribute('src')).toBe('/l.png');
  });

  it('business_card_omits_empty_fields', () => {
    const el = render({ ...base, name: 'Solo' });
    expect(el.querySelector('a')).toBeNull();
    expect(el.querySelector('img')).toBeNull();
  });

  it('phone_link_keeps_a_leading_plus_and_drops_punctuation', () => {
    const el = render({ ...base, name: 'x', phone: '+1 (816) 555-0100 ext 12' });
    expect(el.querySelector('a[href^="tel:"]')?.getAttribute('href')).toBe('tel:+18165550100');
  });

  it.each([
    ['birthday', 'app-birthday-art'],
    ['anniversary', 'app-anniversary-art'],
    ['getwell', 'app-getwell-art'],
    ['congrats', 'app-congrats-art'],
  ] as const)('%s_card_shows_its_art_and_to_message_from', (kind, art) => {
    const el = render({ ...base, kind, toName: 'Sam', message: 'Hello there', fromName: 'Alex' });
    expect(el.querySelector(art)).not.toBeNull();
    expect(el.querySelector('svg[aria-hidden="true"]')).not.toBeNull();
    expect(el.textContent).toContain('Sam');
    expect(el.textContent).toContain('Hello there');
    expect(el.textContent).toContain('Alex');
  });

  it('Message_with_script_tag_is_shown_as_text', () => {
    const evil = '<script>alert(1)</script><img src=x onerror=alert(2)>';
    const el = render({ ...base, kind: 'birthday', message: evil });
    expect(el.querySelector('script')).toBeNull();
    expect(el.querySelector('img[src="x"]')).toBeNull();
    expect(el.textContent).toContain('<script>alert(1)</script>');
  });

  it('message_line_breaks_are_kept', () => {
    const el = render({ ...base, kind: 'birthday', message: 'one\ntwo' });
    const p = el.querySelector('.message') as HTMLElement;
    expect(getComputedStyle(p).whiteSpace).toBe('pre-line');
  });

  it('a_website_that_is_not_http_is_not_linked', () => {
    const el = render({ ...base, name: 'x', website: 'javascript:alert(1)' });
    expect(el.querySelector('a[href^="javascript"]')).toBeNull();
  });
});

describe('TEMPLATES', () => {
  it('has_the_five_kinds_each_with_its_own_palette', () => {
    expect(TEMPLATES.map((t) => t.kind)).toEqual(['business', 'birthday', 'anniversary', 'getwell', 'congrats']);
    const bgs = TEMPLATES.map((t) => t.palette.bg);
    expect(new Set(bgs).size).toBe(5);
    const accents = TEMPLATES.map((t) => t.palette.accent);
    expect(new Set(accents).size).toBe(5);
    for (const t of TEMPLATES) {
      expect(t.label.length).toBeGreaterThan(0);
      expect(t.blurb.length).toBeGreaterThan(0);
    }
  });
});
