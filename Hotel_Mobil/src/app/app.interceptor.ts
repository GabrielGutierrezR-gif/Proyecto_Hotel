import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { environment } from '../environments/environment';
import { AuthService } from './services/auth.service';

// Rutas del API que no requieren sesión: un 401 ahí es "credenciales inválidas", no "sesión vencida"
const RUTAS_PUBLICAS = /\/auth\/(login|registro|refresh)/i;

export const jwtInterceptor: HttpInterceptorFn = (req, next) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  const esApi = req.url.startsWith(environment.apiUrl);
  const token = authService.token;

  // Authorization: Bearer <token> en TODAS las peticiones al API
  if (esApi && token && !req.headers.has('Authorization')) {
    req = req.clone({ setHeaders: { Authorization: `Bearer ${token}` } });
  }

  const publica = RUTAS_PUBLICAS.test(req.url);

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      // Sesión vencida o token inválido: se limpia todo y se vuelve al login sin quedarse bloqueado
      if (esApi && error.status === 401 && !publica) {
        authService.limpiarSesion();
        router.navigateByUrl('/login', { replaceUrl: true });
      }
      return throwError(() => error);
    })
  );
};
