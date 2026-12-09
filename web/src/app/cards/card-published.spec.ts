import { TestBed, ComponentFixture } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { CardPublished } from './card-published';

describe('CardPublished', () => {
  const ID = 'abcdefghijkl';

  function setup(stored = true) {
    sessionStorage.clear();
    if (stored) sessionStorage.setItem(`ecard-result-${ID}`, JSON.stringify({ id: ID, manageToken: 'tok123' }));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: ID }) } } },
      ],
    });
    const fixture = TestBed.createComponent(CardPublished);
    fixture.detectChanges();
    return fixture;
  }
  const el = (f: ComponentFixture<CardPublished>) => f.nativeElement as HTMLElement;

  it('shows_the_card_link_the_qr_image_and_the_manage_link_with_the_token_in_the_fragment', () => {
    const f = setup();
    expect(el(f).querySelector('input.card-link')?.getAttribute('value') ?? (el(f).querySelector('input.card-link') as HTMLInputElement).value)
      .toBe(`${location.origin}/c/${ID}`);
    expect((el(f).querySelector('img.qr') as HTMLImageElement).getAttribute('src')).toContain(`/api/cards/${ID}/qr`);
    const manage = el(f).querySelector('input.manage-link') as HTMLInputElement;
    expect(manage.value).toBe(`${location.origin}/manage/${ID}#tok123`);
    expect(el(f).textContent).toMatch(/only way to delete/i);
  });

  it('size_presets_change_the_qr_request_and_downloads_offer_svg_and_png', () => {
    const f = setup();
    const select = el(f).querySelector('select.size') as HTMLSelectElement;
    expect(Array.from(select.options).map((o) => o.textContent?.trim())).toEqual(
      expect.arrayContaining(['Small', 'Medium', 'Large', 'Print', 'Custom']),
    );
    select.value = '1024';
    select.dispatchEvent(new Event('change'));
    f.detectChanges();
    expect((el(f).querySelector('img.qr') as HTMLImageElement).getAttribute('src')).toContain('width=1024');
    const hrefs = Array.from(el(f).querySelectorAll('a.download')).map((a) => a.getAttribute('href'));
    expect(hrefs.some((h) => h!.includes('format=svg') && h!.includes('download=true'))).toBe(true);
    expect(hrefs.some((h) => h!.includes('format=png') && h!.includes('width=1024') && h!.includes('download=true'))).toBe(true);
  });

  it('Published_page_survives_a_refresh', () => {
    sessionStorage.clear();
    sessionStorage.setItem(`ecard-result-${ID}`, JSON.stringify({ id: ID, manageToken: 'tok123' }));
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: ID }) } } }],
    });
    const f = TestBed.createComponent(CardPublished);
    f.detectChanges();
    expect((f.nativeElement.querySelector('input.manage-link') as HTMLInputElement).value).toContain('#tok123');
  });

  it('a_missing_stored_result_shows_a_clear_message', () => {
    const f = setup(false);
    expect(el(f).textContent).toMatch(/isn't available here|not available here/i);
    expect(el(f).querySelector('img.qr')).toBeNull();
  });

  it('warns_before_leaving_until_the_manage_link_is_saved', () => {
    const f = setup();
    const ev = new Event('beforeunload', { cancelable: true });
    window.dispatchEvent(ev);
    expect(ev.defaultPrevented).toBe(true);

    const box = el(f).querySelector('input.saved') as HTMLInputElement;
    box.checked = true;
    box.dispatchEvent(new Event('change'));
    f.detectChanges();
    const ev2 = new Event('beforeunload', { cancelable: true });
    window.dispatchEvent(ev2);
    expect(ev2.defaultPrevented).toBe(false);
  });
});
