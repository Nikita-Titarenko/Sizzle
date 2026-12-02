import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AdminApi } from '../../../core/api/admin.api';
import { LOG_SEVERITIES, LogEntry, LogFilters, LogsSortBy } from '../../../core/models';
import { PagedList } from '../../../core/utils/paged-list';
import { Loader } from '../../../shared/components/loader/loader';
import { Pager } from '../../../shared/components/pager/pager';
import { SortHeader } from '../../../shared/components/sort-header/sort-header';
import { StatusView } from '../../../shared/components/status-view/status-view';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';

/** The API's own log, newest first, filtered by text, severity and time. */
@Component({
  selector: 'app-admin-logs',
  imports: [TranslatePipe, DatePipe, FormsModule, Loader, Pager, SortHeader, StatusView],
  template: `
    <div class="admin-toolbar">
      <input
        type="search"
        [placeholder]="'admin.logs.search' | t"
        [attr.aria-label]="'admin.logs.search' | t"
        [ngModel]="list.search()"
        (ngModelChange)="list.setSearch($event)"
      />
      <select
        [attr.aria-label]="'admin.logs.severity' | t"
        [ngModel]="filters().severity"
        (ngModelChange)="setFilter('severity', $event)"
      >
        <option value="">{{ 'admin.logs.anySeverity' | t }}</option>
        @for (severity of severities; track severity) {
          <option [value]="severity">{{ severity }}</option>
        }
      </select>
      <label class="range">
        {{ 'admin.logs.from' | t }}
        <input
          type="datetime-local"
          [ngModel]="filters().from"
          (ngModelChange)="setFilter('from', $event)"
        />
      </label>
      <label class="range">
        {{ 'admin.logs.to' | t }}
        <input
          type="datetime-local"
          [ngModel]="filters().to"
          (ngModelChange)="setFilter('to', $event)"
        />
      </label>
      <button type="button" class="btn small outline" (click)="list.load(0)">
        {{ 'admin.refresh' | t }}
      </button>
      @if (list.page(); as page) {
        <span class="muted count">{{ 'admin.total' | t: { count: page.totalSize } }}</span>
      }
    </div>

    @if (list.error() && !list.page()) {
      <app-status-view [heading]="'errors.title' | t" [message]="list.error()">
        <button type="button" class="btn" (click)="list.load()">{{ 'common.tryAgain' | t }}</button>
      </app-status-view>
    } @else if (list.page(); as page) {
      @if (list.error()) {
        <p class="alert">{{ list.error() }}</p>
      }
      @if (page.data.length) {
        <div class="data-table" [class.loading]="list.loading()">
          <table>
            <thead>
              <tr>
                <th>
                  <app-sort-header
                    [list]="list"
                    by="TimestampUtc"
                    [label]="'admin.logs.time' | t"
                  />
                </th>
                <th>
                  <app-sort-header
                    [list]="list"
                    by="Severity"
                    [label]="'admin.logs.severity' | t"
                  />
                </th>
                <th>{{ 'admin.logs.message' | t }}</th>
              </tr>
            </thead>
            <tbody>
              @for (entry of page.data; track $index) {
                <tr>
                  <td class="nowrap mono">
                    {{ entry.timestampUtc | date: 'yyyy-MM-dd HH:mm:ss' }}
                  </td>
                  <td>
                    <span class="badge" [class]="severityClass(entry.severity)">
                      {{ severities[entry.severity] ?? entry.severity }}
                    </span>
                  </td>
                  <td class="mono text">{{ entry.text }}</td>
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
  styles: `
    .range {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      color: var(--muted);
      font-size: 0.85rem;
    }

    .text {
      min-width: 320px;
      white-space: pre-wrap;
      word-break: break-word;
    }
  `,
})
export class AdminLogs {
  private readonly api = inject(AdminApi);

  protected readonly severities = LOG_SEVERITIES;
  readonly filters = signal<LogFilters>({ severity: '', from: '', to: '' });
  readonly list = new PagedList<LogEntry, LogsSortBy>(
    (query) => this.api.getLogs(query, this.filters()),
    'TimestampUtc',
    'Desc',
    50,
  );

  constructor() {
    this.list.load(0);
  }

  setFilter<K extends keyof LogFilters>(key: K, value: LogFilters[K]): void {
    this.filters.update((filters) => ({ ...filters, [key]: value ?? '' }));
    this.list.load(0);
  }

  severityClass(severity: number): string {
    return severity >= 4 ? 'badge bad' : severity === 3 ? 'badge warn' : 'badge';
  }
}
