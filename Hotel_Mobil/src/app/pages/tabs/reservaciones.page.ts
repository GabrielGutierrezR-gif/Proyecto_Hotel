import { Component, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { AlertController, IonBadge, IonButton, IonCard, IonCardContent, IonCardHeader, IonCardSubtitle, IonCardTitle, IonContent, IonHeader, IonRefresher, IonRefresherContent, IonSpinner, IonTitle, IonToolbar, RefresherCustomEvent } from '@ionic/angular';
import { forkJoin, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { EstadoCuenta, ReservacionResumen } from '../../models/hotel.models';
import { HotelApiService, mensajeDeError } from '../../services/hotel-api.service';

@Component({
  selector: 'app-reservaciones',
  standalone: true,
  imports: [DecimalPipe, IonHeader, IonToolbar, IonTitle, IonContent, IonRefresher, IonRefresherContent, IonCard, IonCardHeader, IonCardTitle, IonCardSubtitle, IonCardContent, IonButton, IonBadge, IonSpinner],
  templateUrl: './reservaciones.page.html',
  styleUrls: ['./reservaciones.page.scss']
})
export class ReservacionesPage {
  private readonly api = inject(HotelApiService);
  private readonly alertCtrl = inject(AlertController);
  readonly reservaciones = signal<ReservacionResumen[]>([]);
  readonly cuentas = signal<Record<number, EstadoCuenta>>({});
  readonly cargando = signal(false);
  readonly mensaje = signal('');
  readonly esError = signal(false);

  ionViewWillEnter(): void { this.cargar(); }

  cargar(ev?: RefresherCustomEvent): void {
    if (!ev) this.cargando.set(true);
    this.api.misReservaciones().subscribe({
      next: (lista) => { this.reservaciones.set(lista); this.cargarCuentas(lista); this.cargando.set(false); ev?.target.complete(); },
      error: (err) => { this.cargando.set(false); ev?.target.complete(); this.mostrar(mensajeDeError(err, 'No se pudieron cargar tus reservaciones.'), true); }
    });
  }

  private cargarCuentas(lista: ReservacionResumen[]): void {
    if (!lista.length) { this.cuentas.set({}); return; }
    forkJoin(lista.map((r) => this.api.estadoCuenta(r.id).pipe(catchError(() => of(null))))).subscribe((cuentas) => {
      const mapa: Record<number, EstadoCuenta> = {};
      cuentas.forEach((c, i) => { if (c) mapa[lista[i].id] = c; });
      this.cuentas.set(mapa);
    });
  }

  cuenta(r: ReservacionResumen): EstadoCuenta | null { return this.cuentas()[r.id] ?? null; }
  puedePagar(r: ReservacionResumen, c: EstadoCuenta): boolean { return ['PendientePago', 'Confirmada', 'EnCurso'].includes(r.estadoCodigo) && c.saldo > 0; }
  faltaAnticipo(c: EstadoCuenta): number { const f = Number((c.anticipoRequerido - c.totalPagado).toFixed(2)); return f > 0 ? f : 0; }
  puedeCancelar(r: ReservacionResumen): boolean { return r.estadoCodigo === 'PendientePago' || r.estadoCodigo === 'Confirmada'; }

  colorEstado(codigo: string): string {
    return ({ PendientePago: 'warning', Confirmada: 'primary', EnCurso: 'success', Completada: 'medium', Cancelada: 'danger' } as Record<string, string>)[codigo] || 'medium';
  }

  async abrirPago(r: ReservacionResumen, monto: number, etiqueta: string): Promise<void> {
    const alerta = await this.alertCtrl.create({
      header: `Pagar ${etiqueta}`,
      subHeader: `${r.codigo} · ₡${monto.toLocaleString('es-CR', { minimumFractionDigits: 2 })}`,
      message: 'Selecciona el método de pago en línea:',
      inputs: [
        { type: 'radio', label: 'Tarjeta de Crédito / Débito', value: 'Tarjeta', checked: true },
        { type: 'radio', label: 'Transferencia / SINPE Móvil', value: 'Transferencia' }
      ],
      buttons: [
        { text: 'Cancelar', role: 'cancel' },
        { text: 'Continuar', handler: (m: string) => this.pedirDetallePago(r, monto, m || 'Tarjeta') }
      ]
    });
    await alerta.present();
  }

  private async pedirDetallePago(r: ReservacionResumen, monto: number, metodo: string): Promise<void> {
    const esTarjeta = metodo === 'Tarjeta';
    const alerta = await this.alertCtrl.create({
      header: esTarjeta ? 'Datos de Tarjeta' : 'Comprobante SINPE / Transferencia',
      message: esTarjeta ? 'Últimos 4 dígitos de tu tarjeta:' : 'Número de comprobante o referencia:',
      inputs: [{ name: 'dato', type: 'text', value: esTarjeta ? '4242' : `SINPE-${Date.now().toString().slice(-6)}` }],
      buttons: [
        { text: 'Volver', role: 'cancel' },
        {
          text: 'Confirmar Pago',
          handler: (v: { dato?: string }) => {
            const dato = (v?.dato ?? '').trim();
            if (esTarjeta && !/^\d{4}$/.test(dato)) { this.mostrar('Indica 4 dígitos válidos (ej. 4242).', true); return false; }
            if (!esTarjeta && !dato) { this.mostrar('Indica el comprobante.', true); return false; }
            this.ejecutarPago(r, monto, metodo, dato);
            return true;
          }
        }
      ]
    });
    await alerta.present();
  }

  private ejecutarPago(r: ReservacionResumen, monto: number, metodo: string, dato: string): void {
    const esTarjeta = metodo === 'Tarjeta';
    this.cargando.set(true);
    this.api.registrarPago({
      reservacionId: r.id, monto, metodoPago: metodo,
      referencia: esTarjeta ? `APP-${Date.now().toString().slice(-6)}` : dato,
      ultimosCuatro: esTarjeta ? dato : null
    }).subscribe({
      next: (res) => { this.cargando.set(false); this.mostrar(res.exito ? `Pago registrado. ${res.mensaje}` : res.mensaje, !res.exito); this.cargar(); },
      error: (err) => { this.cargando.set(false); this.mostrar(mensajeDeError(err, 'No se pudo procesar el pago.'), true); }
    });
  }

  async confirmarCancelacion(r: ReservacionResumen): Promise<void> {
    const alerta = await this.alertCtrl.create({
      header: `Cancelar ${r.codigo}`, message: '¿Seguro que quieres cancelar esta reservación?',
      buttons: [{ text: 'No', role: 'cancel' }, { text: 'Sí, cancelar', role: 'confirm', handler: () => this.cancelar(r) }]
    });
    await alerta.present();
  }

  private cancelar(r: ReservacionResumen): void {
    this.api.cancelarReservacion(r.id, 'Cancelada por el huésped desde la app').subscribe({
      next: (res) => { this.mostrar(res.exito ? `Reservación ${r.codigo} cancelada.` : res.mensaje, !res.exito); this.cargar(); },
      error: (err) => this.mostrar(mensajeDeError(err, 'No se pudo cancelar la reservación.'), true)
    });
  }

  private mostrar(texto: string, error: boolean): void { this.mensaje.set(texto); this.esError.set(error); }
}