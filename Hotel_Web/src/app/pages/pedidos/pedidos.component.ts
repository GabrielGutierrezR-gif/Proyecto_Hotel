import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { OperacionesService } from '../../services/operaciones/operaciones.service';
import { environment } from '../../../environments/environment';

interface OpcionHabitacion {
  key: string;
  habitacionId: number;
  clienteId: number;
  numero: string;
  cliente: string;
  codigo: string;
}

const ETIQUETAS: Record<string, string> = {
  Pendiente: 'Pendiente',
  Confirmado: 'Confirmado',
  EnPreparacion: 'En preparación',
  Listo: 'Listo',
  EnCamino: 'En camino',
  Entregado: 'Entregado',
  Cancelado: 'Cancelado'
};

@Component({
  selector: 'app-pedidos',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, CurrencyPipe, DatePipe],
  template: `
    <div class="page-box">
      <div class="header-row">
        <h2>Restaurante</h2>
        <button type="button" class="btn-sec" (click)="refrescar()">Actualizar</button>
      </div>

      <div class="tabs">
        <button type="button" class="tab-btn" [class.active]="vistaActiva() === 'pedidos'" (click)="cambiarVista('pedidos')">Pedidos Activos (Cocina)</button>
        <button type="button" class="tab-btn" [class.active]="vistaActiva() === 'menu'" (click)="cambiarVista('menu')">Menú de Platillos</button>
        <button type="button" class="tab-btn" [class.active]="vistaActiva() === 'nuevo'" (click)="cambiarVista('nuevo')">Nuevo Pedido (Servicio a Habitaci\u00f3n)</button>
      </div>

      @if (mensaje()) {
        <div class="msg-ok" [class.msg-err]="esError()">{{ mensaje() }}</div>
      }

      @if (vistaActiva() === 'pedidos') {
        <table class="data-table">
          <thead>
            <tr>
              <th>Pedido</th>
              <th>Cliente / Habitación</th>
              <th>Platillos</th>
              <th>Fecha</th>
              <th>Total</th>
              <th>Estado</th>
              <th>Acciones Cocina</th>
            </tr>
          </thead>
          <tbody>
            @for (p of pedidos(); track p.id) {
              <tr>
                <td>#{{ p.id }}</td>
                <td>{{ p.cliente || 'Sin cliente' }}{{ p.habitacion ? ' - Hab. ' + p.habitacion : '' }} ({{ p.modalidad }})</td>
                <td>
                  @for (d of (p.detalle ?? []); track $index) {
                    <div>{{ d.cantidad }} x {{ d.platillo }}</div>
                  }
                  @if (p.instrucciones) { <small class="nota">Nota: {{ p.instrucciones }}</small> }
                </td>
                <td>{{ aFecha(p.fechaPedidoUtc) | date:'dd/MM/yyyy HH:mm' }}</td>
                <td>{{ p.total | currency:'CRC':'\u20a1':'1.2-2' }}</td>
                <td><span class="badge" [attr.data-estado]="p.estadoCodigo">{{ etiqueta(p.estadoCodigo, p.estado) }}</span></td>
                <td>
                  <div class="actions">
                    @switch (p.estadoCodigo) {
                      @case ('Pendiente') {
                        <button type="button" class="btn-primary" (click)="cambiarEstado(p.id, 'Confirmado')">Confirmar</button>
                        <button type="button" class="btn-del" (click)="cambiarEstado(p.id, 'Cancelado')">Cancelar</button>
                      }
                      @case ('Confirmado') {
                        <button type="button" class="btn-primary" (click)="cambiarEstado(p.id, 'EnPreparacion')">En Preparación</button>
                      }
                      @case ('EnPreparacion') {
                        <button type="button" class="btn-primary" (click)="cambiarEstado(p.id, 'Listo')">Listo</button>
                      }
                      @case ('Listo') {
                        <button type="button" class="btn-green" (click)="cambiarEstado(p.id, 'Entregado')">Marcar Entregado</button>
                      }
                      @case ('EnCamino') {
                        <button type="button" class="btn-green" (click)="cambiarEstado(p.id, 'Entregado')">Marcar Entregado</button>
                      }
                    }
                  </div>
                </td>
              </tr>
            } @empty {
              <tr><td colspan="7">No hay pedidos activos en cocina.</td></tr>
            }
          </tbody>
        </table>
      }

      @if (vistaActiva() === 'menu') {
        @for (cat of categorias(); track cat.id) {
          <h3 class="cat">{{ cat.nombre }}</h3>
          <table class="data-table">
            <thead>
              <tr><th>Platillo</th><th>Precio</th><th>Preparación</th><th>Disponible</th><th>Acción</th></tr>
            </thead>
            <tbody>
              @for (m of cat.platillos; track m.id) {
                <tr>
                  <td>{{ m.nombre }}<br /><small class="nota">{{ m.descripcion }}</small></td>
                  <td>{{ m.precio | currency:'CRC':'\u20a1':'1.2-2' }}</td>
                  <td>{{ m.tiempoPreparacionMin }} min</td>
                  <td><span class="badge" [class.bg-green]="m.disponible" [class.bg-red]="!m.disponible">{{ m.disponible ? 'Sí' : 'Agotado' }}</span></td>
                  <td><button type="button" class="btn-sec" (click)="cambiarDisponibilidad(m)">{{ m.disponible ? 'Marcar agotado' : 'Marcar disponible' }}</button></td>
                </tr>
              } @empty {
                <tr><td colspan="5">Sin platillos en esta categoría.</td></tr>
              }
            </tbody>
          </table>
        } @empty {
          <p>No hay platillos en el menú.</p>
        }
      }

      @if (vistaActiva() === 'nuevo') {
        <form [formGroup]="nuevoPedidoForm" (ngSubmit)="crearPedido()" class="form-card">
          <h3>Nuevo Pedido de Servicio a Habitaci\u00f3n</h3>
          @if (opcionesHabitacion().length === 0) {
            <div class="msg-ok msg-err">No hay estadías activas. Registra la entrada de una reservaci\u00f3n para poder pedir Servicio a Habitaci\u00f3n.</div>
          }
          <div class="grid-form">
            <div class="form-field">
              <label>Habitación (estadía activa)</label>
              <select formControlName="estadiaKey">
                <option value="">Seleccione habitación...</option>
                @for (o of opcionesHabitacion(); track o.key) {
                  <option [value]="o.key">Hab. {{ o.numero }} - {{ o.cliente }} ({{ o.codigo }})</option>
                }
              </select>
            </div>
            <div class="form-field">
              <label>Platillo</label>
              <select formControlName="platilloId">
                <option [ngValue]="0">Seleccione platillo...</option>
                @for (m of platillosDisponibles(); track m.id) {
                  <option [ngValue]="m.id">{{ m.nombre }} ({{ m.precio | currency:'CRC':'\u20a1':'1.2-2' }})</option>
                }
              </select>
            </div>
            <div class="form-field">
              <label>Cantidad</label>
              <input type="number" formControlName="cantidad" min="1" max="50" />
            </div>
            <div class="form-field">
              <label>Instrucciones</label>
              <input formControlName="instrucciones" placeholder="Sin cebolla, punto medio..." />
            </div>
          </div>
          <div class="actions">
            <button type="submit" class="btn-primary" [disabled]="nuevoPedidoForm.invalid || enviando()">Enviar Pedido</button>
            <button type="button" class="btn-sec" (click)="cambiarVista('pedidos')">Cancelar</button>
          </div>
        </form>
      }
    </div>
  `,
  styles: [`
    .page-box { background: #fff; padding: 1.5rem; border-radius: 10px; box-shadow: 0 2px 8px rgba(0,0,0,0.06); }
    .header-row { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem; flex-wrap: wrap; gap: 0.75rem; }
    .tabs { display: flex; gap: 0.5rem; margin-bottom: 1rem; flex-wrap: wrap; }
    .tab-btn { padding: 0.55rem 1rem; border: 1px solid #cbd5e1; background: #fff; border-radius: 6px; cursor: pointer; font-weight: 500; }
    .tab-btn.active { background: #2563eb; color: #fff; border-color: #2563eb; }
    input, select { padding: 0.5rem 0.75rem; border: 1px solid #cbd5e1; border-radius: 6px; }
    .btn-primary { background: #2563eb; color: #fff; border: none; padding: 0.45rem 0.85rem; border-radius: 6px; cursor: pointer; font-size: 0.85rem; }
    .btn-green { background: #059669; color: #fff; border: none; padding: 0.45rem 0.85rem; border-radius: 6px; cursor: pointer; font-size: 0.85rem; }
    .btn-del { background: #dc2626; color: #fff; border: none; padding: 0.45rem 0.85rem; border-radius: 6px; cursor: pointer; font-size: 0.85rem; }
    .btn-sec { background: #64748b; color: #fff; border: none; padding: 0.45rem 0.85rem; border-radius: 6px; cursor: pointer; font-size: 0.85rem; }
    button:disabled { opacity: 0.6; cursor: not-allowed; }
    .data-table { width: 100%; border-collapse: collapse; margin-bottom: 1rem; }
    .data-table th, .data-table td { padding: 0.75rem; border-bottom: 1px solid #e2e8f0; text-align: left; vertical-align: top; }
    .cat { margin: 1rem 0 0.25rem; color: #1e293b; }
    .nota { color: #64748b; display: block; }
    .badge { background: #e0f2fe; color: #0369a1; padding: 0.25rem 0.6rem; border-radius: 999px; font-size: 0.8rem; font-weight: 600; white-space: nowrap; }
    .badge[data-estado='Pendiente'] { background: #fef3c7; color: #92400e; }
    .badge[data-estado='EnPreparacion'] { background: #ede9fe; color: #5b21b6; }
    .badge[data-estado='Listo'] { background: #cffafe; color: #155e75; }
    .badge[data-estado='Entregado'] { background: #d1fae5; color: #065f46; }
    .badge.bg-green { background: #d1fae5; color: #065f46; }
    .badge.bg-red { background: #fee2e2; color: #991b1b; }
    .form-card { background: #f8fafc; padding: 1rem; border-radius: 8px; margin-bottom: 1rem; border: 1px solid #e2e8f0; }
    .grid-form { display: grid; grid-template-columns: repeat(auto-fit, minmax(200px, 1fr)); gap: 0.75rem; margin-bottom: 0.75rem; }
    .actions { display: flex; gap: 0.5rem; align-items: center; flex-wrap: wrap; }
    .form-field { display: flex; flex-direction: column; gap: 0.25rem; }
    .form-field label { font-size: 0.85rem; font-weight: 600; color: #374151; }
    .msg-ok { background: #d1fae5; color: #065f46; padding: 0.65rem 1rem; border-radius: 6px; margin-bottom: 1rem; font-weight: 500; }
    .msg-err { background: #fee2e2; color: #991b1b; }
  `]
})
export class PedidosComponent implements OnInit, OnDestroy {
  private readonly operacionesService = inject(OperacionesService);
  private readonly http = inject(HttpClient);
  private readonly fb = inject(FormBuilder);

  readonly pedidos = signal<any[]>([]);
  readonly categorias = signal<any[]>([]);
  readonly estadias = signal<any[]>([]);
  readonly vistaActiva = signal<'pedidos' | 'menu' | 'nuevo'>('pedidos');
  readonly mensaje = signal<string>('');
  readonly esError = signal<boolean>(false);
  readonly enviando = signal<boolean>(false);

  private temporizador: ReturnType<typeof setInterval> | null = null;

  readonly nuevoPedidoForm = this.fb.nonNullable.group({
    estadiaKey: ['', Validators.required],
    platilloId: [0, [Validators.required, Validators.min(1)]],
    cantidad: [1, [Validators.required, Validators.min(1), Validators.max(50)]],
    instrucciones: ['']
  });

  ngOnInit(): void {
    this.cargarPedidos();
    this.cargarMenu();
    // La cocina ve los pedidos nuevos sin recargar la página
    this.temporizador = setInterval(() => {
      if (this.vistaActiva() === 'pedidos') this.cargarPedidos();
    }, 15000);
  }

  ngOnDestroy(): void {
    if (this.temporizador !== null) clearInterval(this.temporizador);
  }

  aFecha(valor?: string | null): Date | null {
    if (!valor) return null;
    const conZona = /(Z|[+-]\d{2}:?\d{2})$/i.test(valor) ? valor : valor + 'Z';
    const fecha = new Date(conZona);
    return isNaN(fecha.getTime()) ? null : fecha;
  }

  etiqueta(codigo: string, nombre?: string): string {
    return ETIQUETAS[codigo] ?? nombre ?? codigo ?? 'Sin estado';
  }

  platillosDisponibles(): any[] {
    return this.categorias().flatMap((c) => (c.platillos ?? []).filter((p: any) => p.disponible && p.activo));
  }

  opcionesHabitacion(): OpcionHabitacion[] {
    return this.estadias().flatMap((e) =>
      (e.habitacionesDetalle ?? []).map((h: any) => ({
        key: `${e.reservacionId}|${h.id}`,
        habitacionId: h.id,
        clienteId: e.clienteId,
        numero: h.numero,
        cliente: e.cliente,
        codigo: e.codigoReservacion
      }))
    );
  }

  cambiarVista(vista: 'pedidos' | 'menu' | 'nuevo'): void {
    this.vistaActiva.set(vista);
    this.mensaje.set('');
    if (vista === 'pedidos') this.cargarPedidos();
    if (vista === 'menu') this.cargarMenu();
    if (vista === 'nuevo') {
      this.cargarMenu();
      this.cargarEstadias();
    }
  }

  refrescar(): void {
    this.cargarPedidos();
    this.cargarMenu();
    if (this.vistaActiva() === 'nuevo') this.cargarEstadias();
  }

  cargarPedidos(): void {
    this.http.get<any>(`${environment.apiUrl}/Pedidos/cocina`).subscribe({
      next: (res) => {
        const datos = res?.datos ?? [];
        this.pedidos.set(Array.isArray(datos) ? datos : (datos?.items ?? []));
      },
      error: (err) => {
        this.pedidos.set([]);
        this.mostrar(this.textoError(err, 'No se pudieron cargar los pedidos'), true);
      }
    });
  }

  cambiarEstado(id: number, codigoEstado: string): void {
    this.http.patch<any>(`${environment.apiUrl}/Pedidos/${id}/estado`, { codigoEstado }).subscribe({
      next: (res) => {
        this.mostrar(res?.mensaje || `Pedido #${id} actualizado`, false);
        this.cargarPedidos();
        setTimeout(() => this.mensaje.set(''), 3500);
      },
      error: (err) => {
        this.mostrar(this.textoError(err, 'No se pudo cambiar el estado'), true);
        this.cargarPedidos();
      }
    });
  }

  // El personal ve el menú completo (incluye agotados) para poder reactivarlos
  async cargarMenu(): Promise<void> {
    try {
      const res: any = await this.operacionesService.obtenerMenu(true);
      const datos = res?.datos;
      this.categorias.set(Array.isArray(datos) ? datos : []);
    } catch {
      this.categorias.set([]);
    }
  }

  cambiarDisponibilidad(platillo: any): void {
    this.http
      .patch<any>(`${environment.apiUrl}/Menu/platillos/${platillo.id}/disponibilidad`, { disponible: !platillo.disponible })
      .subscribe({
        next: (res) => {
          this.mostrar(res?.mensaje || 'Disponibilidad actualizada', false);
          this.cargarMenu();
        },
        error: (err) => this.mostrar(this.textoError(err, 'No se pudo actualizar el platillo'), true)
      });
  }

  async cargarEstadias(): Promise<void> {
    try {
      const res = await this.operacionesService.listarActivas();
      this.estadias.set(Array.isArray(res?.datos) ? (res.datos as any[]) : []);
    } catch {
      this.estadias.set([]);
    }
  }

  crearPedido(): void {
    if (this.nuevoPedidoForm.invalid || this.enviando()) return;
    const val = this.nuevoPedidoForm.getRawValue();
    const opcion = this.opcionesHabitacion().find((o) => o.key === val.estadiaKey);
    if (!opcion) {
      this.mostrar('Selecciona una habitación con estadía activa.', true);
      return;
    }

    this.enviando.set(true);
    this.http
      .post<any>(`${environment.apiUrl}/Pedidos`, {
        modalidad: 'RoomService',
        clienteId: opcion.clienteId,
        habitacionId: opcion.habitacionId,
        cargoAHabitacion: true,
        instrucciones: val.instrucciones || null,
        items: [{ platilloId: Number(val.platilloId), cantidad: Number(val.cantidad) }]
      })
      .subscribe({
        next: (res) => {
          this.enviando.set(false);
          this.nuevoPedidoForm.reset({ estadiaKey: '', platilloId: 0, cantidad: 1, instrucciones: '' });
          this.vistaActiva.set('pedidos');
          this.cargarPedidos();
          this.mostrar(res?.mensaje || 'Pedido creado correctamente', false);
          setTimeout(() => this.mensaje.set(''), 3500);
        },
        error: (err) => {
          this.enviando.set(false);
          this.mostrar(this.textoError(err, 'Error al crear el pedido'), true);
        }
      });
  }

  private textoError(err: any, porDefecto: string): string {
    if (err?.status === 0) return 'No hay conexión con la API.';
    const errores = err?.error?.errores;
    if (Array.isArray(errores) && errores.length) return errores.join(' | ');
    return err?.error?.mensaje || porDefecto;
  }

  private mostrar(texto: string, error: boolean): void {
    this.esError.set(error);
    this.mensaje.set(texto);
  }
}
