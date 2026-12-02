import { Injectable, effect, inject } from '@angular/core';
import {
  HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from '../auth/auth.service';
import { messageUtc, ticketUtc } from '../api/tickets.api';
import { SupportTicket, TicketMessage } from '../models';

/**
 * Live support-ticket chat over /hubs/support-tickets. Connects only while a support or admin
 * page uses it. The owner of a ticket and every admin get its messages without joining; a page
 * with the chat open also joins the ticket's room. The same message can arrive more than once.
 */
@Injectable({ providedIn: 'root' })
export class SupportHubService {
  private readonly auth = inject(AuthService);
  private connection: HubConnection | null = null;
  private users = 0;
  private readonly rooms = new Set<string>();

  readonly messages = new Subject<TicketMessage>();
  /** Admins only: a user opened a new ticket. */
  readonly ticketCreated = new Subject<SupportTicket>();
  readonly ticketClosed = new Subject<string>();

  constructor() {
    effect(() => {
      const token = this.auth.token();
      void this.stop().then(() => (token && this.users > 0 ? this.start(token) : undefined));
    });
  }

  /** Call from a page's constructor; pair with [release] on destroy. */
  acquire(): void {
    this.users++;
    const token = this.auth.token();
    if (this.users === 1 && token && !this.connection) {
      void this.start(token);
    }
  }

  release(): void {
    this.users = Math.max(0, this.users - 1);
    if (this.users === 0) {
      void this.stop();
    }
  }

  join(ticketId: string): void {
    this.rooms.add(ticketId);
    this.invoke('JoinTicket', ticketId);
  }

  leave(ticketId: string): void {
    this.rooms.delete(ticketId);
    this.invoke('LeaveTicket', ticketId);
  }

  private invoke(method: string, ticketId: string): void {
    if (this.connection?.state === HubConnectionState.Connected) {
      this.connection.invoke(method, ticketId).catch((err) => console.warn(method, err));
    }
  }

  private async start(token: string): Promise<void> {
    const connection = new HubConnectionBuilder()
      .withUrl(`${environment.apiUrl}/hubs/support-tickets`, { accessTokenFactory: () => token })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();
    connection.on('TicketMessageReceived', (message: TicketMessage) =>
      this.messages.next(messageUtc(message)),
    );
    connection.on('TicketUpdated', (ticket: SupportTicket) =>
      this.ticketCreated.next(ticketUtc(ticket)),
    );
    connection.on('TicketClosed', (event: { ticketId: string }) =>
      this.ticketClosed.next(event.ticketId),
    );
    // Rooms do not survive a reconnect: the server sees a new connection.
    connection.onreconnected(() => this.rooms.forEach((id) => this.invoke('JoinTicket', id)));
    this.connection = connection;
    try {
      await connection.start();
      this.rooms.forEach((id) => this.invoke('JoinTicket', id));
    } catch (err) {
      console.warn('Support chat connection failed', err);
    }
  }

  private async stop(): Promise<void> {
    const connection = this.connection;
    this.connection = null;
    await connection?.stop();
  }
}
