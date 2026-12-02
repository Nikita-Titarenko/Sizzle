import { DatePipe } from '@angular/common';
import {
  Component,
  DestroyRef,
  ElementRef,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Subscription } from 'rxjs';
import { TicketsApi } from '../../../core/api/tickets.api';
import { AuthService } from '../../../core/auth/auth.service';
import { I18n } from '../../../core/i18n/i18n.service';
import { SupportTicket, TicketMessage, TicketStatus } from '../../../core/models';
import { SupportHubService } from '../../../core/services/support-hub.service';
import { Icon } from '../../../shared/components/icon/icon';
import { Loader } from '../../../shared/components/loader/loader';
import { UserAvatar } from '../../../shared/components/user-avatar/user-avatar';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';

const PAGE_SIZE = 30;
const MAX_LENGTH = 4000;

/** The conversation of one ticket, live over SignalR. Admins can also close the ticket. */
@Component({
  selector: 'app-ticket-chat',
  imports: [TranslatePipe, DatePipe, FormsModule, Icon, Loader, UserAvatar],
  templateUrl: './ticket-chat.html',
  styleUrl: './ticket-chat.scss',
})
export class TicketChat {
  private readonly api = inject(TicketsApi);
  private readonly hub = inject(SupportHubService);
  private readonly i18n = inject(I18n);
  protected readonly auth = inject(AuthService);

  readonly ticket = input.required<SupportTicket>();
  readonly admin = input(false);
  readonly back = output<void>();
  readonly closed = output<string>();
  readonly sent = output<TicketMessage>();

  /** Oldest first. */
  readonly messages = signal<TicketMessage[]>([]);
  readonly loading = signal(true);
  readonly loadError = signal('');
  readonly hasEarlier = signal(false);
  readonly text = signal('');
  readonly sending = signal(false);
  readonly closing = signal(false);
  readonly error = signal('');
  readonly isClosed = computed(() => this.ticket().status === TicketStatus.closed);
  protected readonly maxLength = MAX_LENGTH;

  private readonly scroller = viewChild<ElementRef<HTMLElement>>('scroller');
  private pageIndex = 0;
  private request?: Subscription;

  constructor() {
    this.hub.acquire();
    inject(DestroyRef).onDestroy(() => {
      this.hub.leave(this.ticket().id);
      this.hub.release();
    });

    let joined: string | null = null;
    effect(() => {
      const id = this.ticket().id;
      untracked(() => {
        if (joined === id) {
          return;
        }
        if (joined) {
          this.hub.leave(joined);
        }
        joined = id;
        this.hub.join(id);
        this.reset();
      });
    });

    this.hub.messages.pipe(takeUntilDestroyed()).subscribe((message) => {
      if (message.ticketId === this.ticket().id) {
        this.append(message);
      }
    });
  }

  private reset(): void {
    this.messages.set([]);
    this.text.set('');
    this.error.set('');
    this.pageIndex = 0;
    this.load(0);
  }

  load(pageIndex: number): void {
    this.request?.unsubscribe();
    this.loading.set(true);
    this.loadError.set('');
    const scroller = this.scroller()?.nativeElement;
    const fromBottom = scroller ? scroller.scrollHeight - scroller.scrollTop : 0;
    this.request = this.api.getMessages(this.ticket().id, pageIndex, PAGE_SIZE).subscribe({
      next: (page) => {
        this.pageIndex = pageIndex;
        this.hasEarlier.set((pageIndex + 1) * PAGE_SIZE < page.totalSize);
        // Pages are newest first; new messages since the first page shift older ones down a page,
        // so a later page can repeat messages we already have.
        this.merge(page.data);
        this.loading.set(false);
        // Keep the reader where they were when older messages are added above.
        setTimeout(() => {
          const el = this.scroller()?.nativeElement;
          if (el) {
            el.scrollTop = pageIndex === 0 ? el.scrollHeight : el.scrollHeight - fromBottom;
          }
        });
      },
      error: (err) => {
        this.loadError.set(this.i18n.error(err));
        this.loading.set(false);
      },
    });
  }

  loadEarlier(): void {
    this.load(this.pageIndex + 1);
  }

  send(): void {
    const text = this.text().trim();
    if (!text || this.sending() || this.isClosed()) {
      return;
    }
    this.sending.set(true);
    this.error.set('');
    this.api.send(this.ticket().id, text).subscribe({
      next: (message) => {
        this.sending.set(false);
        this.text.set('');
        this.append(message);
        this.sent.emit(message);
      },
      error: (err) => {
        this.sending.set(false);
        this.error.set(this.i18n.error(err));
      },
    });
  }

  onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Enter' && !event.shiftKey && !event.isComposing) {
      event.preventDefault();
      this.send();
    }
  }

  close(): void {
    const ticket = this.ticket();
    if (
      this.closing() ||
      !confirm(this.i18n.t('support.confirmClose', { subject: ticket.subject }))
    ) {
      return;
    }
    this.closing.set(true);
    this.error.set('');
    this.api.close(ticket.id).subscribe({
      next: () => {
        this.closing.set(false);
        this.closed.emit(ticket.id);
      },
      error: (err) => {
        this.closing.set(false);
        this.error.set(this.i18n.error(err));
      },
    });
  }

  isMine(message: TicketMessage): boolean {
    return message.senderId === this.auth.userId();
  }

  private append(message: TicketMessage): void {
    const el = this.scroller()?.nativeElement;
    const atBottom = !el || el.scrollHeight - el.scrollTop - el.clientHeight < 80;
    this.merge([message]);
    if (atBottom || this.isMine(message)) {
      setTimeout(() => {
        const scroller = this.scroller()?.nativeElement;
        scroller?.scrollTo({ top: scroller.scrollHeight, behavior: 'smooth' });
      });
    }
  }

  private merge(incoming: TicketMessage[]): void {
    this.messages.update((current) => {
      const byId = new Map(current.map((m) => [m.id, m]));
      incoming.forEach((m) => byId.set(m.id, m));
      return [...byId.values()].sort((a, b) => Date.parse(a.createdAt) - Date.parse(b.createdAt));
    });
  }
}
