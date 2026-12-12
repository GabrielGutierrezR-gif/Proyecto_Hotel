import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';

interface NavItem {
  label: string;
  route: string;
  roles: string[];
}

@Component({
  selector: 'app-main-layout',
  standalone: true,
  imports: [CommonModule, RouterLink, RouterLinkActive, RouterOutlet],
  template: `
    <div class="layout-shell">
      <aside class="sidebar" [class.collapsed]="collapsed()">
        <div class="brand">
          @if (!collapsed()) {
            <div>
              <h2>Hotel Admin</h2>
              <small>{{ rolesTexto() }}</small>
            </div>
          }
          <button type="button" class="toggle-btn" (click)="collapsed.set(!collapsed())">
            {{ collapsed() ? '»' : '«' }}
          </button>
        </div>

        <nav class="nav-list">
          @for (item of menuVisible(); track item.route) {
            <a [routerLink]="item.route" routerLinkActive="active" class="nav-link">
              {{ item.label }}
            </a>
          }
        </nav>

        <div class="sidebar-footer">
          @if (!collapsed()) {
            <p class="user-name">{{ auth.usuarioActual()?.nombreCompleto || auth.usuarioActual()?.nombreUsuario }}</p>
          }
          <button type="button" class="logout-btn" (click)="auth.logout()">
            Cerrar sesión
          </button>
        </div>
      </aside>

      <main class="main-content">
        <router-outlet />
      </main>
    </div>
  `,
  styles: [`
    .layout-shell { display: flex; min-height: 100vh; background: #f4f6f9; }
    .sidebar { width: 250px; background: #1e293b; color: #f8fafc; display: flex; flex-direction: column; justify-content: space-between; padding: 1rem; transition: width 0.2s ease; }
    .sidebar.collapsed { width: 72px; }
    .brand { display: flex; align-items: center; justify-content: space-between; gap: 0.5rem; margin-bottom: 1.5rem; }
    .brand h2 { margin: 0; font-size: 1.1rem; }
    .brand small { color: #94a3b8; font-size: 0.75rem; }
    .toggle-btn { background: #334155; color: #fff; border: none; border-radius: 6px; padding: 0.25rem 0.5rem; cursor: pointer; }
    .nav-list { display: flex; flex-direction: column; gap: 0.4rem; flex: 1; }
    .nav-link { color: #cbd5e1; text-decoration: none; padding: 0.65rem 0.85rem; border-radius: 8px; font-weight: 500; }
    .nav-link:hover, .nav-link.active { background: #2563eb; color: #ffffff; }
    .sidebar-footer { border-top: 1px solid #334155; padding-top: 0.85rem; }
    .user-name { margin: 0 0 0.5rem; font-size: 0.85rem; color: #e2e8f0; }
    .logout-btn { width: 100%; background: #dc2626; color: #fff; border: none; border-radius: 8px; padding: 0.6rem; cursor: pointer; font-weight: 600; }
    .main-content { flex: 1; padding: 1.5rem; overflow-y: auto; }
  `]
})
export class MainLayoutComponent {
  readonly auth = inject(AuthService);
  readonly collapsed = signal(false);

  private readonly navItems: NavItem[] = [
    { label: 'Dashboard', route: '/dashboard', roles: [] },
    { label: 'Habitaciones', route: '/habitaciones', roles: ['Admin', 'Administrador', 'Recepcionista', 'Supervisor'] },
    { label: 'Clientes', route: '/clientes', roles: ['Admin', 'Administrador', 'Recepcionista', 'Supervisor'] },
    { label: 'Reservaciones', route: '/reservaciones', roles: [] },
    { label: 'Estadías y Pagos', route: '/operaciones', roles: ['Admin', 'Administrador', 'Recepcionista', 'Cajero', 'Supervisor'] },
    { label: 'Restaurante', route: '/pedidos', roles: [] },
    { label: 'Catálogos', route: '/catalogos', roles: ['Admin', 'Administrador', 'Supervisor'] },
    { label: 'Auditoría', route: '/auditoria', roles: ['Admin', 'Administrador', 'Auditor', 'Supervisor'] }
  ];

  menuVisible(): NavItem[] {
    return this.navItems.filter(item => item.roles.length === 0 || this.auth.tieneRol(item.roles));
  }

  rolesTexto(): string {
    return this.auth.roles().join(', ') || 'Usuario';
  }
}
