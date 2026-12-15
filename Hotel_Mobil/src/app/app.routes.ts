import { Routes } from '@angular/router';
import { authGuard } from './guards/auth.guard';

export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () => import('./pages/login/login.page').then((m) => m.LoginPage)
  },
  {
    path: 'tabs',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/tabs/tabs.page').then((m) => m.TabsPage),
    children: [
      {
        path: 'habitaciones',
        loadComponent: () => import('./pages/tabs/habitaciones.page').then((m) => m.HabitacionesPage)
      },
      {
        path: 'reservaciones',
        loadComponent: () => import('./pages/tabs/reservaciones.page').then((m) => m.ReservacionesPage)
      },
      {
        path: 'restaurante',
        loadComponent: () => import('./pages/tabs/restaurante.page').then((m) => m.RestaurantePage)
      },
      {
        path: 'perfil',
        loadComponent: () => import('./pages/tabs/perfil.page').then((m) => m.PerfilPage)
      },
      { path: '', redirectTo: 'habitaciones', pathMatch: 'full' }
    ]
  },
  { path: '', redirectTo: 'login', pathMatch: 'full' },
  { path: '**', redirectTo: 'login' }
];
