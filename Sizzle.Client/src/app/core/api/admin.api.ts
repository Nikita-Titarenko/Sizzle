import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { map } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AdEarningListItem,
  AdEarningsSortBy,
  ListQuery,
  LogEntry,
  LogFilters,
  LogsSortBy,
  PageResponse,
  Recipe,
  RecipesSortBy,
  SubscriptionOrderListItem,
  SubscriptionOrdersSortBy,
  UserListItem,
  UsersSortBy,
} from '../models';
import { mapPage, withUtc } from '../utils/utc';

/** Endpoints only admins may call; the API answers 403 to everyone else. */
@Injectable({ providedIn: 'root' })
export class AdminApi {
  private readonly http = inject(HttpClient);
  private readonly api = `${environment.apiUrl}/api`;

  getUsers(query: ListQuery<UsersSortBy>) {
    return this.http
      .get<PageResponse<UserListItem>>(`${this.api}/users`, { params: listParams(query) })
      .pipe(map((page) => mapPage(page, (u) => withUtc(u, ['bannedUntilUtc']))));
  }

  /** `days` null bans forever. */
  banUser(userId: string, days: number | null, reason: string) {
    return this.http.post<void>(`${this.api}/users/${userId}/ban`, { days, reason });
  }

  unbanUser(userId: string) {
    return this.http.post<void>(`${this.api}/users/${userId}/unban`, null);
  }

  getSubscriptionOrders(query: ListQuery<SubscriptionOrdersSortBy>) {
    return this.http
      .get<PageResponse<SubscriptionOrderListItem>>(`${this.api}/subscriptions/orders`, {
        params: listParams(query),
      })
      .pipe(
        map((page) => mapPage(page, (o) => withUtc(o, ['createdAt', 'startsAt', 'expiresAt']))),
      );
  }

  getAdEarnings(query: ListQuery<AdEarningsSortBy>) {
    return this.http
      .get<PageResponse<AdEarningListItem>>(`${this.api}/monetization/ad-earnings`, {
        params: listParams(query),
      })
      .pipe(map((page) => mapPage(page, (e) => withUtc(e, ['createdAt']))));
  }

  /** Every published recipe; admins delete through the regular recipes endpoint. */
  getRecipes(query: ListQuery<RecipesSortBy>) {
    return this.http
      .get<PageResponse<Recipe>>(`${this.api}/recipes`, { params: listParams(query) })
      .pipe(map((page) => mapPage(page, (r) => withUtc(r, ['creationDate']))));
  }

  getLogs(query: ListQuery<LogsSortBy>, filters: LogFilters) {
    let params = listParams(query);
    if (filters.severity) {
      params = params.set('Severity', filters.severity);
    }
    if (filters.from) {
      params = params.set('FromUtc', new Date(filters.from).toISOString());
    }
    if (filters.to) {
      params = params.set('ToUtc', new Date(filters.to).toISOString());
    }
    return this.http
      .get<PageResponse<LogEntry>>(`${this.api}/logs`, { params })
      .pipe(map((page) => mapPage(page, (l) => withUtc(l, ['timestampUtc']))));
  }
}

export function listParams(query: ListQuery): HttpParams {
  let params = new HttpParams()
    .set('PageIndex', query.pageIndex)
    .set('PageSize', query.pageSize)
    .set('SortBy', query.sortBy)
    .set('SortDirection', query.sortDirection);
  const search = query.search.trim();
  if (search) {
    params = params.set('Search', search);
  }
  return params;
}
