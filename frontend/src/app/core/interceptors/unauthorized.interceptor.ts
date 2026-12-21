import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from '../services/auth.service';
import { StoreService } from '../services/store.service';

const anonymousAuthPaths = [
  '/auth/login',
  '/auth/register',
  '/auth/verify-otp',
  '/auth/resend-otp',
  '/auth/forgot-password',
  '/auth/reset-password'
];
let navigationStarted = false;

export const unauthorizedInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const store = inject(StoreService);
  const router = inject(Router);

  return next(request).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && error.status === 401) {
        if (request.url.startsWith(environment.apiUrl)) {
          const relativeUrl = request.url.slice(environment.apiUrl.length);
          const isAnonymous = anonymousAuthPaths.some(path =>
            relativeUrl === path || relativeUrl.startsWith(path + '?')
          );
          if (!isAnonymous && !navigationStarted) {
            navigationStarted = true;
            auth.logout();
            store.resetCartCount();
            void router.navigate(['/login'], {
              queryParams: { reason: 'session-expired' }
            });
            queueMicrotask(() => navigationStarted = false);
          }
        }
      }
      return throwError(() => error);
    })
  );
};
