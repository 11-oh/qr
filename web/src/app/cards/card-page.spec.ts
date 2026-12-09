import { TestBed, ComponentFixture } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { CardData } from './card-model';
import { CardPage } from './card-page';
import { CardsApi } from './cards-api';

const ID = 'abcdefghijkl';
const base: CardData = { id: ID, kind: 'business', name: 'Jane', title: '', phone: '', email: '', website: '', toName: '', message: '', fromName: '' };

describe('CardPage', () => {
  let get: ReturnType<typeof vi.fn>;
  let report: ReturnType<typeof vi.fn>;

  async function setup(card: CardData | null) {
    get = vi.fn(async () => card);
    report = vi.fn(async () => true);
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: CardsApi, useValue: { get, report } },
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: ID }) } } },
      ],
    });
    const fixture = TestBed.createComponent(CardPage);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture;
  }
  const el = (f: ComponentFixture<CardPage>) => f.nativeElement as HTMLElement;
  const robots = () => document.head.querySelector('meta[name="robots"]');

  afterEach(() => document.head.querySelectorAll('meta[name="robots"]').forEach((m) => m.remove()));

  it.each(['business', 'birthday', 'anniversary', 'getwell', 'congrats'] as const)('loads_and_shows_a_%s_card', async (kind) => {
    const f = await setup({ ...base, kind, name: 'Jane', message: 'Hello' });
    expect(get).toHaveBeenCalledWith(ID);
    expect(el(f).querySelector('app-card-view')).not.toBeNull();
    expect(el(f).querySelector('a.make-your-own')?.getAttribute('href')).toBe('/cards');
  });

  it('Save_contact_only_for_business', async () => {
    const biz = await setup({ ...base });
    expect(el(biz).querySelector('a.save-contact')?.getAttribute('href')).toBe(`/api/cards/${ID}/contact.vcf`);
    TestBed.resetTestingModule();
    const greeting = await setup({ ...base, kind: 'birthday', message: 'Hi' });
    expect(el(greeting).querySelector('a.save-contact')).toBeNull();
  });

  it('Missing_card_shows_unavailable_page', async () => {
    const f = await setup(null);
    expect(el(f).textContent).toContain("This card isn't available");
    expect(el(f).querySelector('app-card-view')).toBeNull();
  });

  it('noindex_meta_is_added_while_shown_and_removed_on_leave', async () => {
    const f = await setup({ ...base });
    expect(robots()?.getAttribute('content')).toBe('noindex');
    f.destroy();
    expect(robots()).toBeNull();
  });

  it('report_flow_sends_the_reason', async () => {
    const f = await setup({ ...base });
    (el(f).querySelector('button.report-open') as HTMLButtonElement).click();
    f.detectChanges();
    const box = el(f).querySelector('textarea.report-reason') as HTMLTextAreaElement;
    box.value = 'Spam';
    box.dispatchEvent(new Event('input'));
    f.detectChanges();
    (el(f).querySelector('button.report-send') as HTMLButtonElement).click();
    await f.whenStable();
    f.detectChanges();
    expect(report).toHaveBeenCalledWith(ID, 'Spam');
    expect(el(f).textContent).toMatch(/thanks/i);
  });

  it('report_needs_a_reason', async () => {
    const f = await setup({ ...base });
    (el(f).querySelector('button.report-open') as HTMLButtonElement).click();
    f.detectChanges();
    expect((el(f).querySelector('button.report-send') as HTMLButtonElement).disabled).toBe(true);
    expect(report).not.toHaveBeenCalled();
  });

  it('Html_in_message_is_text_on_the_public_page', async () => {
    const evil = '<script>alert(1)</script><b>bold</b>';
    const f = await setup({ ...base, kind: 'birthday', message: evil });
    expect(el(f).querySelector('script')).toBeNull();
    expect(el(f).querySelector('b')).toBeNull();
    expect(el(f).textContent).toContain(evil);
  });
});
