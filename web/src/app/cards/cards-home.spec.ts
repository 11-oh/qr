import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { CardsHome } from './cards-home';

describe('CardsHome', () => {
  it('shows_five_tiles_linking_to_each_kind', () => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const fixture = TestBed.createComponent(CardsHome);
    fixture.detectChanges();
    const links = Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('a.tile')).map((a) => a.getAttribute('href'));
    expect(links).toEqual([
      '/cards/new/business', '/cards/new/birthday', '/cards/new/anniversary', '/cards/new/getwell', '/cards/new/congrats',
    ]);
  });
});
