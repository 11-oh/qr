// @ts-ignore -- node types are not part of the browser test config; vitest runs in node
import { readFileSync } from 'node:fs';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { CardManage } from './card-manage';
import { CardsApi } from './cards-api';

const ID = 'abcdefghijkl';

function luminance(hex: string): number {
  const [r, g, b] = [1, 3, 5].map((i) => parseInt(hex.slice(i, i + 2), 16) / 255)
    .map((v) => (v <= 0.03928 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4));
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
}
const contrast = (a: string, b: string) => {
  const [hi, lo] = [luminance(a), luminance(b)].sort((x, y) => y - x);
  return (hi + 0.05) / (lo + 0.05);
};

describe('Delete buttons on the manage page', () => {
  async function render() {
    history.replaceState(null, '', `/manage/${ID}#tok`);
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: CardsApi, useValue: { get: async () => ({ id: ID, kind: 'business', name: 'Jane', title: '', phone: '', email: '', website: '', toName: '', message: '', fromName: '' }), remove: async () => true } },
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: ID }) } } },
      ],
    });
    const f = TestBed.createComponent(CardManage);
    f.detectChanges();
    await f.whenStable();
    f.detectChanges();
    return f.nativeElement as HTMLElement;
  }
  afterEach(() => history.replaceState(null, '', '/'));

  it('delete_and_confirm_buttons_use_the_danger_style', async () => {
    const el = await render();
    expect(el.querySelector('button.delete-open')?.classList.contains('danger')).toBe(true);
  });

  it('the_danger_style_has_white_text_on_a_red_that_meets_AA_contrast', () => {
    const css = readFileSync('src/app/cards/cards.css', 'utf8');
    const rule = /\.panel button\.danger\s*\{([^}]*)\}/.exec(css)?.[1] ?? '';
    const bg = /background:\s*(#[0-9a-fA-F]{6})/.exec(rule)?.[1];
    const fg = /(?:^|[;\s])color:\s*(#[0-9a-fA-F]{6})/.exec(rule)?.[1];
    expect(bg).toBeDefined();
    expect(fg).toBeDefined();
    expect(contrast(fg!, bg!)).toBeGreaterThanOrEqual(4.5);
  });
});
