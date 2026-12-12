import { Component, inject } from '@angular/core';
import { FormBuilder, FormGroup, Validators, ReactiveFormsModule } from '@angular/forms';
import { AuthService } from '../../core/auth/auth.service';
import { Router } from '@angular/router';
import { takeUntil } from 'rxjs/operators';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <div class="login-page">
      <div class="login-card">
        <div class="login-header">
          <h2><i class="fas fa-hotel"></i> Hotel Login</h2>
        </div>
        
        <form [formGroup]="loginForm" (ngSubmit)="onSubmit()" class="login-form">
          <div class="form-group">
            <label>Usuario o Correo</label>
            <input type="text" formControlName="usuarioOEmail" placeholder="usuario o correo electrónico" class="form-control" required>
          </div>
          
          <div class="form-group">
            <label>Contraseña</label>
            <input type="password" formControlName="password" placeholder="contraseña" class="form-control" required>
          </div>
          
          <button type="submit" [disabled]="isLoading" class="btn btn-primary w-100">
            <i *ngIf="isLoading" class="fas fa-spinner fa-spin me-2"></i>
            <span *ngIf="!isLoading">Iniciar Sesión</span>
            <span *ngIf="isLoading">Cargando...</span>
          </button>
        </form>
      </div>
      
      <div class="login-footer">
        <p>¿No tienes cuenta? <a routerNavigate="/register">Regístrate</a></p>
      </div>
    </div>
  `,
  styles: [`
    .login-page {
      min-height: 100vh;
      background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
      display: flex;
      align-items: center;
      justify-content: center;
      padding: 20px;
    }
    .login-card {
      background: white;
      padding: 40px 30px;
      border-radius: 10px;
      box-shadow: 0 10px 30px rgba(0,0,0,0.1);
      width: 100%;
      max-width: 400px;
    }
    .login-header {
      text-align: center;
      margin-bottom: 30px;
    }
    .login-header h2 {
      color: #4a148c;
      margin-bottom: 10px;
    }
    .login-form .form-group {
      margin-bottom: 20px;
    }
    .login-form .form-group label {
      display: block;
      margin-bottom: 8px;
      font-weight: 500;
      color: #555;
    }
    .login-form .form-control {
      width: 100%;
      padding: 10px 12px;
      border: 1px solid #ddd;
      border-radius: 6px;
      font-size: 14px;
      box-sizing: border-box;
    }
    .login-form .form-control:focus {
      border-color: #4a148c;
      outline: none;
      box-shadow: 0 0 0 2px rgba(74,20,140,0.15);
    }
    .login-footer {
      margin-top: 20px;
      text-align: center;
      font-size: 14px;
      color: #666;
    }
    .login-footer a {
      color: #4a148c;
      text-decoration: none;
    }
    .btn-primary {
      background: #4a148c;
      color: white;
      border: none;
      padding: 12px;
      border-radius: 6px;
      font-size: 14px;
      font-weight: 500;
      cursor: pointer;
      transition: background 0.3s;
    }
    .btn-primary:hover {
      background: #3d1070;
    }
    .btn-primary:focus {
      outline: none;
      box-shadow: 0 0 0 2px rgba(74,20,140,0.3);
    }
  `
])
export class LoginComponent {
  private fb = inject(FormBuilder);
  private auth = inject(AuthService);
  private router = inject(Router);

  loginForm = this.fb.nonNullable.group({
    usuarioOEmail: ['', [Validators.required]],
    password: ['', [Validators.required]]
  });

  isLoading = false;

  ngOnInit(): void {
    // Si ya está autenticado, redirigir al panel
    if (this.auth.estaAutenticadoO()) {
      this.router.navigate(['/']);
    }
  }

  onSubmit(): void {
    if (this.loginForm.invalid) return;

    this.isLoading = true;
    const credentials = this.loginForm.getRawValue();

    this.auth.login(credentials).subscribe({
      next: (respuesta) => {
        this.isLoading = false;
        if (respuesta.exito && respuesta.datos) {
          this.router.navigate(['/']);
        } else {
          // Mostrar error
          alert(respuesta.mensaje || 'Error en el inicio de sesión');
        }
      },
      error: (error) => {
        this.isLoading = false;
        alert('Error de conexión. Por favor intente nuevamente.');
        console.error('Login error:', error);
      }
    });
  }
}