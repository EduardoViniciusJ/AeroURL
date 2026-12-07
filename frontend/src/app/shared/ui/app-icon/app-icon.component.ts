import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import {
  IconArrowRight,
  IconBrandGithub,
  IconBrandGoogle,
  IconCopy,
  IconLink,
  IconLogin2,
  IconLogout,
  IconTrash,
  TablerIconComponent,
} from '@tabler/icons-angular';

// Only the icons the app uses, so the bundle does not carry the whole Tabler set.
const APP_ICONS = {
  'arrow-right': IconArrowRight,
  'brand-github': IconBrandGithub,
  'brand-google': IconBrandGoogle,
  copy: IconCopy,
  link: IconLink,
  login: IconLogin2,
  logout: IconLogout,
  trash: IconTrash,
} as const;

export type AppIconName = keyof typeof APP_ICONS;

@Component({
  selector: 'app-icon',
  imports: [TablerIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template:
    '<tabler-icon [icon]="icon()" [size]="size()" [stroke]="stroke()" aria-hidden="true" />',
  host: { class: 'inline-flex shrink-0' },
})
export class AppIconComponent {
  readonly name = input.required<AppIconName>();

  readonly size = input(20);

  readonly stroke = input(1.75);

  protected readonly icon = computed(() => APP_ICONS[this.name()]);
}
