import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AdminApi } from '../../../core/api/admin.api';
import { RecipesApi } from '../../../core/api/recipes.api';
import { I18n } from '../../../core/i18n/i18n.service';
import { Recipe, RecipesSortBy } from '../../../core/models';
import { isVideoUrl } from '../../../core/utils/media';
import { PagedList } from '../../../core/utils/paged-list';
import { Loader } from '../../../shared/components/loader/loader';
import { Pager } from '../../../shared/components/pager/pager';
import { SortHeader } from '../../../shared/components/sort-header/sort-header';
import { StatusView } from '../../../shared/components/status-view/status-view';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';

/** Every published recipe; admins can delete any of them. */
@Component({
  selector: 'app-admin-recipes',
  imports: [
    TranslatePipe,
    DatePipe,
    DecimalPipe,
    FormsModule,
    RouterLink,
    Loader,
    Pager,
    SortHeader,
    StatusView,
  ],
  template: `
    <div class="admin-toolbar">
      <input
        type="search"
        [placeholder]="'admin.recipes.search' | t"
        [attr.aria-label]="'admin.recipes.search' | t"
        [ngModel]="list.search()"
        (ngModelChange)="list.setSearch($event)"
      />
      @if (list.page(); as page) {
        <span class="muted count">{{ 'admin.total' | t: { count: page.totalSize } }}</span>
      }
    </div>

    @if (actionError()) {
      <p class="alert">{{ actionError() }}</p>
    }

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
                <th>{{ 'admin.recipes.recipe' | t }}</th>
                <th>{{ 'admin.recipes.author' | t }}</th>
                <th class="num">
                  <app-sort-header
                    [list]="list"
                    by="LikeCount"
                    [label]="'admin.recipes.likes' | t"
                  />
                </th>
                <th class="num">{{ 'admin.recipes.views' | t }}</th>
                <th>
                  <app-sort-header [list]="list" by="CreationDate" [label]="'admin.created' | t" />
                </th>
                <th class="actions">
                  <span class="sr-only">{{ 'admin.actions' | t }}</span>
                </th>
              </tr>
            </thead>
            <tbody>
              @for (recipe of page.data; track recipe.id) {
                <tr>
                  <td>
                    <a class="row" [routerLink]="['/recipes', recipe.id]">
                      @if (recipe.fileUrl && !isVideo(recipe.fileUrl)) {
                        <img class="thumb" [src]="recipe.fileUrl" alt="" loading="lazy" />
                      } @else {
                        <span class="thumb"></span>
                      }
                      {{ recipe.name }}
                    </a>
                  </td>
                  <td>
                    <a [routerLink]="['/users', recipe.userId]">{{ recipe.userName }}</a>
                  </td>
                  <td class="num">{{ recipe.likeCount | number }}</td>
                  <td class="num">{{ recipe.viewCount | number }}</td>
                  <td class="nowrap">{{ recipe.creationDate | date: 'short' }}</td>
                  <td class="actions">
                    <button
                      type="button"
                      class="btn small danger"
                      [disabled]="busyId() === recipe.id"
                      (click)="remove(recipe)"
                    >
                      {{ 'common.delete' | t }}
                    </button>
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
  styles: `
    .thumb {
      flex-shrink: 0;
      width: 40px;
      height: 40px;
      border-radius: 8px;
      background: var(--surface-3);
      object-fit: cover;
    }
  `,
})
export class AdminRecipes {
  private readonly api = inject(AdminApi);
  private readonly recipesApi = inject(RecipesApi);
  private readonly i18n = inject(I18n);

  readonly list = new PagedList<Recipe, RecipesSortBy>(
    (query) => this.api.getRecipes(query),
    'CreationDate',
  );
  readonly busyId = signal<string | null>(null);
  readonly actionError = signal('');
  protected readonly isVideo = isVideoUrl;

  constructor() {
    this.list.load(0);
  }

  remove(recipe: Recipe): void {
    if (this.busyId() || !confirm(this.i18n.t('recipe.confirmDelete', { name: recipe.name }))) {
      return;
    }
    this.busyId.set(recipe.id);
    this.actionError.set('');
    this.recipesApi.delete(recipe.id).subscribe({
      next: () => {
        this.busyId.set(null);
        this.list.load();
      },
      error: (err) => {
        this.busyId.set(null);
        this.actionError.set(this.i18n.error(err));
      },
    });
  }
}
