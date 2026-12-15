import { Component, ChangeDetectorRef } from "@angular/core";
import { CommonModule } from "@angular/common";
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from "@angular/forms";
import { Router } from "@angular/router";
import { IonHeader, IonToolbar, IonTitle, IonContent, IonCard, IonCardHeader, IonCardTitle, IonCardContent, IonItem, IonLabel, IonInput, IonButton } from "@ionic/angular";
import { AuthService } from "../../services/auth.service";

@Component({
  selector: "app-login",
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, IonHeader, IonToolbar, IonTitle, IonContent, IonCard, IonCardHeader, IonCardTitle, IonCardContent, IonItem, IonLabel, IonInput, IonButton],
  templateUrl: "./login.page.html",
  styleUrls: ["./login.page.scss"]
})
export class LoginPage {
  form: FormGroup;
  registroForm: FormGroup;
  modoRegistro = false;
  error = "";
  cargando = false;

  constructor(private fb: FormBuilder, private auth: AuthService, private router: Router, private cdr: ChangeDetectorRef) {
    this.form = this.fb.group({
      usuarioOEmail: ["", Validators.required],
      password: ["", Validators.required]
    });
    this.registroForm = this.fb.group({
      nombreCompleto: ["", [Validators.required, Validators.minLength(3)]],
      nombreUsuario: ["", [Validators.required, Validators.minLength(3), Validators.pattern(/^\S+$/)]],
      email: ["", [Validators.required, Validators.email]],
      password: ["", [Validators.required, Validators.minLength(6)]]
    });
  }

  ionViewWillEnter() {
    this.cargando = false;
    this.error = "";
    this.modoRegistro = false;
    this.form.reset({ usuarioOEmail: "", password: "" });
    this.registroForm.reset({ nombreCompleto: "", nombreUsuario: "", email: "", password: "" });
    this.cdr.detectChanges();
  }

  alternarModo() {
    this.modoRegistro = !this.modoRegistro;
    this.error = "";
    this.cdr.detectChanges();
  }

  onSubmit() {
    if (this.form.invalid) {
      this.error = "Ingresa tu usuario o correo y tu contraseña.";
      return;
    }
    this.cargando = true;
    this.error = "";
    this.cdr.detectChanges();
    this.auth.login(this.form.value).subscribe({
      next: () => {
        this.cargando = false;
        this.cdr.detectChanges();
        this.router.navigate(["/tabs/habitaciones"]);
      },
      error: (err) => {
        this.cargando = false;
        this.error = err?.error?.mensaje || "Credenciales inválidas o servidor no disponible.";
        this.cdr.detectChanges();
      }
    });
  }

  onRegistrar() {
    if (this.registroForm.invalid) {
      this.registroForm.markAllAsTouched();
      const c = this.registroForm.controls;
      if (c["nombreCompleto"].invalid) {
        this.error = "Ingresa tu nombre completo (mínimo 3 caracteres).";
      } else if (c["nombreUsuario"].invalid) {
        this.error = "El nombre de usuario debe tener al menos 3 caracteres y no contener espacios.";
      } else if (c["email"].invalid) {
        this.error = "Ingresa un correo electrónico válido (ej. nombre@dominio.com).";
      } else {
        this.error = "La contraseña debe tener al menos 6 caracteres.";
      }
      return;
    }
    this.cargando = true;
    this.error = "";
    this.cdr.detectChanges();
    this.auth.registrar(this.registroForm.value).subscribe({
      next: () => {
        this.cargando = false;
        this.cdr.detectChanges();
        this.router.navigate(["/tabs/habitaciones"]);
      },
      error: (err) => {
        this.cargando = false;
        this.error = err?.error?.mensaje || err?.error?.title || "No se pudo completar el registro.";
        this.cdr.detectChanges();
      }
    });
  }
}