import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, NavigationEnd, Router, RouterLink, RouterOutlet } from '@angular/router';
import { filter, map } from 'rxjs';
import { AuthService } from './core/auth/auth.service';
import { Header } from './layout/header/header';
import { NotificationToasts } from './layout/notification-toasts/notification-toasts';
import { TranslatePipe } from './shared/pipes/translate.pipe';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, Header, NotificationToasts, TranslatePipe],
  templateUrl: './app.html',
})
export class App {
  private readonly route = inject(ActivatedRoute);
  protected readonly auth = inject(AuthService);

  /** Routes with `data: { fullBleed: true }` (the feed) take the whole area under the header. */
  protected readonly fullBleed = toSignal(
    inject(Router).events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map(() => {
        let route = this.route.snapshot;
        while (route.firstChild) {
          route = route.firstChild;
        }
        return route.data['fullBleed'] === true;
      }),
    ),
    { initialValue: false },
  );
}
