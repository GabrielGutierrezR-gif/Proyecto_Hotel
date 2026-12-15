import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  template: `
    <div class="login-wrapper">
      <div class="login-card">
        <h1>Hotel Management</h1>
        <p class="subtitle">Inicia sesión para administrar el sistema</p>

        @if (errorMsg()) {
          <div class="alert-error">{{ errorMsg() }}</div>
        }

        <form [formGroup]="loginForm" (ngSubmit)="iniciarSesion()">
          <div class="field">
            <label>Usuario o Correo</label>
            <input type="text" formControlName="usuario" placeholder="admin@hotel.com" />
          </div>

          <div class="field">
            <label>Contraseña</label>
            <input type="password" formControlName="contrasena" placeholder="••••••••" />
          </div>

          <button type="submit" class="btn-login" [disabled]="loginForm.invalid || cargando()">
            {{ cargando() ? 'Ingresando...' : 'Iniciar Sesión' }}
          </button>
        </form>
      </div>
    </div>
  `,
  styles: [`
    .login-wrapper { min-height: 100vh; display: flex; align-items: center; justify-content: center; background: #0f172a; padding: 1rem; }
    .login-card { background: #fff; width: 100%; max-width: 400px; padding: 2rem; border-radius: 12px; box-shadow: 0 10px 25px rgba(0,0,0,0.25); }
    h1 { margin: 0; color: #0f172a; font-size: 1.6rem; text-align: center; }
    .subtitle { margin: 0.4rem 0 1.5rem; color: #64748b; text-align: center; font-size: 0.9rem; }
    .field { display: flex; flex-direction: column; gap: 0.35rem; margin-bottom: 1rem; }
    label { font-size: 0.85rem; font-weight: 600; color: #334155; }
    input { padding: 0.65rem 0.8rem; border: 1px solid #cbd5e1; border-radius: 8px; font-size: 0.95rem; }
    .btn-login { width: 100%; padding: 0.75rem; background: #2563eb; color: #fff; border: none; border-radius: 8px; font-weight: 600; font-size: 1rem; cursor: pointer; margin-top: 0.5rem; }
    .btn-login:disabled { opacity: 0.6; cursor: not-allowed; }
    .alert-error { background: #fee2e2; color: #b91c1c; padding: 0.65rem; border-radius: 8px; font-size: 0.85rem; margin-bottom: 1rem; text-align: center; }
  `]
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  readonly cargando = signal(false);
  readonly errorMsg = signal('');

  readonly loginForm = this.fb.nonNullable.group({
    usuario: ['', Validators.required],
    contrasena: ['', Validators.required]
  });

  async iniciarSesion(): Promise<void> {
    if (this.loginForm.invalid) return;
    this.cargando.set(true);
    this.errorMsg.set('');

    try {
      const { usuario, contrasena } = this.loginForm.getRawValue();
      const res: any = await firstValueFrom(
        this.authService.login({
          usuarioOEmail: usuario,
          password: contrasena
        })
      );

      if (res?.exito) {
        await this.router.navigate(['/dashboard']);
      } else {
        this.errorMsg.set(res?.mensaje || res?.error?.mensaje || 'Credenciales inválidas.');
      }
    } catch {
      this.errorMsg.set('No se pudo conectar con el servidor. Verifica que la API esté activa.');
    } finally {
      this.cargando.set(false);
    }
  }
}
