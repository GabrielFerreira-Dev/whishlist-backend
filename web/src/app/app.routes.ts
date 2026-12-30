import { Routes } from '@angular/router';
import { signedIn } from './core/auth';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'eventos' },
  { path: 'entrar', loadComponent: () => import('./pages/login').then((m) => m.Login) },
  {
    path: 'recuperar-senha',
    loadComponent: () => import('./pages/password').then((m) => m.ForgotPassword),
  },
  {
    path: 'redefinir-senha',
    loadComponent: () => import('./pages/password').then((m) => m.ResetPassword),
  },
  {
    path: 'eventos',
    canActivate: [signedIn],
    loadComponent: () => import('./pages/events').then((m) => m.Events),
  },
  {
    path: 'eventos/:id',
    canActivate: [signedIn],
    loadComponent: () => import('./pages/manage-event').then((m) => m.ManageEvent),
  },
  {
    path: 'lista/:token',
    loadComponent: () => import('./pages/public-list').then((m) => m.PublicList),
  },
  { path: '**', redirectTo: 'eventos' },
];
