import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthService } from '../services/auth.service';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const authService = inject(AuthService);
  const router = inject(Router);
  const token = authService.getToken();

  const request = token
    ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : req;

  return next(request).pipe(
    catchError((error: unknown) => {
      const status = (error as { status?: number } | null)?.status;
      const isLoginCall = req.url.includes('/api/Auth/login');

      // Expired or revoked session: clear local state and return to login.
      if (status === 401 && !isLoginCall) {
        authService.logout();
        router.navigate(['/login']);
      }

      // The temporary-password gate: route the user to the change-password
      // page instead of showing a generic failure.
      const body = (error as { error?: { mustChangePassword?: boolean } })
        ?.error;

      if (status === 403 && body?.mustChangePassword) {
        authService.setNeedsPasswordChange(true);
        router.navigate(['/change-password']);
      }

      return throwError(() => error);
    }),
  );
};
