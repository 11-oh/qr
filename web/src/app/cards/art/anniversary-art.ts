import { Component } from '@angular/core';

@Component({
  selector: 'app-anniversary-art',
  template: `
    <svg viewBox="0 0 240 140" aria-hidden="true" focusable="false">
      <circle cx="96" cy="76" r="40" fill="none" stroke="var(--accent)" stroke-width="10" />
      <circle cx="144" cy="76" r="40" fill="none" stroke="#e3c565" stroke-width="10" />
      <path d="M120 40 a40 40 0 0 1 0 72" fill="none" stroke="var(--accent)" stroke-width="10" />
      <path d="M96 36 l8 -14 l8 14 z" fill="#fff" stroke="var(--accent)" stroke-width="3" />
      <g fill="var(--accent)" opacity=".7">
        <path d="M30 28 l3 8 8 3 -8 3 -3 8 -3 -8 -8 -3 8 -3z" />
        <path d="M208 22 l2.5 6 6 2.5 -6 2.5 -2.5 6 -2.5 -6 -6 -2.5 6 -2.5z" />
        <path d="M214 112 l3 8 8 3 -8 3 -3 8 -3 -8 -8 -3 8 -3z" />
      </g>
    </svg>
  `,
  styles: ':host { display: block; } svg { width: 100%; height: auto; display: block; }',
})
export class AnniversaryArt {}
