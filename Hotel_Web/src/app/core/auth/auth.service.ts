import { Injectable, signal } from '@angular/core';
import { catchError, first, map, Observable, of, tap } from 'rxjs';
import { HttpClient } from '@angular/common/http';

@Injectable({ providedIn: 'root' })
export class AuthService {
  usuarioActual = signal<any | null>(null);
  estaAutenticado = signal<boolean>(false);
  roles = signal<string[]>([]);
  permisos = signal<string[]>([]);

  private apiUrl = 'http://localhost:5069/api';

  constructor(private http: HttpClient) {
    this.cargarSesionInicial().subscribe();
  }

  login(credentials: { usuarioOEmail: string; password: string }): Observable<{ exito: boolean; mensaje: string; datos: any; errores: string[] }> {
    return this.http.post<{ exito: boolean; mensaje: string; datos: any; errores: string[] }>(this.apiUrl + '/auth/login', credentials).pipe(
      tap((respuesta) => {
        if (respuesta.exito && respuesta.datos) {
          this.guardarSesion(respuesta.datos);
        }
      }),
      catchError((error) => {
        console.error('Error en login:', error);
        return of(error);
      })
    );
  }

  refreshToken(refreshToken: string): Observable<{ exito: boolean; mensaje: string; datos: any; errores: string[] }> {
    return this.http.post<{ exito: boolean; mensaje: string; datos: any; errores: string[] }>(this.apiUrl + '/auth/refresh', { refreshToken }).pipe(
      tap((respuesta) => {
        if (respuesta.exito && respuesta.datos) {
          this.guardarSesion(respuesta.datos);
        }
      }),
      catchError((error) => {
        console.error('Error al refrescar token:', error);
        return of(error);
      })
    );
  }

  logout(): Observable<void> {
    const refreshToken = this.obtenerRefreshToken();
    if (refreshToken) {
      this.http.post(this.apiUrl + '/auth/logout', { refreshToken }).subscribe({
        next: () => console.info('Sesión cerrada en el servidor'),
        error: (err) => console.warn('Error al cerrar sesión en el servidor:', err)
      });
    }
    this.limpiarSesion();
    return of(void 0);
  }

  obtenerToken(): string | null {
    try {
      return sessionStorage.getItem('accessToken');
    } catch {
      return null;
    }
  }

  obtenerRefreshToken(): string | null {
    try {
      return sessionStorage.getItem('refreshToken');
    } catch {
      return null;
    }
  }

  estaAutenticadoO(): boolean {
    return this.usuarioActual() != null && this.estaAutenticado();
  }

  tieneRol(rolesPermitidos: string[]): boolean {
    const misRoles = this.roles();
    return rolesPermitidos.some(r => misRoles.includes(r));
  }

  tienePermiso(permiso: string): boolean {
    return this.permisos().includes(permiso);
  }

  getUsuarioActual() {
    return this.usuarioActual();
  }

  esAdmin(): boolean {
    return this.tieneRol(['Admin', 'Supervisor']);
  }

  private guardarSesion(dto: { accessToken: string; refreshToken: string; usuarioId: number; nombreUsuario: string; nombreCompleto: string; email: string; roles: string[]; permisos?: string[] }): void {
    try {
      sessionStorage.setItem('accessToken', dto.accessToken);
      sessionStorage.setItem('refreshToken', dto.refreshToken);
      this.usuarioActual.set({
        usuarioId: dto.usuarioId,
        nombreUsuario: dto.nombreUsuario,
        nombreCompleto: dto.nombreCompleto,
        email: dto.email,
        roles: dto.roles || [],
        permisos: dto.permisos || [],
        accessToken: dto.accessToken,
        refreshToken: dto.refreshToken,
        expiracionAccessToken: new Date(Date.now() + 15 * 60 * 1000).toISOString()
      });
      this.estaAutenticado.set(true);
    } catch (e) {
      console.error('Error al guardar sesión:', e);
    }
  }

  private limpiarSesion(): void {
    try {
      sessionStorage.removeItem('accessToken');
      sessionStorage.removeItem('refreshToken');
      this.usuarioActual.set(null);
      this.estaAutenticado.set(false);
      this.roles.set([]);
      this.permisos.set([]);
    } catch (e) {
      console.error('Error al limpiar sesión:', e);
    }
  }

  private cargarSesionInicial(): Observable<void> {
    try {
      const token = sessionStorage.getItem('accessToken');
      const refresh = sessionStorage.getItem('refreshToken');
      if (token && refresh) {
        this.usuarioActual.set({
          usuarioId: 0,
          nombreUsuario: '',
          nombreCompleto: '',
          email: '',
          roles: [],
          permisos: [],
          accessToken: token,
          refreshToken: refresh,
          expiracionAccessToken: new Date(Date.now() + 15 * 60 * 1000).toISOString()
        });
        this.estaAutenticado.set(true);
      }
    } catch (e) {
      console.warn('Error al cargar sesión inicial:', e);
    }
    return of(void 0);
  }
}