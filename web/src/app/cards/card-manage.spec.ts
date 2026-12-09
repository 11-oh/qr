import { TestBed, ComponentFixture } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { CardData } from './card-model';
import { CardManage } from './card-manage';
import { CardsApi } from './cards-api';

const ID = 'abcdefghijkl';
const card: CardData = { id: ID, kind: 'business', name: 'Jane', title: '', phone: '', email: '', website: '', toName: '', message: '', fromName: '' };

describe('CardManage', () => {
  let get: ReturnType<typeof vi.fn>;
  let remove: ReturnType<typeof vi.fn>;

  async function setup(hash: string, removeResult = true) {
    history.replaceState(null, '', `/manage/${ID}${hash}`);
    get = vi.fn(async () => card);
    remove = vi.fn(async () => removeResult);
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: CardsApi, useValue: { get, remove } },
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

  afterEach(() => {
    history.replaceState(null, '', '/');
    document.head.querySelectorAll('meta[name="robots"]').forEach((m) => m.remove());
  });

  it('shows_the_card_summary_and_a_delete_button_when_there_is_a_token', async () => {
    const f = await setup('#tok123');
    expect(el(f).querySelector('app-card-view')).not.toBeNull();
    expect(el(f).querySelector('button.delete-open')).not.toBeNull();
    expect(document.head.querySelector('meta[name="robots"]')?.getAttribute('content')).toBe('noindex');
  });

  it('without_a_token_it_shows_the_invalid_link_message_and_never_calls_the_api', async () => {
    const f = await setup('');
    expect(el(f).textContent).toContain('That link is no longer valid');
    expect(el(f).querySelector('button.delete-open')).toBeNull();
    expect(get).not.toHaveBeenCalled();
    expect(remove).not.toHaveBeenCalled();
  });

  it('delete_requires_the_confirm_step', async () => {
    const f = await setup('#tok123');
    await click(f, 'button.delete-open');
    expect(remove).not.toHaveBeenCalled();
    expect(el(f).querySelector('button.delete-confirm')).not.toBeNull();
    await click(f, 'button.delete-cancel');
    expect(el(f).querySelector('button.delete-confirm')).toBeNull();
    expect(remove).not.toHaveBeenCalled();
  });

  it('confirming_deletes_with_the_token_and_shows_success', async () => {
    const f = await setup('#tok123');
    await click(f, 'button.delete-open');
    await click(f, 'button.delete-confirm');
    expect(remove).toHaveBeenCalledWith(ID, 'tok123');
    expect(el(f).textContent).toContain('Your card has been deleted');
  });

  it('a_wrong_token_shows_invalid_without_saying_whether_the_card_exists', async () => {
    const f = await setup('#wrong', false);
    await click(f, 'button.delete-open');
    await click(f, 'button.delete-confirm');
    expect(el(f).textContent).toContain('That link is no longer valid');
    expect(el(f).textContent).not.toMatch(/exist|wrong token|incorrect/i);
  });

  it('after_deleting_the_public_page_would_be_unavailable', async () => {
    const f = await setup('#tok123');
    await click(f, 'button.delete-open');
    await click(f, 'button.delete-confirm');
    expect(el(f).querySelector('app-card-view')).toBeNull();
  });
});
