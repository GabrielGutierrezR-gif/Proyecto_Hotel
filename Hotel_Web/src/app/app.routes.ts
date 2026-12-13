import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';
import { LoginComponent } from './pages/login/login.component';
import { MainLayoutComponent } from './shared/layout/main-layout.component';
import { DashboardComponent } from './pages/dashboard/dashboard.component';
import { HabitacionesComponent } from './pages/habitaciones/habitaciones.component';
import { CatalogosComponent } from './pages/catalogos/catalogos.component';
import { ClientesComponent } from './pages/clientes/clientes.component';
import { ReservacionesComponent } from './pages/reservaciones/reservaciones.component';
import { OperacionesComponent } from './pages/operaciones/operaciones.component';
import { PedidosComponent } from './pages/pedidos/pedidos.component';
import { AuditoriaComponent } from './pages/auditoria/auditoria.component';

export const routes: Routes = [
  { path: 'login', component: LoginComponent },
  {
    path: '',
    component: MainLayoutComponent,
    canActivate: [authGuard],
    children: [
      { path: 'dashboard', component: DashboardComponent },
      { path: 'habitaciones', component: HabitacionesComponent },
      { path: 'catalogos', component: CatalogosComponent },
      { path: 'clientes', component: ClientesComponent },
      { path: 'reservaciones', component: ReservacionesComponent },
      { path: 'operaciones', component: OperacionesComponent },
      { path: 'pedidos', component: PedidosComponent },
      { path: 'auditoria', component: AuditoriaComponent },
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' }
    ]
  },
  { path: '**', redirectTo: 'dashboard' }
];