import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AdminApi } from '../../../core/api/admin.api';
import { TranslationKey } from '../../../core/i18n/translations';
import {
  SubscriptionOrderListItem,
  SubscriptionOrdersSortBy,
  SubscriptionPlanId,
} from '../../../core/models';
import { PagedList } from '../../../core/utils/paged-list';
import { Loader } from '../../../shared/components/loader/loader';
import { Pager } from '../../../shared/components/pager/pager';
import { SortHeader } from '../../../shared/components/sort-header/sort-header';
import { StatusView } from '../../../shared/components/status-view/status-view';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';

const PLAN_NAMES: Record<SubscriptionPlanId, TranslationKey> = {
  1: 'premium.plans.monthly',
  2: 'premium.plans.halfYearly',
  3: 'premium.plans.yearly',
};

/** Every Premium purchase, paid or still waiting for payment. */
@Component({
  selector: 'app-admin-orders',
  imports: [
    TranslatePipe,
    CurrencyPipe,
    DatePipe,
    FormsModule,
    Loader,
    Pager,
    SortHeader,
    StatusView,
  ],
  template: `
    <div class="admin-toolbar">
      <input
        type="search"
        [placeholder]="'admin.searchEmail' | t"
        [attr.aria-label]="'admin.searchEmail' | t"
        [ngModel]="list.search()"
        (ngModelChange)="list.setSearch($event)"
      />
      @if (list.page(); as page) {
        <span class="muted count">{{ 'admin.total' | t: { count: page.totalSize } }}</span>
      }
    </div>

    @if (list.error() && !list.page()) {
      <app-status-view [heading]="'errors.title' | t" [message]="list.error()">
        <button type="button" class="btn" (click)="list.load()">{{ 'common.tryAgain' | t }}</button>
      </app-status-view>
    } @else if (list.page(); as page) {
      @if (page.data.length) {
        <div class="data-table" [class.loading]="list.loading()">
          <table>
            <thead>
              <tr>
                <th>
                  <app-sort-header [list]="list" by="UserEmail" [label]="'auth.email' | t" />
                </th>
                <th>{{ 'admin.orders.plan' | t }}</th>
                <th class="num">
                  <app-sort-header [list]="list" by="Amount" [label]="'admin.amount' | t" />
                </th>
                <th>
                  <app-sort-header [list]="list" by="CreatedAt" [label]="'admin.created' | t" />
                </th>
                <th>{{ 'admin.orders.starts' | t }}</th>
                <th>
                  <app-sort-header
                    [list]="list"
                    by="ExpiresAt"
                    [label]="'admin.orders.expires' | t"
                  />
                </th>
                <th>{{ 'admin.orders.payment' | t }}</th>
              </tr>
            </thead>
            <tbody>
              @for (order of page.data; track order.id) {
                <tr>
                  <td>{{ order.userEmail }}</td>
                  <td class="nowrap">{{ planName(order.plan) | t }}</td>
                  <td class="num">
                    {{ order.amount | currency: order.currency.toUpperCase() : 'symbol-narrow' }}
                  </td>
                  <td class="nowrap">{{ order.createdAt | date: 'short' }}</td>
                  <td class="nowrap">{{ (order.startsAt | date: 'mediumDate') ?? '—' }}</td>
                  <td class="nowrap">{{ (order.expiresAt | date: 'mediumDate') ?? '—' }}</td>
                  <td>
                    <span class="badge" [class.ok]="order.isPaid" [class.warn]="!order.isPaid">
                      {{ (order.isPaid ? 'admin.orders.paid' : 'admin.orders.unpaid') | t }}
                    </span>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
        <app-pager
          [pageIndex]="page.pageIndex"
          [pageSize]="page.pageSize"
          [total]="page.totalSize"
          (change)="list.load($event)"
        />
      } @else {
        <p class="muted">{{ 'admin.nothingFound' | t }}</p>
      }
    } @else {
      <app-loader />
    }
  `,
})
export class AdminOrders {
  private readonly api = inject(AdminApi);

  readonly list = new PagedList<SubscriptionOrderListItem, SubscriptionOrdersSortBy>(
    (query) => this.api.getSubscriptionOrders(query),
    'CreatedAt',
  );

  constructor() {
    this.list.load(0);
  }

  planName(plan: SubscriptionPlanId): TranslationKey {
    return PLAN_NAMES[plan] ?? 'admin.orders.unknownPlan';
  }
}
