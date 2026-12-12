import { inject } from '@angular/core';
import { HttpInterceptorFn, HttpRequest, HttpHandlerFn, HttpEvent, HttpErrorResponse } from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError, switchMap } from 'rxjs/operators';
import { AuthService } from '../auth/auth.service';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);

  const excluirRutas = ['/auth/login', '/auth/refresh'];
  const apiUrl = 'http://localhost:5069/api';
  const debeExcluir = excluirRutas.some(r => req.url.startsWith(apiUrl + r));

  if (!debeExcluir) {
    const token = auth.obtenerToken();
    if (token) {
      req = req.clone({
        setHeaders: {
          Authorization: `Bearer ${token}`
        }
      });
    }
  }

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      if (error.status === 401 && !req.url.includes('/auth/refresh')) {
        const refreshToken = auth.obtenerRefreshToken();
        if (!refreshToken) {
          return throwError(() => error);
        }
        return auth.refreshToken(refreshToken).pipe(
          switchMap((refreshResp) => {
            if (refreshResp.exito && refreshResp.datos) {
              sessionStorage.setItem('accessToken', refreshResp.datos.accessToken);
              sessionStorage.setItem('refreshToken', refreshResp.datos.refreshToken);
              const tokenNuevo = refreshResp.datos.accessToken;
              const reqRepetida = req.clone({
                setHeaders: {
                  Authorization: `Bearer ${tokenNuevo}`
                }
              });
              return next(reqRepetida);
            } else {
              sessionStorage.removeItem('accessToken');
              sessionStorage.removeItem('refreshToken');
              return throwError(() => error);
            }
          }),
          catchError((err) => {
            sessionStorage.removeItem('accessToken');
            sessionStorage.removeItem('refreshToken');
            return throwError(() => error);
          })
        );
      }

      if (error.status === 403) {
        sessionStorage.removeItem('accessToken');
        sessionStorage.removeItem('refreshToken');
        return throwError(() => error);
      }

      return throwError(() => error);
    })
  );
};