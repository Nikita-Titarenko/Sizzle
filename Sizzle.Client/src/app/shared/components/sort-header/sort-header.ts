import { Component, computed, input } from '@angular/core';
import { PagedList } from '../../../core/utils/paged-list';

/** Column title that sorts a [PagedList]; put it inside a `<th>`. */
@Component({
  selector: 'app-sort-header',
  template: `
    <button type="button" class="sort" [class.on]="active()" (click)="list().sort(by())">
      {{ label() }}
      <span class="arrow" aria-hidden="true">
        {{ active() ? (list().sortDirection() === 'Asc' ? '↑' : '↓') : '↕' }}
      </span>
    </button>
  `,
  styles: `
    .sort {
      display: inline-flex;
      align-items: center;
      gap: 4px;
      padding: 0;
      border: 0;
      background: none;
      color: inherit;
      font: inherit;
      font-weight: 600;
      cursor: pointer;

      &:hover,
      &.on {
        color: var(--text);
      }
    }

    .arrow {
      font-size: 0.8em;
      opacity: 0.5;
    }

    .on .arrow {
      opacity: 1;
      color: var(--accent-dark);
    }
  `,
  host: {
    '[attr.aria-sort]':
      "active() ? (list().sortDirection() === 'Asc' ? 'ascending' : 'descending') : null",
  },
})
export class SortHeader<S extends string> {
  readonly list = input.required<PagedList<unknown, S>>();
  readonly by = input.required<S>();
  readonly label = input.required<string>();
  readonly active = computed(() => this.list().sortBy() === this.by());
}
