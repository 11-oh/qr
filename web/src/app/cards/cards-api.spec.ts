import { TestBed } from '@angular/core/testing';
import { CardsApi } from './cards-api';

describe('CardsApi', () => {
  let api: CardsApi;
  let fetchMock: ReturnType<typeof vi.fn>;

  function respond(status: number, body?: unknown) {
    fetchMock.mockResolvedValueOnce(
      new Response(body === undefined ? null : JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }),
    );
  }

  beforeEach(() => {
    fetchMock = vi.fn();
    vi.stubGlobal('fetch', fetchMock);
    api = TestBed.inject(CardsApi);
  });
  afterEach(() => vi.unstubAllGlobals());

  it('create_posts_a_multipart_form_with_fields_and_files', async () => {
    respond(201, { id: 'abcdefghijkl', url: '/c/abcdefghijkl', manageToken: 'tok' });
    const photo = new File(['p'], 'p.png', { type: 'image/png' });
    const result = await api.create({ kind: 'business', name: 'Jane' }, photo);

    const [url, init] = fetchMock.mock.calls[0];
    expect(url).toBe('/api/cards');
    expect(init.method).toBe('POST');
    const form = init.body as FormData;
    expect(form.get('kind')).toBe('business');
    expect(form.get('name')).toBe('Jane');
    expect((form.get('photo') as File).name).toBe('p.png');
    expect(form.has('logo')).toBe(false);
    expect(result).toEqual({ id: 'abcdefghijkl', url: '/c/abcdefghijkl', manageToken: 'tok' });
  });

  it('create_throws_the_api_error_text', async () => {
    respond(400, { error: "'name' is required." });
    await expect(api.create({ kind: 'business' })).rejects.toThrow("'name' is required.");
  });

  it('create_explains_rate_limits_and_network_failures', async () => {
    respond(429, { error: 'Too many requests from this address. Please try again later.' });
    await expect(api.create({ kind: 'business', name: 'x' })).rejects.toThrow(/Too many requests/);
    fetchMock.mockRejectedValueOnce(new TypeError('network'));
    await expect(api.create({ kind: 'business', name: 'x' })).rejects.toThrow(/connect/i);
  });

  it('get_maps_the_api_card_and_image_urls', async () => {
    respond(200, {
      id: 'abcdefghijkl', kind: 'business', name: 'Jane', title: 'Eng', phone: '1', email: 'a@b.co', website: 'https://x.co',
      toName: '', message: '', fromName: '', hasPhoto: true, hasLogo: false,
    });
    const card = await api.get('abcdefghijkl');
    expect(card).toMatchObject({ id: 'abcdefghijkl', kind: 'business', name: 'Jane', photoUrl: '/api/cards/abcdefghijkl/photo' });
    expect(card?.logoUrl).toBeUndefined();
  });

  it('get_returns_null_for_404', async () => {
    respond(404, { error: "This card isn't available." });
    expect(await api.get('missing')).toBeNull();
  });

  it('remove_sends_the_token_header_and_reports_success', async () => {
    fetchMock.mockResolvedValueOnce(new Response(null, { status: 204 }));
    expect(await api.remove('abcdefghijkl', 'tok')).toBe(true);
    const [url, init] = fetchMock.mock.calls[0];
    expect(url).toBe('/api/cards/abcdefghijkl');
    expect(init.method).toBe('DELETE');
    expect(init.headers['X-Manage-Token']).toBe('tok');
  });

  it('remove_is_false_when_the_token_is_wrong', async () => {
    respond(404, { error: "This card isn't available." });
    expect(await api.remove('abcdefghijkl', 'bad')).toBe(false);
  });

  it('report_posts_the_reason', async () => {
    fetchMock.mockResolvedValueOnce(new Response(null, { status: 204 }));
    expect(await api.report('abcdefghijkl', 'spam')).toBe(true);
    const form = fetchMock.mock.calls[0][1].body as FormData;
    expect(form.get('reason')).toBe('spam');
  });
});
