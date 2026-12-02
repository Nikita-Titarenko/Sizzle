import { SubscriptionPlanId } from './subscription.model';

export type SortDirection = 'Asc' | 'Desc';

/** Paging, search and sort shared by the admin lists; sort names are the API's enum names. */
export interface ListQuery<S extends string = string> {
  pageIndex: number;
  pageSize: number;
  search: string;
  sortBy: S;
  sortDirection: SortDirection;
}

export type UsersSortBy = 'Name' | 'Email' | 'BannedUntilUtc';

export interface UserListItem {
  id: string;
  email: string;
  name: string;
  imageUrl: string | null;
  isBannedForever: boolean;
  /** UTC; a past date means the ban already ran out. */
  bannedUntilUtc: string | null;
}

export type SubscriptionOrdersSortBy = 'CreatedAt' | 'ExpiresAt' | 'Amount' | 'UserEmail';

export interface SubscriptionOrderListItem {
  id: string;
  userId: string;
  userEmail: string;
  plan: SubscriptionPlanId;
  amount: number;
  currency: string;
  createdAt: string;
  startsAt: string | null;
  expiresAt: string | null;
  isPaid: boolean;
}

export type AdEarningsSortBy = 'CreatedAt' | 'Amount' | 'AdViewCount' | 'UserEmail';

export interface AdEarningListItem {
  id: string;
  userId: string;
  userEmail: string;
  adViewCount: number;
  amount: number;
  currency: string;
  stripeTransferId: string;
  createdAt: string;
}

export type RecipesSortBy = 'CreationDate' | 'LikeCount';

export type LogsSortBy = 'TimestampUtc' | 'Severity';

/** The API's LogSeverity enum, in order; responses carry the index. */
export const LOG_SEVERITIES = [
  'Verbose',
  'Debug',
  'Information',
  'Warning',
  'Error',
  'Fatal',
] as const;
export type LogSeverityName = (typeof LOG_SEVERITIES)[number];

export interface LogEntry {
  timestampUtc: string;
  severity: number;
  text: string;
}

export interface LogFilters {
  severity: LogSeverityName | '';
  /** `datetime-local` values in the browser's time zone; empty for no limit. */
  from: string;
  to: string;
}
