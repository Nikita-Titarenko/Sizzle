import { DestroyRef, WritableSignal, inject, signal } from '@angular/core';
import { Observable, Subscription } from 'rxjs';
import { I18n } from '../i18n/i18n.service';
import { ListQuery, PageResponse, SortDirection } from '../models';

const SEARCH_DELAY_MS = 300;

/**
 * State of one searchable, sortable, paged admin list. Create it in a component's field
 * initializer (it needs the injection context) and call [load] once.
 */
export class PagedList<T, S extends string> {
  private readonly i18n = inject(I18n);
  private request?: Subscription;
  private searchTimer?: ReturnType<typeof setTimeout>;

  readonly page = signal<PageResponse<T> | null>(null);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly search = signal('');
  readonly sortBy: WritableSignal<S>;
  readonly sortDirection: WritableSignal<SortDirection>;

  constructor(
    private readonly fetch: (query: ListQuery<S>) => Observable<PageResponse<T>>,
    sortBy: S,
    sortDirection: SortDirection = 'Desc',
    private readonly pageSize = 20,
  ) {
    this.sortBy = signal(sortBy);
    this.sortDirection = signal(sortDirection);
    inject(DestroyRef).onDestroy(() => {
      clearTimeout(this.searchTimer);
      this.request?.unsubscribe();
    });
  }

  load(pageIndex = this.page()?.pageIndex ?? 0): void {
    clearTimeout(this.searchTimer);
    this.request?.unsubscribe();
    this.loading.set(true);
    this.error.set('');
    this.request = this.fetch({
      pageIndex,
      pageSize: this.pageSize,
      search: this.search(),
      sortBy: this.sortBy(),
      sortDirection: this.sortDirection(),
    }).subscribe({
      next: (page) => {
        // Past the end after deletions: step back to the last page that still has rows.
        if (!page.data.length && pageIndex > 0) {
          this.load(Math.max(0, Math.ceil(page.totalSize / this.pageSize) - 1));
          return;
        }
        this.page.set(page);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(this.i18n.error(err));
        this.loading.set(false);
      },
    });
  }

  /** Same column flips the direction; a new column starts descending. */
  sort(by: S): void {
    if (this.sortBy() === by) {
      this.sortDirection.update((d) => (d === 'Asc' ? 'Desc' : 'Asc'));
    } else {
      this.sortBy.set(by);
      this.sortDirection.set('Desc');
    }
    this.load(0);
  }

  setSearch(text: string): void {
    this.search.set(text);
    clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => this.load(0), SEARCH_DELAY_MS);
  }

  /** Replaces one row in place, e.g. after a ban. */
  update(match: (item: T) => boolean, change: (item: T) => T): void {
    this.page.update((page) =>
      page ? { ...page, data: page.data.map((item) => (match(item) ? change(item) : item)) } : page,
    );
  }
}
