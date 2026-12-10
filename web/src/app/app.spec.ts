import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { App } from './app';
import { routes } from './app.routes';

describe('App shell', () => {
  beforeEach(() => {
    localStorage.clear();
    vi.stubGlobal('matchMedia', () => ({ matches: false, addEventListener: () => {}, removeEventListener: () => {} }));
    TestBed.configureTestingModule({ providers: [provideRouter(routes)] });
  });

  afterEach(() => vi.unstubAllGlobals());

  const server = (ecards: boolean) =>
    vi.stubGlobal('fetch', vi.fn(async () => new Response(JSON.stringify({ ecards }), { status: 200 })));

  it('Ecards_are_hidden_and_unreachable_when_the_server_has_them_off', async () => {
    server(false);
    const fixture = TestBed.createComponent(App);
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/cards');
    await fixture.whenStable();
    fixture.detectChanges();
    expect(router.url).toBe('/');
    expect(fixture.nativeElement.querySelector('nav a[href="/cards"]')).toBeNull();
  });

  it('Shell_shows_the_brand_and_nav_links', async () => {
    server(true);
    const fixture = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl('/');
    await fixture.whenStable();
    await new Promise((done) => setTimeout(done));
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const links = Array.from(el.querySelectorAll('nav a')).map((a) => [a.textContent?.trim(), a.getAttribute('href')]);
    expect(links).toEqual([
      ['QR codes', '/'],
      ['eCards', '/cards'],
    ]);
    expect(el.querySelector('app-theme-toggle')).not.toBeNull();
  });

  it('Root_route_renders_the_QR_tool', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => new Response('x', { status: 200, headers: { 'X-Qr-Width': '510', 'X-Qr-Ecc': 'M' } })));
    URL.createObjectURL = vi.fn(() => 'blob:x');
    URL.revokeObjectURL = vi.fn();
    const fixture = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl('/');
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('app-qr-page')).not.toBeNull();
    expect(fixture.nativeElement.querySelector('h1')?.textContent).toContain('11-OL QR');
  });

  it('Unknown_paths_go_to_the_QR_tool', async () => {
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/no/such/page');
    expect(router.url).toBe('/');
  });
});
