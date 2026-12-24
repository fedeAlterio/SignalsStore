import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

const pathsByName = {
  actions: ['M13 2 4 14h7l-1 8 9-12h-7z'],
  add: ['M12 5v14', 'M5 12h14'],
  check: ['m5 12 5 5L20 7'],
  chevronDown: ['m6 9 6 6 6-6'],
  chevronRight: ['m9 6 6 6-6 6'],
  close: ['M18 6 6 18', 'm6 6 12 12'],
  code: ['m8 7-5 5 5 5', 'm16 7 5 5-5 5'],
  collapse: ['m18 17-5-5 5-5', 'm11 17-5-5 5-5'],
  computed: ['M15 4h-1a3 3 0 0 0-3 3v10a3 3 0 0 1-3 3H7', 'M7 11h8'],
  cronJob: ['M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18', 'M12 7v5l3 2'],
  delete: ['M4 7h16', 'M9 7V4h6v3', 'M6 7l1 13h10l1-13'],
  edit: ['M4 20h4L19 9l-4-4L4 16z'],
  effect: ['M13 2 4 14h7l-1 8 9-12h-7z'],
  expand: ['m6 17 5-5-5-5', 'm13 17 5-5-5-5'],
  filter: ['M3 5h18l-7 8v6l-4 2v-8z'],
  functions: ['m8 7-5 5 5 5', 'm16 7 5 5-5 5'],
  fullScreen: ['M4 9V4h5', 'M20 9V4h-5', 'M4 15v5h5', 'M20 15v5h-5'],
  more: ['M5 12h.01', 'M12 12h.01', 'M19 12h.01'],
  namespace: ['M3 6h7l2 2h9v11H3z'],
  plain: ['M4 12h4l2-6 4 12 2-6h4'],
  run: ['M7 4v16l13-8z'],
  save: ['M5 4h11l3 3v13H5z', 'M8 4v5h7V4', 'M8 20v-6h8v6'],
  search: ['M11 4a7 7 0 1 0 0 14 7 7 0 0 0 0-14', 'm16 16 4 4'],
  spaces: ['M4 4h6v6H4z', 'M14 4h6v6h-6z', 'M4 14h6v6H4z', 'M14 14h6v6h-6z'],
  variables: ['M4 6h16', 'M4 12h16', 'M4 18h16', 'M9 4v4', 'M15 10v4', 'M11 16v4'],
} as const;

export type IconName = keyof typeof pathsByName;

@Component({
  selector: 'ss-icon',
  template: `
    <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="square" aria-hidden="true">
      @for (path of paths(); track path) {
        <path [attr.d]="path" />
      }
    </svg>
  `,
  styles: ':host { display: inline-grid; place-items: center; flex: none; }',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class IconComponent {
  readonly name = input.required<IconName>();
  readonly size = input(15);
  readonly paths = computed<readonly string[]>(() => pathsByName[this.name()]);
}
