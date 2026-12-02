import { DatePipe } from '@angular/common';
import {
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Subscription } from 'rxjs';
import { TicketsApi } from '../../../core/api/tickets.api';
import { AuthService } from '../../../core/auth/auth.service';
import { I18n } from '../../../core/i18n/i18n.service';
import { TranslationKey } from '../../../core/i18n/translations';
import { SupportTicket, TicketFilter, TicketMessage, TicketStatus } from '../../../core/models';
import { SupportHubService } from '../../../core/services/support-hub.service';
import { Icon } from '../../../shared/components/icon/icon';
import { Loader } from '../../../shared/components/loader/loader';
import { StatusView } from '../../../shared/components/status-view/status-view';
import { UserAvatar } from '../../../shared/components/user-avatar/user-avatar';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';
import { TicketChat } from '../ticket-chat/ticket-chat';

const PAGE_SIZE = 20;
const FILTERS: { value: TicketFilter; label: TranslationKey }[] = [
  { value: 'open', label: 'support.filters.open' },
  { value: 'closed', label: 'support.filters.closed' },
  { value: 'all', label: 'support.filters.all' },
];

/**
 * Ticket list with the selected conversation beside it. Users see their own tickets and can open
 * new ones (/support); admins see everyone's and can close them (/admin/tickets, `data.admin`).
 * The selected ticket is in the URL (?ticket=…), so push notifications can link straight to it.
 */
@Component({
  selector: 'app-tickets-workspace',
  imports: [TranslatePipe, DatePipe, FormsModule, Icon, Loader, StatusView, TicketChat, UserAvatar],
  templateUrl: './tickets-workspace.html',
  styleUrl: './tickets-workspace.scss',
})
export class TicketsWorkspace {
  private readonly api = inject(TicketsApi);
  private readonly hub = inject(SupportHubService);
  private readonly i18n = inject(I18n);
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthService);

  /** From route data. */
  readonly admin = input(false);
  /** From the query string. */
  readonly ticket = input<string | undefined>();

  protected readonly filters = FILTERS;
  readonly filter = signal<TicketFilter>('open');
  readonly tickets = signal<SupportTicket[]>([]);
  readonly total = signal(0);
  readonly loading = signal(false);
  readonly loadError = signal('');
  /** Tickets with a reply from the other side that has not been opened yet. */
  readonly unread = signal<ReadonlySet<string>>(new Set());
  /** Opened from a link but not in the current list (another filter or page). */
  private readonly extra = signal<SupportTicket | null>(null);

  readonly composing = signal(false);
  readonly subject = signal('');
  readonly firstMessage = signal('');
  readonly creating = signal(false);
  readonly createError = signal('');

  readonly selected = computed(() => {
    const id = this.ticket();
    if (!id) {
      return null;
    }
    return (
      this.tickets().find((t) => t.id === id) ?? (this.extra()?.id === id ? this.extra() : null)
    );
  });

  private pageIndex = 0;
  private request?: Subscription;

  constructor() {
    this.hub.acquire();
    inject(DestroyRef).onDestroy(() => this.hub.release());

    this.load(0);

    // A link to a ticket that is not in the list: find it among all tickets.
    effect(() => {
      const id = this.ticket();
      const listed = this.tickets().some((t) => t.id === id);
      untracked(() => {
        if (id) {
          this.markRead(id);
        }
        if (id && !listed && !this.loading() && this.extra()?.id !== id) {
          this.findTicket(id);
        }
      });
    });

    this.hub.messages.pipe(takeUntilDestroyed()).subscribe((m) => this.onMessage(m));
    this.hub.ticketCreated.pipe(takeUntilDestroyed()).subscribe((t) => {
      if (this.filter() !== 'closed' && !this.tickets().some((x) => x.id === t.id)) {
        this.tickets.update((list) => [t, ...list]);
        this.total.update((n) => n + 1);
        this.markUnread(t.id);
      }
    });
    this.hub.ticketClosed.pipe(takeUntilDestroyed()).subscribe((id) => this.onClosed(id));
  }

  setFilter(filter: TicketFilter): void {
    if (this.filter() !== filter) {
      this.filter.set(filter);
      this.load(0);
    }
  }

  load(pageIndex: number): void {
    this.request?.unsubscribe();
    this.loading.set(true);
    this.loadError.set('');
    this.request = this.api.getTickets(this.filter(), pageIndex, PAGE_SIZE).subscribe({
      next: (page) => {
        this.pageIndex = pageIndex;
        this.total.set(page.totalSize);
        this.tickets.update((list) =>
          pageIndex === 0
            ? page.data
            : [...list, ...page.data.filter((t) => !list.some((x) => x.id === t.id))],
        );
        this.loading.set(false);
      },
      error: (err) => {
        this.loadError.set(this.i18n.error(err));
        this.loading.set(false);
      },
    });
  }

  loadMore(): void {
    this.load(this.pageIndex + 1);
  }

  select(ticket: SupportTicket | null): void {
    this.composing.set(false);
    this.router.navigate([], {
      queryParams: { ticket: ticket?.id ?? null },
      queryParamsHandling: 'merge',
    });
  }

  startNew(): void {
    this.select(null);
    this.composing.set(true);
    this.createError.set('');
  }

  create(): void {
    const subject = this.subject().trim();
    const text = this.firstMessage().trim();
    if (!subject || !text || this.creating()) {
      return;
    }
    this.creating.set(true);
    this.createError.set('');
    this.api.create(subject, text).subscribe({
      next: (ticket) => {
        this.creating.set(false);
        this.subject.set('');
        this.firstMessage.set('');
        if (this.filter() === 'closed') {
          this.filter.set('open');
          this.load(0);
        }
        this.tickets.update((list) => [ticket, ...list.filter((t) => t.id !== ticket.id)]);
        this.total.update((n) => n + 1);
        this.select(ticket);
      },
      error: (err) => {
        this.creating.set(false);
        this.createError.set(this.i18n.error(err));
      },
    });
  }

  isClosed(ticket: SupportTicket): boolean {
    return ticket.status === TicketStatus.closed;
  }

  onSent(message: TicketMessage): void {
    this.onMessage(message);
  }

  onClosed(id: string): void {
    const close = (t: SupportTicket) =>
      t.id === id ? { ...t, status: TicketStatus.closed, updatedAt: new Date().toISOString() } : t;
    this.tickets.update((list) => list.map(close));
    this.extra.update((t) => (t ? close(t) : t));
  }

  /** Newest activity first: a message moves its ticket to the top. */
  private onMessage(message: TicketMessage): void {
    const ticket = this.tickets().find((t) => t.id === message.ticketId);
    if (!ticket) {
      // A ticket outside the loaded page (or a reopened view): reload to pick it up.
      if (this.filter() !== 'closed' && this.pageIndex === 0) {
        this.load(0);
      }
      return;
    }
    const updated: SupportTicket = {
      ...ticket,
      lastMessageText: message.text,
      lastMessageAt: message.createdAt,
      lastMessageIsAdmin: message.isAdminMessage,
      updatedAt: message.createdAt,
    };
    this.tickets.update((list) => [updated, ...list.filter((t) => t.id !== ticket.id)]);
    const fromOtherSide = message.isAdminMessage !== this.admin();
    if (fromOtherSide && this.ticket() !== message.ticketId) {
      this.markUnread(message.ticketId);
    }
  }

  private findTicket(id: string): void {
    this.api.getTickets('all', 0, 100).subscribe({
      next: (page) => this.extra.set(page.data.find((t) => t.id === id) ?? null),
    });
  }

  private markUnread(id: string): void {
    this.unread.update((set) => new Set(set).add(id));
  }

  private markRead(id: string): void {
    if (this.unread().has(id)) {
      this.unread.update((set) => {
        const next = new Set(set);
        next.delete(id);
        return next;
      });
    }
  }
}
