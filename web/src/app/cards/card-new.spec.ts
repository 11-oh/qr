import { TestBed, ComponentFixture } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { CardNew } from './card-new';
import { CardsApi } from './cards-api';

describe('CardNew', () => {
  let create: ReturnType<typeof vi.fn>;
  let navigate: ReturnType<typeof vi.fn>;

  function setup(kind: string) {
    create = vi.fn(async () => ({ id: 'abcdefghijkl', url: '/c/abcdefghijkl', manageToken: 'tok' }));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: CardsApi, useValue: { create } },
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ kind }) } } },
      ],
    });
    navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true) as unknown as ReturnType<typeof vi.fn>;
    URL.createObjectURL = vi.fn(() => 'blob:preview');
    URL.revokeObjectURL = vi.fn();
    sessionStorage.clear();
    const fixture = TestBed.createComponent(CardNew);
    fixture.detectChanges();
    return fixture;
  }

  const el = (f: ComponentFixture<CardNew>) => f.nativeElement as HTMLElement;
  const publish = (f: ComponentFixture<CardNew>) => el(f).querySelector('button.publish') as HTMLButtonElement;

  function type(f: ComponentFixture<CardNew>, selector: string, value: string) {
    const input = el(f).querySelector(selector) as HTMLInputElement | HTMLTextAreaElement;
    input.value = value;
    input.dispatchEvent(new Event('input'));
    f.detectChanges();
  }

  function tick(f: ComponentFixture<CardNew>) {
    const box = el(f).querySelector('input.notice') as HTMLInputElement;
    box.checked = true;
    box.dispatchEvent(new Event('change'));
    f.detectChanges();
  }

  function pick(f: ComponentFixture<CardNew>, selector: string, file: File) {
    const input = el(f).querySelector(selector) as HTMLInputElement;
    Object.defineProperty(input, 'files', { value: [file], configurable: true });
    input.dispatchEvent(new Event('change'));
    f.detectChanges();
  }

  it('business_form_requires_a_name_and_shows_a_live_preview', () => {
    const f = setup('business');
    tick(f);
    expect(publish(f).disabled).toBe(true);
    type(f, 'input[name=name]', 'Jane Smith');
    expect(publish(f).disabled).toBe(false);
    expect(el(f).querySelector('app-card-view')?.textContent).toContain('Jane Smith');
  });

  it('greeting_form_requires_a_message', () => {
    const f = setup('birthday');
    tick(f);
    expect(publish(f).disabled).toBe(true);
    expect(el(f).querySelector('input[name=name]')).toBeNull();
    type(f, 'textarea[name=message]', 'Happy birthday!');
    expect(publish(f).disabled).toBe(false);
    expect(el(f).querySelector('app-birthday-art')).not.toBeNull();
  });

  it('publish_stays_disabled_until_the_notice_is_ticked', () => {
    const f = setup('business');
    type(f, 'input[name=name]', 'Jane');
    expect(publish(f).disabled).toBe(true);
    tick(f);
    expect(publish(f).disabled).toBe(false);
  });

  it('Publish_twice_quickly_sends_one_request', async () => {
    const f = setup('business');
    type(f, 'input[name=name]', 'Jane');
    tick(f);
    let release!: (v: unknown) => void;
    create.mockImplementationOnce(() => new Promise((r) => (release = r)));
    publish(f).click();
    publish(f).click();
    f.detectChanges();
    expect(create).toHaveBeenCalledTimes(1);
    expect(publish(f).disabled).toBe(true);
    release({ id: 'abcdefghijkl', url: '/c/abcdefghijkl', manageToken: 'tok' });
    await f.whenStable();
  });

  it('success_saves_the_result_and_goes_to_the_published_page', async () => {
    const f = setup('business');
    type(f, 'input[name=name]', 'Jane');
    type(f, 'input[name=website]', 'example.com');
    tick(f);
    publish(f).click();
    await f.whenStable();
    expect(create).toHaveBeenCalledTimes(1);
    const [fields] = create.mock.calls[0];
    expect(fields).toMatchObject({ kind: 'business', name: 'Jane', website: 'example.com' });
    expect(JSON.parse(sessionStorage.getItem('ecard-result-abcdefghijkl')!)).toEqual({
      id: 'abcdefghijkl', manageToken: 'tok',
    });
    expect(navigate).toHaveBeenCalledWith(['/cards/published', 'abcdefghijkl']);
  });

  it('an_api_error_is_shown_beside_the_form_and_the_button_comes_back', async () => {
    const f = setup('business');
    type(f, 'input[name=name]', 'Jane');
    tick(f);
    create.mockRejectedValueOnce(new Error("'email' must look like name@example.com."));
    publish(f).click();
    await f.whenStable();
    f.detectChanges();
    expect(el(f).querySelector('[role=alert]')?.textContent).toContain("'email' must look like");
    expect(publish(f).disabled).toBe(false);
    expect(navigate).not.toHaveBeenCalled();
  });

  it('photo_and_logo_checks_refuse_svg_and_large_files', () => {
    const f = setup('business');
    pick(f, 'input[name=photo]', new File(['<svg/>'], 'a.svg', { type: 'image/svg+xml' }));
    expect(el(f).querySelector('.photo-error')?.textContent).toMatch(/PNG or JPG/);
    pick(f, 'input[name=logo]', new File([new Uint8Array(1024 * 1024 + 1)], 'big.png', { type: 'image/png' }));
    expect(el(f).querySelector('.logo-error')?.textContent).toMatch(/1 MB/);
    pick(f, 'input[name=photo]', new File(['x'], 'ok.png', { type: 'image/png' }));
    expect(el(f).querySelector('.photo-error')).toBeNull();
    expect(el(f).querySelector('app-card-view img.photo')?.getAttribute('src')).toBe('blob:preview');
  });

  it('greeting_kinds_have_no_photo_or_logo_pickers', () => {
    const f = setup('congrats');
    expect(el(f).querySelector('input[type=file]')).toBeNull();
  });

  it('an_unknown_kind_goes_back_to_the_chooser', () => {
    setup('postcard');
    expect(navigate).toHaveBeenCalledWith(['/cards']);
  });
});
