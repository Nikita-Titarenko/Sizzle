import { DatePipe } from '@angular/common';
import { Component, ElementRef, inject, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AdminApi } from '../../../core/api/admin.api';
import { AuthService } from '../../../core/auth/auth.service';
import { I18n } from '../../../core/i18n/i18n.service';
import { UserListItem, UsersSortBy } from '../../../core/models';
import { PagedList } from '../../../core/utils/paged-list';
import { Loader } from '../../../shared/components/loader/loader';
import { Pager } from '../../../shared/components/pager/pager';
import { SortHeader } from '../../../shared/components/sort-header/sort-header';
import { StatusView } from '../../../shared/components/status-view/status-view';
import { UserAvatar } from '../../../shared/components/user-avatar/user-avatar';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';

/** Every account, with bans: an admin bans for a number of days or forever, always with a reason. */
@Component({
  selector: 'app-admin-users',
  imports: [
    TranslatePipe,
    DatePipe,
    FormsModule,
    RouterLink,
    Loader,
    Pager,
    SortHeader,
    StatusView,
    UserAvatar,
  ],
  templateUrl: './admin-users.html',
})
export class AdminUsers {
  private readonly api = inject(AdminApi);
  private readonly i18n = inject(I18n);
  protected readonly auth = inject(AuthService);

  readonly list = new PagedList<UserListItem, UsersSortBy>(
    (query) => this.api.getUsers(query),
    'Name',
    'Asc',
  );
  readonly busyId = signal<string | null>(null);
  readonly actionError = signal('');

  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('banDialog');
  readonly banTarget = signal<UserListItem | null>(null);
  readonly banForever = signal(false);
  readonly banDays = signal<number | null>(7);
  readonly banReason = signal('');
  readonly banError = signal('');

  constructor() {
    this.list.load(0);
  }

  isBanned(user: UserListItem): boolean {
    return (
      user.isBannedForever ||
      (!!user.bannedUntilUtc && new Date(user.bannedUntilUtc).getTime() > Date.now())
    );
  }

  openBan(user: UserListItem): void {
    this.banTarget.set(user);
    this.banForever.set(false);
    this.banDays.set(7);
    this.banReason.set('');
    this.banError.set('');
    this.dialog().nativeElement.showModal();
  }

  closeBan(): void {
    this.dialog().nativeElement.close();
    this.banTarget.set(null);
  }

  ban(): void {
    const user = this.banTarget();
    const days = this.banForever() ? null : Math.floor(this.banDays() ?? 0);
    const reason = this.banReason().trim();
    if (!user || this.busyId()) {
      return;
    }
    if (days !== null && days < 1) {
      this.banError.set(this.i18n.t('admin.users.daysInvalid'));
      return;
    }
    if (!reason) {
      this.banError.set(this.i18n.t('admin.users.reasonRequired'));
      return;
    }
    this.busyId.set(user.id);
    this.api.banUser(user.id, days, reason).subscribe({
      next: () => {
        this.busyId.set(null);
        this.list.update(
          (u) => u.id === user.id,
          (u) => ({
            ...u,
            isBannedForever: days === null,
            bannedUntilUtc:
              days === null ? null : new Date(Date.now() + days * 864e5).toISOString(),
          }),
        );
        this.closeBan();
      },
      error: (err) => {
        this.busyId.set(null);
        this.banError.set(this.i18n.error(err));
      },
    });
  }

  unban(user: UserListItem): void {
    if (this.busyId() || !confirm(this.i18n.t('admin.users.confirmUnban', { name: user.name }))) {
      return;
    }
    this.busyId.set(user.id);
    this.actionError.set('');
    this.api.unbanUser(user.id).subscribe({
      next: () => {
        this.busyId.set(null);
        this.list.update(
          (u) => u.id === user.id,
          (u) => ({ ...u, isBannedForever: false, bannedUntilUtc: null }),
        );
      },
      error: (err) => {
        this.busyId.set(null);
        this.actionError.set(this.i18n.error(err));
      },
    });
  }
}
