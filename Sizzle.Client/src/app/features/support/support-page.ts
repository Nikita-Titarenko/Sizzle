import { Component, inject, input } from '@angular/core';
import { AuthService } from '../../core/auth/auth.service';
import { TranslatePipe } from '../../shared/pipes/translate.pipe';
import { TicketsWorkspace } from './tickets-workspace/tickets-workspace';

/** The user's conversations with the Sizzle team. */
@Component({
  selector: 'app-support-page',
  imports: [TranslatePipe, TicketsWorkspace],
  template: `
    <header class="head">
      <h1>{{ 'support.title' | t }}</h1>
      <p class="muted">
        {{ (auth.banned() ? 'support.bannedSubtitle' : 'support.subtitle') | t }}
      </p>
    </header>
    <app-tickets-workspace [ticket]="ticket()" />
  `,
  styles: `
    .head {
      margin-bottom: 18px;

      h1 {
        margin: 0 0 4px;
        font-size: 1.9rem;
      }

      p {
        margin: 0;
      }
    }
  `,
})
export class SupportPage {
  protected readonly auth = inject(AuthService);
  /** Bound from ?ticket= by the router. */
  readonly ticket = input<string>();
}
