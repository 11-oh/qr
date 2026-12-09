import { Component } from '@angular/core';

@Component({
  selector: 'app-getwell-art',
  template: `
    <svg viewBox="0 0 240 150" aria-hidden="true" focusable="false">
      <g stroke="#2f8a58" stroke-width="4" fill="none" stroke-linecap="round">
        <path d="M70 140 C70 110 66 90 62 70" /><path d="M120 140 C120 108 122 86 120 56" /><path d="M170 140 C170 112 176 92 180 74" />
      </g>
      <path d="M72 120 C90 110 98 112 102 120 C90 126 80 126 72 120z" fill="#46b97a" />
      <path d="M168 118 C150 108 142 110 138 118 C150 124 160 124 168 118z" fill="#46b97a" />
      <g transform="translate(62 62)">
        <g fill="#ffd23f"><circle cx="0" cy="-14" r="9" /><circle cx="13" cy="-4" r="9" /><circle cx="8" cy="11" r="9" /><circle cx="-8" cy="11" r="9" /><circle cx="-13" cy="-4" r="9" /></g>
        <circle r="7" fill="var(--accent)" />
      </g>
      <g transform="translate(120 48)">
        <g fill="#ff8fab"><circle cx="0" cy="-16" r="10" /><circle cx="15" cy="-5" r="10" /><circle cx="9" cy="13" r="10" /><circle cx="-9" cy="13" r="10" /><circle cx="-15" cy="-5" r="10" /></g>
        <circle r="8" fill="#fff3d6" />
      </g>
      <g transform="translate(180 66)">
        <g fill="#7ec8f2"><circle cx="0" cy="-13" r="8" /><circle cx="12" cy="-4" r="8" /><circle cx="7" cy="10" r="8" /><circle cx="-7" cy="10" r="8" /><circle cx="-12" cy="-4" r="8" /></g>
        <circle r="6" fill="#fff" />
      </g>
    </svg>
  `,
  styles: ':host { display: block; } svg { width: 100%; height: auto; display: block; }',
})
export class GetWellArt {}
