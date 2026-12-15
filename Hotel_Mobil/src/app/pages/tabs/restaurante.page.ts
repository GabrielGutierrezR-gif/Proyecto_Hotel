import { Component, OnDestroy, computed, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import {
  AlertController, IonBadge, IonButton, IonButtons, IonCard, IonCardContent, IonCardHeader, IonCardTitle,
  IonContent, IonHeader, IonItem, IonLabel, IonList, IonListHeader, IonNote, IonRefresher, IonRefresherContent,
  IonSelect, IonSelectOption, IonSpinner, IonTextarea, IonTitle, IonToggle, IonToolbar, RefresherCustomEvent
} from '@ionic/angular';
import { forkJoin } from 'rxjs';
import { CategoriaMenu, Estadia, Pedido, Platillo } from '../../models/hotel.models';
import { HotelApiService, mensajeDeError } from '../../services/hotel-api.service';
import { parseUtc } from '../../utils/fechas';

interface HabitacionActiva {
  id: number;
  numero: string;
  codigoReservacion: string;
}

// Estados en los que el pedido todavía está "en movimiento" (hay que seguir refrescando)
const ESTADOS_ACTIVOS = ['Pendiente', 'Confirmado', 'EnPreparacion', 'Listo', 'EnCamino'];
const REFRESCO_MS = 15000;

@Component({
  selector: 'app-restaurante',
  standalone: true,
  imports: [
    FormsModule, DatePipe, DecimalPipe,
    IonHeader, IonToolbar, IonTitle, IonButtons, IonButton, IonContent, IonRefresher, IonRefresherContent,
    IonCard, IonCardHeader, IonCardTitle, IonCardContent, IonItem, IonLabel, IonList, IonListHeader,
    IonSelect, IonSelectOption, IonTextarea, IonToggle, IonBadge, IonNote, IonSpinner
  ],
  templateUrl: './restaurante.page.html',
  styleUrls: ['./restaurante.page.scss']
})
export class RestaurantePage implements OnDestroy {
  private readonly api = inject(HotelApiService);
  private readonly alertCtrl = inject(AlertController);

  readonly categorias = signal<CategoriaMenu[]>([]);
  readonly estadias = signal<Estadia[]>([]);
  readonly pedidos = signal<Pedido[]>([]);
  readonly carrito = signal<Record<number, number>>({});

  readonly cargando = signal(false);
  readonly cargandoPedidos = signal(false);
  readonly enviando = signal(false);
  readonly mensaje = signal('');
  readonly esError = signal(false);

  habitacionId: number | null = null;
  instrucciones = '';
  cargoAHabitacion = true;

  private temporizador: ReturnType<typeof setInterval> | null = null;

  // Habitaciones con entrada activo del huésped (detectadas automáticamente desde sus estadías)
  readonly habitacionesActivas = computed<HabitacionActiva[]>(() =>
    this.estadias().flatMap((e) =>
      (e.habitacionesDetalle ?? []).map((h) => ({ id: h.id, numero: h.numero, codigoReservacion: e.codigoReservacion }))
    )
  );

  readonly platillos = computed<Platillo[]>(() => this.categorias().flatMap((c) => c.platillos ?? []));

  readonly lineas = computed(() => {
    const car = this.carrito();
    return this.platillos()
      .filter((p) => (car[p.id] ?? 0) > 0)
      .map((p) => ({ platillo: p, cantidad: car[p.id], subtotal: p.precio * car[p.id] }));
  });

  readonly subtotal = computed(() => this.lineas().reduce((acc, l) => acc + l.subtotal, 0));
  readonly unidades = computed(() => this.lineas().reduce((acc, l) => acc + l.cantidad, 0));

  readonly hayPedidosActivos = computed(() => this.pedidos().some((p) => ESTADOS_ACTIVOS.includes(p.estadoCodigo)));

  // ---------- Ciclo de vida de la página (Ionic) ----------
  ionViewWillEnter(): void {
    this.cargarTodo();
    this.iniciarAutoRefresco();
  }

  ionViewWillLeave(): void {
    this.detenerAutoRefresco();
  }

  ngOnDestroy(): void {
    this.detenerAutoRefresco();
  }

  // ---------- Carga de datos ----------
  cargarTodo(): void {
    this.cargando.set(true);
    forkJoin({
      menu: this.api.menu(),
      estadias: this.api.misEstadias(),
      pedidos: this.api.misPedidos()
    }).subscribe({
      next: ({ menu, estadias, pedidos }) => {
        this.categorias.set(menu);
        this.estadias.set(estadias);
        this.pedidos.set(pedidos);
        this.seleccionarHabitacionPorDefecto();
        this.cargando.set(false);
      },
      error: (err) => {
        this.cargando.set(false);
        this.mostrar(mensajeDeError(err, 'No se pudo cargar el restaurante.'), true);
      }
    });
  }

  cargarPedidos(): void {
    this.cargandoPedidos.set(true);
    this.api.misPedidos().subscribe({
      next: (lista) => {
        this.pedidos.set(lista);
        this.cargandoPedidos.set(false);
      },
      error: () => this.cargandoPedidos.set(false)
    });
  }

  refrescar(ev: RefresherCustomEvent): void {
    forkJoin({ estadias: this.api.misEstadias(), pedidos: this.api.misPedidos() }).subscribe({
      next: ({ estadias, pedidos }) => {
        this.estadias.set(estadias);
        this.pedidos.set(pedidos);
        this.seleccionarHabitacionPorDefecto();
        ev.target.complete();
      },
      error: () => ev.target.complete()
    });
  }

  private seleccionarHabitacionPorDefecto(): void {
    const activas = this.habitacionesActivas();
    if (activas.length === 0) {
      this.habitacionId = null;
    } else if (this.habitacionId === null || !activas.some((h) => h.id === this.habitacionId)) {
      this.habitacionId = activas[0].id;
    }
  }

  // Auto-refresh cada 15 s, pero solo consulta al API mientras haya pedidos activos
  private iniciarAutoRefresco(): void {
    this.detenerAutoRefresco();
    this.temporizador = setInterval(() => {
      if (this.hayPedidosActivos()) {
        this.cargarPedidos();
      }
    }, REFRESCO_MS);
  }

  private detenerAutoRefresco(): void {
    if (this.temporizador !== null) {
      clearInterval(this.temporizador);
      this.temporizador = null;
    }
  }

  // ---------- Carrito ----------
  cantidad(id: number): number {
    return this.carrito()[id] ?? 0;
  }

  sumar(p: Platillo): void {
    this.carrito.update((c) => ({ ...c, [p.id]: Math.min(50, (c[p.id] ?? 0) + 1) }));
  }

  restar(p: Platillo): void {
    this.carrito.update((c) => {
      const copia = { ...c };
      const nueva = (copia[p.id] ?? 0) - 1;
      if (nueva <= 0) delete copia[p.id];
      else copia[p.id] = nueva;
      return copia;
    });
  }

  vaciarCarrito(): void {
    this.carrito.set({});
  }

  // ---------- Pedido ----------
  enviarPedido(): void {
    if (this.enviando()) return;

    if (this.habitacionId === null) {
      this.mostrar('Necesitas una habitación con entrada activo para pedir servicio a habitación.', true);
      return;
    }
    if (this.lineas().length === 0) {
      this.mostrar('Agrega al menos un platillo al pedido.', true);
      return;
    }

    this.enviando.set(true);
    this.api
      .crearPedido({
        modalidad: 'RoomService',
        habitacionId: this.habitacionId,
        cargoAHabitacion: this.cargoAHabitacion,
        instrucciones: this.instrucciones.trim() || null,
        items: this.lineas().map((l) => ({ platilloId: l.platillo.id, cantidad: l.cantidad }))
      })
      .subscribe({
        next: (res) => {
          this.enviando.set(false);
          if (res.exito) {
            this.mostrar(res.mensaje || 'Pedido enviado correctamente.', false);
            this.vaciarCarrito();
            this.instrucciones = '';
            this.cargarPedidos();
          } else {
            this.mostrar(res.errores?.join(' | ') || res.mensaje, true);
          }
        },
        error: (err) => {
          this.enviando.set(false);
          this.mostrar(mensajeDeError(err, 'No se pudo enviar el pedido.'), true);
        }
      });
  }

  async confirmarCancelacion(p: Pedido): Promise<void> {
    const alerta = await this.alertCtrl.create({
      header: `Cancelar pedido #${p.id}`,
      message: '¿Seguro que quieres cancelar este pedido? Solo se puede cancelar mientras está pendiente.',
      buttons: [
        { text: 'No', role: 'cancel' },
        { text: 'Sí, cancelar', role: 'confirm', handler: () => this.cancelar(p) }
      ]
    });
    await alerta.present();
  }

  private cancelar(p: Pedido): void {
    this.api.cancelarPedido(p.id).subscribe({
      next: (res) => {
        this.mostrar(res.exito ? `Pedido #${p.id} cancelado.` : res.mensaje, !res.exito);
        this.cargarPedidos();
      },
      error: (err) => {
        this.mostrar(mensajeDeError(err, 'No se pudo cancelar el pedido.'), true);
        this.cargarPedidos();
      }
    });
  }

  // ---------- Presentación ----------
  puedeCancelar(p: Pedido): boolean {
    return p.estadoCodigo === 'Pendiente';
  }

  fecha(p: Pedido): Date | null {
    return parseUtc(p.fechaPedidoUtc);
  }

  colorEstado(codigo: string): string {
    switch (codigo) {
      case 'Pendiente': return 'warning';
      case 'Confirmado': return 'primary';
      case 'EnPreparacion': return 'tertiary';
      case 'Listo': return 'secondary';
      case 'EnCamino': return 'secondary';
      case 'Entregado': return 'success';
      case 'Cancelado': return 'danger';
      default: return 'medium';
    }
  }

  textoEstado(p: Pedido): string {
    return p.estadoCodigo === 'EnPreparacion' ? 'En preparación' : p.estado || p.estadoCodigo;
  }

  private mostrar(texto: string, error: boolean): void {
    this.mensaje.set(texto);
    this.esError.set(error);
  }
}
