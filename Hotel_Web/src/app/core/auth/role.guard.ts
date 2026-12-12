import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../auth/auth.service';

export const roleGuard = (route: import('@angular/router').ActivatedRouteSnapshot): CanActivateFn => {
  return (routeState) => {
    const auth = inject(AuthService);
    const router = inject(Router);

    // Leer los roles requeridos desde los datos de la ruta
    const rolesRequeridos = route.data['roles'] as string[] | undefined;

    if (!rolesRequeridos || rolesRequeridos.length === 0) {
      // Si no se especifican roles, permitir el acceso (o podría redirigir)
      return true;
    }

    // Validar si el usuario tiene alguno de los roles requeridos
    const tieneAcceso = auth.tieneRol(rolesRequeridos);

    if (!tieneAcceso) {
      router.navigate(['/login']);
      return false;
    }

    return true;
  };
}