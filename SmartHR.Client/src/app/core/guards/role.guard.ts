import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import type { UserRole } from '../models/auth.model';
import { AuthService } from '../services/auth.service';

export const roleGuard = (...allowedRoles: UserRole[]): CanActivateFn => {
  return () => {
    const authService = inject(AuthService);
    const router = inject(Router);

    if (!authService.isLoggedIn()) {
      return router.createUrlTree(['/login']);
    }

    const role = authService.getRole();

    if (role) {
      return allowedRoles.includes(role)
        ? true
        : router.createUrlTree(['/dashboard']);
    }

    return authService.loadProfile().pipe(
      map((profile) =>
        allowedRoles.includes(profile.role)
          ? true
          : router.createUrlTree(['/dashboard']),
      ),
      catchError(() => {
        authService.logout();
        return of(router.createUrlTree(['/login']));
      }),
    );
  };
};

export const superAdminGuard = roleGuard('SuperAdmin');

export const hrOrAboveGuard = roleGuard('SuperAdmin', 'HR');

/**
 * Only accessible while the temporary-password change is pending. Accounts
 * that already changed their password are sent to the dashboard.
 */
export const passwordChangeGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (!authService.isLoggedIn()) {
    return router.createUrlTree(['/login']);
  }

  return authService.needsPasswordChange()
    ? true
    : router.createUrlTree(['/dashboard']);
};
