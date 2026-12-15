import { inject } from '@angular/core';
import { HttpInterceptorFn, HttpErrorResponse } from '@angular/common/http';
import { Router } from '@angular/router';
import { throwError } from 'rxjs';
import { catchError, switchMap } from 'rxjs/operators';
import { AuthService } from '../auth/auth.service';
import { environment } from '../../../environments/environment';

// Endpoints sin sesión: un 401 aquí significa "credenciales inválidas", no "sesión vencida"
const RUTAS_PUBLICAS = /\/auth\/(login|registro|refresh)/i;

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  const esApi = req.url.startsWith(environment.apiUrl);
  const publica = RUTAS_PUBLICAS.test(req.url);

  const sesionInvalida = () => {
    auth.limpiarSesion();
    router.navigateByUrl('/login', { replaceUrl: true });
  };

  if (esApi && !publica) {
    const token = auth.obtenerToken();
    if (token) {
      req = req.clone({ setHeaders: { Authorization: `Bearer ${token}` } });
    }
  }

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      // Solo un 401 en una ruta protegida intenta renovar el token; un 403 (falta de permiso) NO cierra la sesión
      if (!(esApi && !publica && error.status === 401)) {
        return throwError(() => error);
      }

      const refreshToken = auth.obtenerRefreshToken();
      if (!refreshToken) {
        sesionInvalida();
        return throwError(() => error);
      }

      return auth.refreshToken(refreshToken).pipe(
        switchMap((refreshResp) => {
          if (refreshResp?.exito && refreshResp.datos?.accessToken) {
            const reqRepetida = req.clone({
              setHeaders: { Authorization: `Bearer ${refreshResp.datos.accessToken}` }
            });
            return next(reqRepetida);
          }
          sesionInvalida();
          return throwError(() => error);
        })
      );
    })
  );
};
