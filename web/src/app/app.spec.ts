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

  it('Shell_shows_the_brand_and_nav_links', async () => {
    const fixture = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl('/');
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
    expect(fixture.nativeElement.querySelector('h1')?.textContent).toContain('11-OH QR');
  });

  it('Unknown_paths_go_to_the_QR_tool', async () => {
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/no/such/page');
    expect(router.url).toBe('/');
  });
});
