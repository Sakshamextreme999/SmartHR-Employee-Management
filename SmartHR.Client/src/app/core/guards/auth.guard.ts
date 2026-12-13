import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

export const authGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (!authService.isLoggedIn()) {
    return router.createUrlTree(['/login']);
  }

  // Temporary-password accounts may only use the change-password page
  // until the flag is cleared.
  if (authService.needsPasswordChange()) {
    return router.createUrlTree(['/change-password']);
  }

  return true;
};
