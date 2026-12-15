import { Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import {
  IonButton, IonCard, IonCardContent, IonCardHeader, IonCardTitle, IonContent, IonHeader, IonSpinner, IonTitle,
  IonToolbar
} from '@ionic/angular';
import { Perfil } from '../../models/hotel.models';
import { AuthService } from '../../services/auth.service';
import { HotelApiService, mensajeDeError } from '../../services/hotel-api.service';

@Component({
  selector: 'app-perfil',
  standalone: true,
  imports: [IonHeader, IonToolbar, IonTitle, IonContent, IonCard, IonCardHeader, IonCardTitle, IonCardContent, IonButton, IonSpinner],
  templateUrl: './perfil.page.html',
  styleUrls: ['./perfil.page.scss']
})
export class PerfilPage {
  private readonly auth = inject(AuthService);
  private readonly api = inject(HotelApiService);
  private readonly router = inject(Router);

  readonly perfil = signal<Perfil | null>(null);
  readonly cargando = signal(false);
  readonly error = signal('');

  ionViewWillEnter(): void {
    this.cargar();
  }

  cargar(): void {
    this.cargando.set(true);
    this.error.set('');
    this.api.perfil().subscribe({
      next: (p) => {
        this.perfil.set(p);
        this.cargando.set(false);
      },
      error: (err) => {
        this.cargando.set(false);
        this.error.set(mensajeDeError(err, 'No se pudo cargar tu perfil.'));
      }
    });
  }

  // Datos reales del usuario autenticado (con respaldo en la sesión guardada)
  get nombre(): string {
    return this.perfil()?.cliente?.nombreCompleto || this.perfil()?.nombreCompleto || this.auth.usuarioActual?.nombreCompleto || '';
  }

  get usuario(): string {
    return this.perfil()?.nombreUsuario || this.auth.usuarioActual?.nombreUsuario || '';
  }

  get correo(): string {
    return this.perfil()?.cliente?.email || this.perfil()?.email || this.auth.usuarioActual?.email || '';
  }

  get documento(): string {
    const c = this.perfil()?.cliente;
    return c ? `${c.tipoDocumento} ${c.numeroDocumento}` : '';
  }

  get telefono(): string {
    return this.perfil()?.cliente?.telefono || '';
  }

  // Borra TODO el localStorage y vuelve al login sin dejar la pantalla anterior en el historial
  cerrarSesion(): void {
    this.auth.logout();
    this.router.navigateByUrl('/login', { replaceUrl: true });
  }
}
