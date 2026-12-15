import { Component, effect, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';

interface NavItem {
  label: string;
  icon: string;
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
            <a [routerLink]="item.route" routerLinkActive="active" class="nav-link" [title]="item.label">
              <span class="nav-icon">{{ item.icon }}</span>
              @if (!collapsed()) { <span class="nav-text">{{ item.label }}</span> }
            </a>
          }
        </nav>

        <div class="sidebar-footer">
          @if (!collapsed()) {
            <p class="user-name">{{ auth.usuarioActual()?.nombreCompleto || auth.usuarioActual()?.nombreUsuario }}</p>
          }
          <button type="button" class="theme-btn" (click)="cambiarTema()"
                  [title]="oscuro() ? 'Cambiar a modo claro' : 'Cambiar a modo oscuro'">
            {{ oscuro() ? '☀️' : '🌙' }}
            @if (!collapsed()) { <span>{{ oscuro() ? 'Modo claro' : 'Modo oscuro' }}</span> }
          </button>
          <button type="button" class="logout-btn" (click)="auth.logout()" title="Cerrar sesión">
            @if (collapsed()) { ⏻ } @else { Cerrar sesión }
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
    .sidebar.collapsed { width: 72px; padding: 1rem 0.6rem; }
    .sidebar.collapsed .brand { justify-content: center; }
    .sidebar.collapsed .nav-link { justify-content: center; padding: 0.65rem 0; }
    .brand { display: flex; align-items: center; justify-content: space-between; gap: 0.5rem; margin-bottom: 1.5rem; }
    .brand h2 { margin: 0; font-size: 1.1rem; }
    .brand small { color: #94a3b8; font-size: 0.75rem; }
    .toggle-btn { background: #334155; color: #fff; border: none; border-radius: 6px; padding: 0.25rem 0.5rem; cursor: pointer; }
    .nav-list { display: flex; flex-direction: column; gap: 0.4rem; flex: 1; }
    .sidebar { overflow: hidden; flex-shrink: 0; }
    .nav-link { display: flex; align-items: center; gap: 0.65rem; color: #cbd5e1; text-decoration: none; padding: 0.65rem 0.85rem; border-radius: 8px; font-weight: 500; white-space: nowrap; }
    .nav-icon { width: 1.4rem; text-align: center; font-size: 1.05rem; flex-shrink: 0; }
    .nav-text { overflow: hidden; text-overflow: ellipsis; }
    .nav-link:hover, .nav-link.active { background: #2563eb; color: #ffffff; }
    .sidebar-footer { border-top: 1px solid #334155; padding-top: 0.85rem; }
    .user-name { margin: 0 0 0.5rem; font-size: 0.85rem; color: #e2e8f0; }
    .theme-btn { width: 100%; display: flex; align-items: center; justify-content: center; gap: 0.5rem; background: #334155; color: #f8fafc; border: none; border-radius: 8px; padding: 0.55rem; cursor: pointer; font-weight: 600; margin-bottom: 0.5rem; }
    .theme-btn:hover { background: #475569; }
    .logout-btn { width: 100%; background: #dc2626; color: #fff; border: none; border-radius: 8px; padding: 0.6rem; cursor: pointer; font-weight: 600; }
    .main-content { flex: 1; padding: 1.5rem; overflow-y: auto; }
  `]
})
export class MainLayoutComponent {
  readonly auth = inject(AuthService);
  readonly collapsed = signal(false);

  // Modo oscuro: se guarda en el navegador para que se mantenga al recargar
  readonly oscuro = signal(this.leerTemaGuardado());

  constructor() {
    effect(() => {
      const activo = this.oscuro();
      document.documentElement.classList.toggle('dark', activo);
      try { localStorage.setItem('tema', activo ? 'oscuro' : 'claro'); } catch { /* sin almacenamiento */ }
    });
  }

  cambiarTema(): void {
    this.oscuro.set(!this.oscuro());
  }

  private leerTemaGuardado(): boolean {
    try { return localStorage.getItem('tema') === 'oscuro'; } catch { return false; }
  }

  private readonly navItems: NavItem[] = [
    { label: 'Dashboard', icon: '📊', route: '/dashboard', roles: [] },
    { label: 'Habitaciones', icon: '🛏️', route: '/habitaciones', roles: ['Admin', 'Administrador', 'Recepcionista', 'Supervisor'] },
    { label: 'Clientes', icon: '👥', route: '/clientes', roles: ['Admin', 'Administrador', 'Recepcionista', 'Supervisor'] },
    { label: 'Reservaciones', icon: '📅', route: '/reservaciones', roles: [] },
    { label: 'Estadías y Pagos', icon: '💳', route: '/operaciones', roles: ['Admin', 'Administrador', 'Recepcionista', 'Cajero', 'Supervisor'] },
    { label: 'Restaurante', icon: '🍽️', route: '/pedidos', roles: [] },
    { label: 'Catálogos', icon: '🗂️', route: '/catalogos', roles: ['Admin', 'Administrador', 'Supervisor'] },
    { label: 'Auditoría', icon: '📋', route: '/auditoria', roles: ['Admin', 'Administrador', 'Auditor', 'Supervisor'] }
  ];

  menuVisible(): NavItem[] {
    return this.navItems.filter(item => item.roles.length === 0 || this.auth.tieneRol(item.roles));
  }

  rolesTexto(): string {
    return this.auth.roles().join(', ') || 'Usuario';
  }
}
