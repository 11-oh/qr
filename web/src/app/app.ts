import { Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { ThemeToggle } from './theme-toggle';
import { Features } from './features';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, ThemeToggle],
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {
  readonly features = inject(Features);

  constructor() {
    void this.features.load();
  }
}
