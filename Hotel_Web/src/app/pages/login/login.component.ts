import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  template: `
    <div class="login-page">
      <div class="login-card">
        <div class="login-header">
          <h2>Sistema Hotelero</h2>
          <p>Inicia sesión para continuar</p>
        </div>

        <form [formGroup]="loginForm" (ngSubmit)="onSubmit()" class="login-form">
          <div class="form-group">
            <label>Usuario o Correo</label>
            <input type="text" formControlName="usuarioOEmail" placeholder="usuario o correo electrónico" />
          </div>

          <div class="form-group">
            <label>Contraseña</label>
            <input type="password" formControlName="password" placeholder="contraseña" />
          </div>

          @if (errorMsg()) {
            <div class="error-banner">{{ errorMsg() }}</div>
          }

          <button type="submit" [disabled]="loginForm.invalid || isLoading()">
            {{ isLoading() ? 'Ingresando...' : 'Iniciar Sesión' }}
          </button>
        </form>
      </div>
    </div>
  `,
  styles: [`
    .login-page { min-height: 100vh; display: flex; align-items: center; justify-content: center; background: #0f172a; padding: 1rem; }
    .login-card { width: 100%; max-width: 400px; background: #ffffff; border-radius: 12px; padding: 2rem; box-shadow: 0 10px 25px rgba(0,0,0,0.25); }
    .login-header { text-align: center; margin-bottom: 1.5rem; }
    .login-header h2 { margin: 0 0 0.25rem; color: #1e293b; }
    .login-header p { margin: 0; color: #64748b; font-size: 0.9rem; }
    .form-group { margin-bottom: 1rem; display: flex; flex-direction: column; gap: 0.35rem; }
    label { font-weight: 600; font-size: 0.85rem; color: #334155; }
    input { padding: 0.65rem 0.85rem; border: 1px solid #cbd5e1; border-radius: 8px; font-size: 0.95rem; }
    .error-banner { background: #fee2e2; color: #b91c1c; padding: 0.6rem; border-radius: 8px; font-size: 0.85rem; margin-bottom: 1rem; }
    button { width: 100%; padding: 0.75rem; background: #2563eb; color: #fff; border: none; border-radius: 8px; font-weight: 600; cursor: pointer; }
    button:disabled { opacity: 0.6; cursor: not-allowed; }
  `]
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly isLoading = signal(false);
  readonly errorMsg = signal('');

  readonly loginForm = this.fb.nonNullable.group({
    usuarioOEmail: ['', Validators.required],
    password: ['', Validators.required]
  });

  onSubmit(): void {
    if (this.loginForm.invalid) return;
    this.isLoading.set(true);
    this.errorMsg.set('');

    this.auth.login(this.loginForm.getRawValue()).subscribe({
      next: (res) => {
        this.isLoading.set(false);
        if (res.exito) {
          this.router.navigate(['/dashboard']);
        } else {
          this.errorMsg.set(res.mensaje || 'Credenciales inválidas');
        }
      },
      error: (err) => {
        this.isLoading.set(false);
        this.errorMsg.set(err?.error?.mensaje || 'No se pudo conectar con el servidor');
      }
    });
  }
}
