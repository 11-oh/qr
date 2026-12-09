import { TestBed, ComponentFixture } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { CardData } from './card-model';
import { CardManage } from './card-manage';
import { CardNew } from './card-new';
import { CardPublished } from './card-published';
import { CardView } from './card-view';
import { CardsApi } from './cards-api';
import { CardResults } from './card-results';

const ID = 'abcdefghijkl';
const card: CardData = { id: ID, kind: 'business', name: 'Jane', title: '', phone: '', email: '', website: '', toName: '', message: '', fromName: '' };

describe('CardsApi.remove failure handling', () => {
  let fetchMock: ReturnType<typeof vi.fn>;
  beforeEach(() => { fetchMock = vi.fn(); vi.stubGlobal('fetch', fetchMock); });
  afterEach(() => vi.unstubAllGlobals());

  it.each([429, 500, 503])('remove_throws_a_retryable_error_for_%s_instead_of_saying_false', async (status) => {
    fetchMock.mockResolvedValueOnce(new Response(JSON.stringify({ error: 'Too many requests' }), { status }));
    await expect(TestBed.inject(CardsApi).remove(ID, 'tok')).rejects.toThrow();
  });

  it('remove_still_returns_false_for_a_404', async () => {
    fetchMock.mockResolvedValueOnce(new Response(JSON.stringify({ error: 'x' }), { status: 404 }));
    expect(await TestBed.inject(CardsApi).remove(ID, 'tok')).toBe(false);
  });
});

describe('CardManage keeps the link when a delete fails', () => {
  async function setup(remove: () => Promise<boolean>, get: () => Promise<CardData | null> = async () => card) {
    history.replaceState(null, '', `/manage/${ID}#tok123`);
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: CardsApi, useValue: { get: vi.fn(get), remove: vi.fn(remove) } },
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: ID }) } } },
      ],
    });
    const f = TestBed.createComponent(CardManage);
    f.detectChanges();
    await f.whenStable();
    f.detectChanges();
    return f;
  }
  const el = (f: ComponentFixture<CardManage>) => f.nativeElement as HTMLElement;
  const click = async (f: ComponentFixture<CardManage>, sel: string) => {
    (el(f).querySelector(sel) as HTMLButtonElement).click();
    await f.whenStable();
    f.detectChanges();
  };
  afterEach(() => history.replaceState(null, '', '/'));

  it('a_failed_delete_shows_a_retry_message_and_not_invalid_link', async () => {
    const f = await setup(async () => { throw new Error('Too many requests from this address. Please try again later.'); });
    await click(f, 'button.delete-open');
    await click(f, 'button.delete-confirm');
    expect(el(f).textContent).not.toContain('no longer valid');
    expect(el(f).querySelector('[role=alert]')?.textContent).toContain('Too many requests');
    expect(el(f).querySelector('button.delete-confirm')).not.toBeNull(); // can try again
  });

  it('retrying_after_a_failure_can_succeed', async () => {
    const remove = vi.fn().mockRejectedValueOnce(new Error('network')).mockResolvedValueOnce(true);
    const f = await setup(remove);
    await click(f, 'button.delete-open');
    await click(f, 'button.delete-confirm');
    await click(f, 'button.delete-confirm');
    expect(el(f).textContent).toContain('Your card has been deleted');
  });

  it('a_failed_load_offers_a_retry_instead_of_invalid_link', async () => {
    const get = vi.fn().mockRejectedValueOnce(new Error('network')).mockResolvedValueOnce(card);
    const f = await setup(async () => true, get);
    expect(el(f).textContent).not.toContain('no longer valid');
    await click(f, 'button.retry');
    expect(el(f).querySelector('app-card-view')).not.toBeNull();
  });
});

describe('Manage token survives blocked storage', () => {
  it('card_new_keeps_the_result_in_memory_when_session_storage_throws', async () => {
    const create = vi.fn(async () => ({ id: ID, url: `/c/${ID}`, manageToken: 'tok' }));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: CardsApi, useValue: { create } },
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ kind: 'birthday' }) } } },
      ],
    });
    vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => { throw new DOMException('blocked', 'SecurityError'); });
    const f = TestBed.createComponent(CardNew);
    f.detectChanges();
    const el = f.nativeElement as HTMLElement;
    const msg = el.querySelector('textarea[name=message]') as HTMLTextAreaElement;
    msg.value = 'Hi';
    msg.dispatchEvent(new Event('input'));
    const box = el.querySelector('input.notice') as HTMLInputElement;
    box.checked = true;
    box.dispatchEvent(new Event('change'));
    f.detectChanges();
    (el.querySelector('button.publish') as HTMLButtonElement).click();
    await f.whenStable();
    expect(TestBed.inject(CardResults).get(ID)).toEqual({ id: ID, manageToken: 'tok' });
    vi.restoreAllMocks();
  });

  it('published_page_reads_the_in_memory_result_when_storage_has_nothing', () => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: CardsApi, useValue: { get: vi.fn(async () => card) } },
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: ID }) } } },
      ],
    });
    TestBed.inject(CardResults).set({ id: ID, manageToken: 'memtok' });
    const f = TestBed.createComponent(CardPublished);
    f.detectChanges();
    expect((f.nativeElement.querySelector('input.manage-link') as HTMLInputElement).value).toContain('#memtok');
  });
});

describe('CardNew limits count characters as people see them', () => {
  function setup(kind: string) {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: CardsApi, useValue: { create: vi.fn() } },
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ kind }) } } },
      ],
    });
    const f = TestBed.createComponent(CardNew);
    f.detectChanges();
    return f;
  }
  const el = (f: ComponentFixture<CardNew>) => f.nativeElement as HTMLElement;
  function type(f: ComponentFixture<CardNew>, sel: string, value: string) {
    const i = el(f).querySelector(sel) as HTMLInputElement | HTMLTextAreaElement;
    i.value = value;
    i.dispatchEvent(new Event('input'));
    f.detectChanges();
  }
  function tick(f: ComponentFixture<CardNew>) {
    const box = el(f).querySelector('input.notice') as HTMLInputElement;
    box.checked = true;
    box.dispatchEvent(new Event('change'));
    f.detectChanges();
  }
  const publish = (f: ComponentFixture<CardNew>) => el(f).querySelector('button.publish') as HTMLButtonElement;

  it('the_fields_have_no_maxlength_that_counts_utf16_units', () => {
    const f = setup('birthday');
    expect(el(f).querySelector('textarea[name=message]')?.hasAttribute('maxlength')).toBe(false);
    expect(el(f).querySelector('input[name=toName]')?.hasAttribute('maxlength')).toBe(false);
  });

  it('three_hundred_emoji_fit_in_a_500_character_message', () => {
    const f = setup('birthday');
    tick(f);
    type(f, 'textarea[name=message]', '🎉'.repeat(300)); // 600 UTF-16 units
    expect(publish(f).disabled).toBe(false);
    expect(el(f).querySelector('.counter')?.textContent).toContain('300 / 500');
  });

  it('five_hundred_and_one_characters_disable_publish_and_say_why', () => {
    const f = setup('birthday');
    tick(f);
    type(f, 'textarea[name=message]', '🎉'.repeat(501));
    expect(publish(f).disabled).toBe(true);
    expect(el(f).querySelector('.counter')?.textContent).toContain('501 / 500');
    expect(el(f).querySelector('.counter')?.classList.contains('over')).toBe(true);
  });

  it('a_business_name_over_80_characters_disables_publish', () => {
    const f = setup('business');
    tick(f);
    type(f, 'input[name=name]', 'a'.repeat(81));
    expect(publish(f).disabled).toBe(true);
    type(f, 'input[name=name]', 'a'.repeat(80));
    expect(publish(f).disabled).toBe(false);
  });

  it('decomposed_accents_count_once', () => {
    const f = setup('birthday');
    tick(f);
    type(f, 'textarea[name=message]', 'é'.repeat(400));
    expect(publish(f).disabled).toBe(false);
  });
});

describe('CardView safety and spec details', () => {
  const base: CardData = { kind: 'business', name: 'x', title: '', phone: '', email: '', website: '', toName: '', message: '', fromName: '' };
  function render(c: CardData) {
    const f = TestBed.createComponent(CardView);
    f.componentRef.setInput('card', c);
    f.detectChanges();
    return f.nativeElement as HTMLElement;
  }

  it('the_website_link_is_nofollow_ugc', () => {
    const el = render({ ...base, website: 'https://example.com' });
    const rel = el.querySelector('a[href="https://example.com"]')!.getAttribute('rel')!;
    for (const token of ['noopener', 'noreferrer', 'nofollow', 'ugc']) expect(rel).toContain(token);
  });

  it.each(['a@b.com?cc=x@evil.com', 'a@b.com&bcc=x@evil.com', 'a@b.com/path', 'not an email'])(
    'an_email_that_could_add_mailto_parameters_is_shown_but_not_linked_(%s)',
    (email) => {
      const el = render({ ...base, email });
      expect(el.querySelector('a[href^="mailto:"]')).toBeNull();
    },
  );

  it('a_normal_email_is_linked', () => {
    expect(render({ ...base, email: 'jane@example.com' }).querySelector('a[href="mailto:jane@example.com"]')).not.toBeNull();
  });

  it('user_text_is_direction_aware', () => {
    const el = render({ ...base, kind: 'birthday', toName: 'שלום', message: 'مرحبا', fromName: 'x' });
    expect(el.querySelector('.message')?.getAttribute('dir')).toBe('auto');
    expect(el.querySelector('.to')?.getAttribute('dir')).toBe('auto');
    const biz = render({ ...base, name: 'שלום', title: 't' });
    expect(biz.querySelector('.name')?.getAttribute('dir')).toBe('auto');
  });
});

describe('CardPublished logo in the QR code', () => {
  function setup(logoUrl?: string, kind: CardData['kind'] = 'business') {
    sessionStorage.setItem(`ecard-result-${ID}`, JSON.stringify({ id: ID, manageToken: 'tok' }));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: CardsApi, useValue: { get: vi.fn(async () => ({ ...card, kind, logoUrl })) } },
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: ID }) } } },
      ],
    });
    const f = TestBed.createComponent(CardPublished);
    f.detectChanges();
    return f;
  }
  afterEach(() => sessionStorage.clear());

  it('offers_the_logo_option_only_when_the_card_has_a_logo', async () => {
    const f = setup(`/api/cards/${ID}/logo`);
    await f.whenStable();
    f.detectChanges();
    expect(f.nativeElement.querySelector('input.with-logo')).not.toBeNull();
    TestBed.resetTestingModule();
    const g = setup(undefined);
    await g.whenStable();
    g.detectChanges();
    expect(g.nativeElement.querySelector('input.with-logo')).toBeNull();
  });

  it('ticking_it_adds_withLogo_to_the_preview_and_the_downloads', async () => {
    const f = setup(`/api/cards/${ID}/logo`);
    await f.whenStable();
    f.detectChanges();
    const el = f.nativeElement as HTMLElement;
    expect(el.querySelector('img.qr')!.getAttribute('src')).not.toContain('withLogo');
    const box = el.querySelector('input.with-logo') as HTMLInputElement;
    box.checked = true;
    box.dispatchEvent(new Event('change'));
    f.detectChanges();
    expect(el.querySelector('img.qr')!.getAttribute('src')).toContain('withLogo=true');
    for (const a of Array.from(el.querySelectorAll('a.download'))) expect(a.getAttribute('href')).toContain('withLogo=true');
  });
});
