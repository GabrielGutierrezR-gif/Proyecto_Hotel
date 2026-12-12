import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../auth/auth.service';

export const authGuard: CanActivateFn = (route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  // Verificar que hay sesión activa (token y usuario)
  if (!auth.estaAutenticadoO()) {
    router.navigate(['/login']);
    return false;
  }

  // Opcional: bloquear si el token está a punto de expirar (por ejemplo, dentro de los próximos 5 minutos)
  // const expiracion = auth.usuarioActual()?.expiracionAccessToken;
  // if (expiracion) {
  //   const ahora = new Date().getTime();
  //   const falta = (expiracion as string).getTime() - ahora;
  //   if (falta < 5 * 60 * 1000) {
  //     // Podríamos llamar a refreshToken aquí si lo deseamos
  //   }
  // }

  return true;
};