import { Injectable, signal } from '@angular/core';
import { catchError, Observable, of, tap } from 'rxjs';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { environment } from '../../../environments/environment';

type AuthRespuesta = { exito: boolean; mensaje: string; datos: any; errores: string[] };

const TOKEN_KEY = 'accessToken';
const REFRESH_KEY = 'refreshToken';
const USER_KEY = 'hotelAdminUsuario';

@Injectable({ providedIn: 'root' })
export class AuthService {
  usuarioActual = signal<any | null>(null);
  estaAutenticado = signal<boolean>(false);
  roles = signal<string[]>([]);
  permisos = signal<string[]>([]);

  private apiUrl = environment.apiUrl;

  constructor(private http: HttpClient, private router: Router) {
    this.cargarSesionInicial();
  }

  login(credentials: { usuarioOEmail: string; password: string }): Observable<AuthRespuesta> {
    return this.http.post<AuthRespuesta>(this.apiUrl + '/auth/login', credentials).pipe(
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

  refreshToken(refreshToken: string): Observable<AuthRespuesta> {
    return this.http.post<AuthRespuesta>(this.apiUrl + '/auth/refresh', { refreshToken }).pipe(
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

  // Cierra la sesión: avisa al servidor, borra TODO el almacenamiento y vuelve al login
  logout(): Observable<void> {
    const token = this.obtenerToken();
    const refreshToken = this.obtenerRefreshToken();
    if (token && refreshToken) {
      this.http.post(this.apiUrl + '/auth/logout', { refreshToken }).pipe(
        catchError((err) => {
          console.warn('Error al cerrar sesión en el servidor:', err);
          return of(null);
        })
      ).subscribe();
    }
    this.limpiarSesion();
    this.router.navigateByUrl('/login', { replaceUrl: true });
    return of(void 0);
  }

  // Limpia sesión local (token, usuario, señales y localStorage completo) sin llamar al servidor
  limpiarSesion(): void {
    try {
      sessionStorage.clear();
      localStorage.clear();
    } catch (e) {
      console.error('Error al limpiar almacenamiento:', e);
    }
    this.usuarioActual.set(null);
    this.estaAutenticado.set(false);
    this.roles.set([]);
    this.permisos.set([]);
  }

  obtenerToken(): string | null {
    try {
      return sessionStorage.getItem(TOKEN_KEY);
    } catch {
      return null;
    }
  }

  obtenerRefreshToken(): string | null {
    try {
      return sessionStorage.getItem(REFRESH_KEY);
    } catch {
      return null;
    }
  }

  estaAutenticadoO(): boolean {
    return this.obtenerToken() !== null && this.estaAutenticado();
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
      const usuario = {
        usuarioId: dto.usuarioId,
        nombreUsuario: dto.nombreUsuario,
        nombreCompleto: dto.nombreCompleto,
        email: dto.email,
        roles: dto.roles || [],
        permisos: dto.permisos || []
      };
      sessionStorage.setItem(TOKEN_KEY, dto.accessToken);
      sessionStorage.setItem(REFRESH_KEY, dto.refreshToken);
      sessionStorage.setItem(USER_KEY, JSON.stringify(usuario));
      this.usuarioActual.set(usuario);
      this.roles.set(usuario.roles);
      this.permisos.set(usuario.permisos);
      this.estaAutenticado.set(true);
    } catch (e) {
      console.error('Error al guardar sesión:', e);
    }
  }

  // Al recargar la página se recupera usuario, roles y permisos (el menú no queda vacío)
  private cargarSesionInicial(): void {
    try {
      const token = sessionStorage.getItem(TOKEN_KEY);
      const refresh = sessionStorage.getItem(REFRESH_KEY);
      if (!token || !refresh) return;

      const raw = sessionStorage.getItem(USER_KEY);
      const usuario = raw ? JSON.parse(raw) : { usuarioId: 0, nombreUsuario: '', nombreCompleto: '', email: '', roles: [], permisos: [] };
      this.usuarioActual.set(usuario);
      this.roles.set(usuario.roles || []);
      this.permisos.set(usuario.permisos || []);
      this.estaAutenticado.set(true);
    } catch (e) {
      console.warn('Error al cargar sesión inicial:', e);
    }
  }
}
