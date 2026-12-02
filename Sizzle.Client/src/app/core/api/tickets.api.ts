import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { PageResponse, SupportTicket, TicketFilter, TicketMessage } from '../models';
import { mapPage, withUtc } from '../utils/utc';

export const ticketUtc = (t: SupportTicket) =>
  withUtc(t, ['createdAt', 'updatedAt', 'lastMessageAt']);
export const messageUtc = (m: TicketMessage) => withUtc(m, ['createdAt']);

const STATUSES: Record<TicketFilter, string[]> = {
  open: ['Open'],
  closed: ['Closed'],
  all: ['Open', 'Closed'],
};

/** Support tickets: users see their own, admins see everyone's. Banned users may use these too. */
@Injectable({ providedIn: 'root' })
export class TicketsApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/tickets`;

  /** Most recently active first. */
  getTickets(filter: TicketFilter, pageIndex: number, pageSize: number) {
    let params = new HttpParams()
      .set('PageIndex', pageIndex)
      .set('PageSize', pageSize)
      .set('SortBy', 'UpdatedAt')
      .set('SortDirection', 'Desc');
    STATUSES[filter].forEach((status) => (params = params.append('Statuses', status)));
    return this.http
      .get<PageResponse<SupportTicket>>(this.baseUrl, { params })
      .pipe(map((page) => mapPage(page, ticketUtc)));
  }

  create(subject: string, text: string) {
    return this.http.post<SupportTicket>(this.baseUrl, { subject, text }).pipe(map(ticketUtc));
  }

  /** Newest first, so page 0 is the end of the conversation. */
  getMessages(ticketId: string, pageIndex: number, pageSize: number) {
    return this.http
      .get<PageResponse<TicketMessage>>(`${this.baseUrl}/${ticketId}/messages`, {
        params: new HttpParams()
          .set('PageIndex', pageIndex)
          .set('PageSize', pageSize)
          .set('SortBy', 'CreatedAt')
          .set('SortDirection', 'Desc'),
      })
      .pipe(map((page) => mapPage(page, messageUtc)));
  }

  send(ticketId: string, text: string) {
    return this.http
      .post<TicketMessage>(`${this.baseUrl}/${ticketId}/messages`, { text })
      .pipe(map(messageUtc));
  }

  close(ticketId: string) {
    return this.http.post<void>(`${this.baseUrl}/${ticketId}/close`, null);
  }
}
