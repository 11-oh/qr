import { TestBed } from '@angular/core/testing';
import { App } from './app';

describe('App (QR generator)', () => {
  beforeEach(() => {
    localStorage.clear();
    vi.useFakeTimers();
    vi.stubGlobal('matchMedia', () => ({ matches: false, addEventListener: () => {}, removeEventListener: () => {} }));
  });

  afterEach(() => {
    vi.useRealTimers();
    vi.unstubAllGlobals();
  });

  async function setup() {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(350); // let the debounce settle
    fixture.detectChanges();
    return fixture;
  }

  const img = (f: { nativeElement: HTMLElement }) => f.nativeElement.querySelector('img[alt="Generated QR code"]');
  const download = (f: { nativeElement: HTMLElement }) => f.nativeElement.querySelector('a[href*="download=true"]');

  it('shows the brand name', async () => {
    const f = await setup();
    expect(f.nativeElement.querySelector('h1')?.textContent).toContain('11-OH QR');
  });

  it('previews the default text with the default options', async () => {
    const f = await setup();
    const src = img(f)?.getAttribute('src') ?? '';
    const q = new URL(src, 'http://x').searchParams;
    expect(src.startsWith('/api/qr?')).toBe(true);
    expect(q.get('text')).toBe('https://example.com');
    expect(q.get('format')).toBe('png');
    expect(q.get('size')).toBe('10');
    expect(q.get('dark')).toBe('000000');
    expect(q.get('light')).toBe('ffffff');
    expect(q.get('ecc')).toBe('M');
    expect(q.has('download')).toBe(false);
  });

  it('offers a download link for the same code', async () => {
    const f = await setup();
    const href = download(f)?.getAttribute('href') ?? '';
    expect(new URL(href, 'http://x').searchParams.get('download')).toBe('true');
    expect(f.nativeElement.textContent).toContain('Download PNG');
  });

  it('waits for typing to pause before updating the preview', async () => {
    const f = await setup();
    const textarea = f.nativeElement.querySelector('textarea') as HTMLTextAreaElement;

    textarea.value = 'hello world & more';
    textarea.dispatchEvent(new Event('input'));
    f.detectChanges();
    await vi.advanceTimersByTimeAsync(100);
    f.detectChanges();
    expect(new URL(img(f)!.getAttribute('src')!, 'http://x').searchParams.get('text')).toBe('https://example.com');

    await vi.advanceTimersByTimeAsync(300);
    f.detectChanges();
    expect(new URL(img(f)!.getAttribute('src')!, 'http://x').searchParams.get('text')).toBe('hello world & more');
  });

  it('shows no QR code for blank text', async () => {
    const f = await setup();
    const textarea = f.nativeElement.querySelector('textarea') as HTMLTextAreaElement;

    textarea.value = '   ';
    textarea.dispatchEvent(new Event('input'));
    await vi.advanceTimersByTimeAsync(350);
    f.detectChanges();

    expect(img(f)).toBeNull();
    expect(download(f)).toBeNull();
  });
});
