
import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth';

export const roleGuard: CanActivateFn = (route) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (!authService.isAuthenticated()) {
    return router.createUrlTree(['/login']);
  }

  const allowedRoles = route.data['roles'] as string[] | undefined;
  const userRoles = authService.getRoles();

  if (
    allowedRoles &&
    allowedRoles.some(role => userRoles.includes(role.toUpperCase()))
  ) {
    return true;
  }

  // Redirection selon le rôle
  if (userRoles.includes('ADMIN')) {
    return router.createUrlTree(['/admin']);
  }

  if (userRoles.includes('MEDECIN')) {
    return router.createUrlTree(['/medecin']);
  }

  if (userRoles.includes('PHARMACIEN')) {
    return router.createUrlTree(['/pharmacien']);
  }

  if (userRoles.includes('PATIENT')) {
    return router.createUrlTree(['/patient']);
  }

  authService.logout();
  return router.createUrlTree(['/login']);
};
