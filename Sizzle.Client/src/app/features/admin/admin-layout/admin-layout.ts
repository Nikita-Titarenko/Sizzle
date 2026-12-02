import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { TranslationKey } from '../../../core/i18n/translations';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';

const TABS: { path: string; label: TranslationKey }[] = [
  { path: 'users', label: 'admin.tabs.users' },
  { path: 'tickets', label: 'admin.tabs.tickets' },
  { path: 'recipes', label: 'admin.tabs.recipes' },
  { path: 'orders', label: 'admin.tabs.orders' },
  { path: 'payouts', label: 'admin.tabs.payouts' },
  { path: 'logs', label: 'admin.tabs.logs' },
];

/** Admin panel shell: a tab per list, the list below. */
@Component({
  selector: 'app-admin-layout',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, TranslatePipe],
  template: `
    <header class="head">
      <h1>{{ 'admin.title' | t }}</h1>
      <nav class="tabs" [attr.aria-label]="'admin.title' | t">
        @for (tab of tabs; track tab.path) {
          <a class="chip" [routerLink]="tab.path" routerLinkActive="on">{{ tab.label | t }}</a>
        }
      </nav>
    </header>
    <router-outlet />
  `,
  styles: `
    :host {
      display: block;
    }

    .head {
      margin-bottom: 18px;

      h1 {
        margin: 0 0 12px;
        font-size: 1.9rem;
      }
    }

    .tabs {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;

      a {
        color: var(--text);
        text-decoration: none;

        &.on {
          color: var(--on-accent);
        }
      }
    }
  `,
})
export class AdminLayout {
  protected readonly tabs = TABS;
}
