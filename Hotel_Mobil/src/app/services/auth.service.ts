import { Injectable, inject, signal } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable, map, tap } from 'rxjs';
import { environment } from '../../environments/environment';
import { AuthDatos, Respuesta, UsuarioSesion } from '../models/hotel.models';

const TOKEN_KEY = 'hotel_mobil_token';
const REFRESH_KEY = 'hotel_mobil_refresh';
const USER_KEY = 'hotel_mobil_user';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);

  private readonly usuarioSignal = signal<UsuarioSesion | null>(this.leerUsuario());
  readonly usuario = this.usuarioSignal.asReadonly();

  get token(): string | null {
    return localStorage.getItem(TOKEN_KEY);
  }

  get usuarioActual(): UsuarioSesion | null {
    return this.usuarioSignal();
  }

  estaAutenticado(): boolean {
    const token = this.token;
    if (!token) return false;
    const exp = this.expiracionMs(token);
    return exp === null || exp > Date.now();
  }

  login(credentials: { usuarioOEmail: string; password: string }): Observable<UsuarioSesion> {
    const payload = {
      usuarioOEmail: (credentials.usuarioOEmail ?? '').trim(),
      password: credentials.password ?? ''
    };

    return this.http.post<Respuesta<AuthDatos>>(`${environment.apiUrl}/Auth/login`, payload).pipe(
      map((res) => {
        if (!res?.exito || !res.datos?.accessToken) {
          throw { status: 401, error: res };
        }
        return res.datos;
      }),
      tap((datos) => this.guardarSesion(datos)),
      map(() => this.usuarioSignal() as UsuarioSesion)
    );
  }

  registrar(datosRegistro: { nombreCompleto: string; nombreUsuario: string; email: string; password: string }): Observable<UsuarioSesion> {
    const payload = {
      nombreCompleto: (datosRegistro.nombreCompleto ?? '').trim(),
      nombreUsuario: (datosRegistro.nombreUsuario ?? '').trim(),
      email: (datosRegistro.email ?? '').trim(),
      password: datosRegistro.password ?? ''
    };

    return this.http.post<Respuesta<AuthDatos>>(`${environment.apiUrl}/Auth/registro`, payload).pipe(
      map((res) => {
        if (!res?.exito || !res.datos?.accessToken) {
          throw { status: 400, error: res };
        }
        return res.datos;
      }),
      tap((datos) => this.guardarSesion(datos)),
      map(() => this.usuarioSignal() as UsuarioSesion)
    );
  }

  private guardarSesion(datos: AuthDatos): void {
    localStorage.setItem(TOKEN_KEY, datos.accessToken);
    localStorage.setItem(REFRESH_KEY, datos.refreshToken ?? '');
    const usuario: UsuarioSesion = {
      usuarioId: datos.usuarioId,
      nombreUsuario: datos.nombreUsuario,
      nombreCompleto: datos.nombreCompleto,
      email: datos.email,
      roles: datos.roles ?? []
    };
    localStorage.setItem(USER_KEY, JSON.stringify(usuario));
    this.usuarioSignal.set(usuario);
  }

  logout(): void {
    const token = this.token;
    const refresh = localStorage.getItem(REFRESH_KEY);

    if (token && refresh) {
      this.http
        .post(
          `${environment.apiUrl}/Auth/logout`,
          { refreshToken: refresh },
          { headers: new HttpHeaders({ Authorization: `Bearer ${token}` }) }
        )
        .subscribe({ error: () => undefined });
    }

    this.limpiarSesion();
  }

  limpiarSesion(): void {
    try {
      localStorage.clear();
    } catch {
      // almacenamiento no disponible
    }
    this.usuarioSignal.set(null);
  }

  private leerUsuario(): UsuarioSesion | null {
    try {
      const raw = localStorage.getItem(USER_KEY);
      return raw ? (JSON.parse(raw) as UsuarioSesion) : null;
    } catch {
      return null;
    }
  }

  private expiracionMs(token: string): number | null {
    try {
      const payload = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
      const datos = JSON.parse(atob(payload));
      return typeof datos.exp === 'number' ? datos.exp * 1000 : null;
    } catch {
      return null;
    }
  }
}