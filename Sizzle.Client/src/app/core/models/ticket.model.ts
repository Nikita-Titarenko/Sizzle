/** The API's SupportTicketStatus enum (sent as a number). */
export const TicketStatus = { open: 0, closed: 1 } as const;
export type TicketStatusValue = (typeof TicketStatus)[keyof typeof TicketStatus];

/** Which tickets a list shows; the API takes the enum names. */
export type TicketFilter = 'open' | 'closed' | 'all';

export interface SupportTicket {
  id: string;
  userId: string;
  userEmail: string;
  userName: string;
  imageUrl: string | null;
  subject: string;
  status: TicketStatusValue;
  createdAt: string;
  updatedAt: string;
  lastMessageText: string;
  lastMessageAt: string | null;
  lastMessageIsAdmin: boolean;
}

export interface TicketMessage {
  id: string;
  ticketId: string;
  senderId: string;
  senderEmail: string;
  senderName: string;
  senderImageUrl: string | null;
  isAdminMessage: boolean;
  text: string;
  createdAt: string;
}
