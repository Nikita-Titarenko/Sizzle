import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { ApiError, ErrorKeys } from '../models';
import { AuthService } from './auth.service';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const token = auth.token();
  const request = token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req;

  return next(request).pipe(
    catchError((err) => {
      if (err.status === 401 && token) {
        auth.logout();
        router.navigate(['/login'], { queryParams: { returnUrl: router.url } });
      } else if (err.status === 403 && token && isBanError(err.error)) {
        auth.banned.set(true);
      }
      return throwError(() => err);
    }),
  );
};

/** UserBannedMiddleware answers every blocked request with this message. */
function isBanError(body: unknown): boolean {
  return (
    Array.isArray(body) &&
    body.some((e: ApiError) => e?.key === ErrorKeys.forbidden && /banned/i.test(e.message ?? ''))
  );
}
