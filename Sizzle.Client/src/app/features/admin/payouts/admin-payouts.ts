import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AdminApi } from '../../../core/api/admin.api';
import { AdEarningListItem, AdEarningsSortBy } from '../../../core/models';
import { PagedList } from '../../../core/utils/paged-list';
import { Loader } from '../../../shared/components/loader/loader';
import { Pager } from '../../../shared/components/pager/pager';
import { SortHeader } from '../../../shared/components/sort-header/sort-header';
import { StatusView } from '../../../shared/components/status-view/status-view';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';

/** Every monthly ad-view payout sent to authors through Stripe. */
@Component({
  selector: 'app-admin-payouts',
  imports: [
    TranslatePipe,
    CurrencyPipe,
    DatePipe,
    DecimalPipe,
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
                <th class="num">
                  <app-sort-header [list]="list" by="AdViewCount" [label]="'payouts.adViews' | t" />
                </th>
                <th class="num">
                  <app-sort-header [list]="list" by="Amount" [label]="'admin.amount' | t" />
                </th>
                <th>
                  <app-sort-header [list]="list" by="CreatedAt" [label]="'payouts.date' | t" />
                </th>
                <th>{{ 'payouts.transfer' | t }}</th>
              </tr>
            </thead>
            <tbody>
              @for (earning of page.data; track earning.id) {
                <tr>
                  <td>{{ earning.userEmail }}</td>
                  <td class="num">{{ earning.adViewCount | number }}</td>
                  <td class="num">
                    <strong>
                      {{
                        earning.amount | currency: earning.currency.toUpperCase() : 'symbol-narrow'
                      }}
                    </strong>
                  </td>
                  <td class="nowrap">{{ earning.createdAt | date: 'short' }}</td>
                  <td class="mono">{{ earning.stripeTransferId }}</td>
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
export class AdminPayouts {
  private readonly api = inject(AdminApi);

  readonly list = new PagedList<AdEarningListItem, AdEarningsSortBy>(
    (query) => this.api.getAdEarnings(query),
    'CreatedAt',
  );

  constructor() {
    this.list.load(0);
  }
}
