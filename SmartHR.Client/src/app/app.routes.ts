import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';
import {
  hrOrAboveGuard,
  passwordChangeGuard,
  superAdminGuard,
} from './core/guards/role.guard';

export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () =>
      import('./features/login/login').then((m) => m.Login),
  },
  {
    path: 'change-password',
    canActivate: [passwordChangeGuard],
    loadComponent: () =>
      import('./features/change-password/change-password').then(
        (m) => m.ChangePassword,
      ),
  },
  {
    path: '',
    loadComponent: () =>
      import('./layout/shell/shell').then((m) => m.Shell),
    canActivate: [authGuard],
    children: [
      {
        path: 'dashboard',
        canActivate: [hrOrAboveGuard],
        loadComponent: () =>
          import('./features/dashboard/dashboard').then((m) => m.Dashboard),
      },
      {
        path: 'employees',
        canActivate: [hrOrAboveGuard],
        loadComponent: () =>
          import('./features/employees/employees').then((m) => m.Employees),
      },
      {
        path: 'departments',
        canActivate: [hrOrAboveGuard],
        loadComponent: () =>
          import('./features/departments/departments').then(
            (m) => m.Departments,
          ),
      },
      {
        path: 'hr-accounts',
        canActivate: [superAdminGuard],
        loadComponent: () =>
          import('./features/hr-accounts/hr-accounts').then(
            (m) => m.HrAccounts,
          ),
      },
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
    ],
  },
  { path: '**', redirectTo: 'login' },
];
