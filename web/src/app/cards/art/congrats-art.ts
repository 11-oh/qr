import { Component } from '@angular/core';

@Component({
  selector: 'app-congrats-art',
  template: `
    <svg viewBox="0 0 240 140" aria-hidden="true" focusable="false">
      <g fill="none" stroke-width="5" stroke-linecap="round">
        <path d="M10 20 C50 50 60 4 100 30 S150 10 170 36" stroke="var(--accent)" />
        <path d="M70 12 C110 44 130 0 170 24 S220 8 232 34" stroke="#ffb703" />
        <path d="M14 56 C44 80 80 40 112 64" stroke="#ff6b9d" />
      </g>
      <g transform="translate(120 96)">
        <path d="M0 -34 L10 -11 L35 -9 L16 8 L22 33 L0 20 L-22 33 L-16 8 L-35 -9 L-10 -11z" fill="#ffb703" stroke="#fff" stroke-width="3" stroke-linejoin="round" />
      </g>
      <g fill="var(--accent)">
        <path d="M42 100 l3 8 8 3 -8 3 -3 8 -3 -8 -8 -3 8 -3z" />
        <path d="M200 90 l3 8 8 3 -8 3 -3 8 -3 -8 -8 -3 8 -3z" />
      </g>
      <circle cx="30" cy="132" r="4" fill="#ff6b9d" /><circle cx="214" cy="128" r="4" fill="#ffb703" /><circle cx="176" cy="68" r="3" fill="var(--accent)" />
    </svg>
  `,
  styles: ':host { display: block; } svg { width: 100%; height: auto; display: block; }',
})
export class CongratsArt {}
