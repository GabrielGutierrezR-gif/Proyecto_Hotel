import { Component, computed, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import {
  IonBadge, IonButton, IonCard, IonCardContent, IonCardHeader, IonCardSubtitle, IonCardTitle, IonContent,
  IonHeader, IonInput, IonItem, IonNote, IonRefresher, IonRefresherContent, IonSpinner, IonTitle, IonToolbar,
  RefresherCustomEvent, ToastController
} from '@ionic/angular';
import { Cotizacion, Habitacion } from '../../models/hotel.models';
import { HotelApiService, mensajeDeError } from '../../services/hotel-api.service';
import { hoyIso, nochesEntre, sumarDiasIso } from '../../utils/fechas';

@Component({
  selector: 'app-habitaciones',
  standalone: true,
  imports: [
    FormsModule, DecimalPipe,
    IonHeader, IonToolbar, IonTitle, IonContent, IonRefresher, IonRefresherContent, IonCard, IonCardHeader,
    IonCardTitle, IonCardSubtitle, IonCardContent, IonItem, IonInput, IonButton, IonBadge, IonNote, IonSpinner
  ],
  templateUrl: './habitaciones.page.html',
  styleUrls: ['./habitaciones.page.scss']
})
export class HabitacionesPage {
  private readonly api = inject(HotelApiService);
  private readonly toast = inject(ToastController);

  readonly habitaciones = signal<Habitacion[]>([]);
  readonly cargando = signal(false);
  readonly mensaje = signal('');
  readonly esError = signal(false);

  // Solicitud de reservación
  readonly seleccionada = signal<Habitacion | null>(null);
  readonly cotizacion = signal<Cotizacion | null>(null);
  readonly cotizando = signal(false);
  readonly reservando = signal(false);

  readonly hoy = hoyIso();
  fechaInicio = hoyIso();
  fechaFin = sumarDiasIso(hoyIso(), 1);
  observaciones = '';

  readonly disponibles = computed(() => this.habitaciones().filter((h) => h.estadoCodigo === 'Disponible'));
  readonly noDisponibles = computed(() => this.habitaciones().filter((h) => h.estadoCodigo !== 'Disponible'));

  get noches(): number {
    return nochesEntre(this.fechaInicio, this.fechaFin);
  }

  // Total estimado simple (precio x noches) mientras llega la cotización oficial del API
  get totalEstimado(): number {
    const h = this.seleccionada();
    return h ? h.precioPorNoche * this.noches : 0;
  }

  ionViewWillEnter(): void {
    this.cargar();
  }

  cargar(): void {
    this.cargando.set(true);
    this.api.habitaciones().subscribe({
      next: (lista) => {
        this.habitaciones.set(lista);
        this.cargando.set(false);
      },
      error: (err) => {
        this.cargando.set(false);
        this.mostrar(mensajeDeError(err, 'No se pudieron cargar las habitaciones.'), true);
      }
    });
  }

  refrescar(ev: RefresherCustomEvent): void {
    this.api.habitaciones().subscribe({
      next: (lista) => {
        this.habitaciones.set(lista);
        ev.target.complete();
      },
      error: () => ev.target.complete()
    });
  }

  capacidad(h: Habitacion): string {
    const adultos = h.capacidadMaximaAdultos;
    const ninos = h.capacidadMaximaNinos;
    return `${adultos} adulto${adultos === 1 ? '' : 's'}` + (ninos > 0 ? ` + ${ninos} niño${ninos === 1 ? '' : 's'}` : '');
  }

  camas(h: Habitacion): string {
    return (h.camas ?? []).map((c) => `${c.cantidad} ${c.nombre}`).join(', ');
  }

  colorEstado(codigo: string): string {
    switch (codigo) {
      case 'Disponible': return 'success';
      case 'Ocupada': return 'danger';
      case 'Reservada': return 'warning';
      default: return 'medium';
    }
  }

  // ---------- Reservación ----------
  solicitar(h: Habitacion): void {
    this.seleccionada.set(h);
    this.cotizacion.set(null);
    this.mensaje.set('');
    this.cotizar();
  }

  cancelarSolicitud(): void {
    this.seleccionada.set(null);
    this.cotizacion.set(null);
  }

  fechasValidas(): boolean {
    return !!this.fechaInicio && !!this.fechaFin && this.noches > 0 && this.fechaInicio >= hoyIso();
  }

  cotizar(): void {
    const h = this.seleccionada();
    if (!h) return;
    this.cotizacion.set(null);

    if (!this.fechasValidas()) {
      this.mostrar('Elige una entrada desde hoy y una salida posterior a la entrada.', true);
      return;
    }

    this.mensaje.set('');
    this.cotizando.set(true);
    this.api.cotizar({ fechaInicio: this.fechaInicio, fechaFin: this.fechaFin, habitacionId: h.id }).subscribe({
      next: (res) => {
        this.cotizando.set(false);
        if (res.exito && res.datos) this.cotizacion.set(res.datos);
        else this.mostrar(res.errores?.join(' | ') || res.mensaje, true);
      },
      error: (err) => {
        this.cotizando.set(false);
        this.mostrar(mensajeDeError(err, 'No se pudo cotizar la estadía.'), true);
      }
    });
  }

  reservar(): void {
    const h = this.seleccionada();
    if (!h || this.reservando() || !this.fechasValidas()) return;

    this.reservando.set(true);
    this.api
      .reservar({ fechaInicio: this.fechaInicio, fechaFin: this.fechaFin, habitacionId: h.id, observaciones: this.observaciones })
      .subscribe({
        next: async (res) => {
          this.reservando.set(false);
          if (res.exito) {
            const codigo = res.datos?.codigo ?? '';
            this.cancelarSolicitud();
            this.observaciones = '';
            this.mostrar(codigo ? `Reservación ${codigo} creada. Revísala en "Reservas".` : 'Reservación creada.', false);
            const t = await this.toast.create({ message: 'Reservación creada correctamente', duration: 2500, color: 'success' });
            await t.present();
          } else {
            this.mostrar(res.errores?.join(' | ') || res.mensaje, true);
          }
        },
        error: (err) => {
          this.reservando.set(false);
          this.mostrar(mensajeDeError(err, 'No se pudo crear la reservación.'), true);
        }
      });
  }

  private mostrar(texto: string, error: boolean): void {
    this.mensaje.set(texto);
    this.esError.set(error);
  }
}
