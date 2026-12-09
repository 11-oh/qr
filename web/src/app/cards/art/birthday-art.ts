import { Component } from '@angular/core';

@Component({
  selector: 'app-birthday-art',
  template: `
    <svg viewBox="0 0 240 160" aria-hidden="true" focusable="false">
      <g stroke="currentColor" stroke-width="2" fill="none" opacity=".55">
        <path d="M70 70 C75 100 62 118 68 150" /><path d="M120 62 C118 95 130 118 122 150" /><path d="M170 72 C176 100 166 120 172 150" />
      </g>
      <ellipse cx="70" cy="48" rx="24" ry="30" fill="var(--accent)" />
      <ellipse cx="120" cy="40" rx="24" ry="30" fill="#ffd23f" />
      <ellipse cx="170" cy="50" rx="24" ry="30" fill="#4cc3d9" />
      <ellipse cx="62" cy="38" rx="6" ry="10" fill="#fff" opacity=".45" />
      <ellipse cx="112" cy="30" rx="6" ry="10" fill="#fff" opacity=".45" />
      <ellipse cx="162" cy="40" rx="6" ry="10" fill="#fff" opacity=".45" />
      <g>
        <rect x="14" y="30" width="8" height="8" fill="#4cc3d9" transform="rotate(20 18 34)" />
        <rect x="205" y="24" width="8" height="8" fill="var(--accent)" transform="rotate(-18 209 28)" />
        <circle cx="30" cy="96" r="4" fill="#ffd23f" /><circle cx="214" cy="92" r="4" fill="#4cc3d9" />
        <rect x="222" y="120" width="8" height="8" fill="#ffd23f" transform="rotate(35 226 124)" />
        <circle cx="12" cy="130" r="4" fill="var(--accent)" />
      </g>
    </svg>
  `,
  styles: ':host { display: block; } svg { width: 100%; height: auto; display: block; }',
})
export class BirthdayArt {}
