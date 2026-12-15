import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { HabitacionesService } from '../../services/habitaciones/habitaciones.service';
import { CatalogosService } from '../../services/catalogos/catalogos.service';

@Component({
  selector: 'app-habitaciones',
  standalone: true,
  imports: [CommonModule, FormsModule, ReactiveFormsModule],
  template: `
    <div class="page-box">
      <div class="header-row">
        <h2>Gesti\u00f3n de Habitaciones</h2>
        <button type="button" class="btn-primary" (click)="abrirNuevo()">+ Nueva Habitaci\u00f3n</button>
      </div>

      @if (mensajeExito()) {
        <div class="alert-success">
          <span>{{ mensajeExito() }}</span>
          <button type="button" class="alert-close" (click)="mensajeExito.set('')">\u00d7</button>
        </div>
      }

      @if (errorMensaje()) {
        <div class="alert-error">
          <span>{{ errorMensaje() }}</span>
          <button type="button" class="alert-close" (click)="errorMensaje.set('')">\u00d7</button>
        </div>
      }

      <div class="filters">
        <select [(ngModel)]="filtroEstado" (change)="cargarHabitaciones()">
          <option value="">Todos los estados</option>
          @for (e of listaEstadosDisponibles(); track e.codigo) {
            <option [value]="e.codigo">{{ e.nombre }}</option>
          }
        </select>

        <select [(ngModel)]="filtroTipo" (change)="cargarHabitaciones()">
          <option [ngValue]="null">Todos los tipos</option>
          @for (t of tiposHabitacion(); track t.id) {
            <option [ngValue]="t.id">{{ t.nombre }}</option>
          }
        </select>
      </div>

      @if (mostrarFormulario()) {
        <form [formGroup]="habitacionForm" (ngSubmit)="guardar()" class="form-card">
          <h3>{{ editandoId() ? 'Editar Habitaci\u00f3n' : 'Nueva Habitaci\u00f3n' }}</h3>
          <div class="grid-form">
            <div class="form-field">
              <label>Piso (1 - 10) *</label>
              <input
                type="number"
                min="1"
                max="10"
                formControlName="piso"
                (input)="onPisoOTipoChange()"
                placeholder="Ej. 1" />
            </div>
            <div class="form-field">
              <label>Tipo de habitaci\u00f3n *</label>
              <select formControlName="tipoHabitacionId" (change)="onPisoOTipoChange()">
                <option [ngValue]="null" disabled hidden>Seleccione tipo...</option>
                @for (t of tiposHabitacion(); track t.id) {
                  <option [ngValue]="t.id">{{ t.nombre }}</option>
                }
              </select>
            </div>
            <div class="form-field">
              <label>N\u00famero de habitaci\u00f3n *</label>
              <input
                formControlName="numero"
                (input)="onNumeroChange()"
                placeholder="Se sugiere autom\u00e1tico" />
            </div>
            <div class="form-field">
              <label>Precio por noche (\u20a1) *</label>
              <input
                type="number"
                min="0"
                formControlName="precioBase"
                placeholder="Ej. 95" />
            </div>
          </div>
          @if (desglosePrecio()) {
            <p class="price-hint">{{ desglosePrecio() }}</p>
          }
          <div class="actions">
            <button type="submit" class="btn-primary" [disabled]="guardando()">
              {{ guardando() ? 'Guardando...' : 'Guardar' }}
            </button>
            <button type="button" class="btn-sec" (click)="cancelar()">Cancelar</button>
          </div>
        </form>
      }

      <table class="data-table">
        <thead>
          <tr>
            <th>N\u00famero</th>
            <th>Piso</th>
            <th>Tipo</th>
            <th>Precio Base</th>
            <th>Estado</th>
            <th>Acciones</th>
          </tr>
        </thead>
        <tbody>
          @for (h of habitaciones(); track h.id) {
            <tr>
              <td>{{ h.numero }}</td>
              <td>{{ h.piso ?? '-' }}</td>
              <td>{{ h.tipoHabitacion || obtenerNombreTipo(h.tipoHabitacionId) }}</td>
              <td>\u20a1{{ (h.precioPorNoche ?? 0) | number:'1.0-0' }}</td>
              <td><span class="badge">{{ h.estado || h.estadoCodigo || 'Sin estado' }}</span></td>
              <td class="row-actions">
                <button type="button" class="btn-sm" (click)="editar(h)">Editar</button>
                <select
                  class="state-select"
                  [ngModel]="h.estadoCodigo || 'Disponible'"
                  (ngModelChange)="cambiarEstadoDirecto(h, $event)">
                  @for (e of listaEstadosDisponibles(); track e.codigo) {
                    <option [value]="e.codigo">{{ e.nombre }}</option>
                  }
                </select>
              </td>
            </tr>
          } @empty {
            <tr><td colspan="6">No hay habitaciones registradas con esos filtros.</td></tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: [`
    .page-box { background: #fff; padding: 1.5rem; border-radius: 10px; box-shadow: 0 2px 8px rgba(0,0,0,0.06); }
    .header-row { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem; }
    .filters { display: flex; gap: 0.75rem; margin-bottom: 1rem; }
    select, input { padding: 0.5rem 0.75rem; border: 1px solid #cbd5e1; border-radius: 6px; background: #fff; }
    .alert-success, .alert-error {
      display: flex; justify-content: space-between; align-items: center;
      padding: 0.75rem 1rem; border-radius: 8px; margin-bottom: 1rem; font-size: 0.9rem; font-weight: 500;
    }
    .alert-success { background: #dcfce7; color: #166534; border: 1px solid #86efac; }
    .alert-error { background: #fee2e2; color: #b91c1c; border: 1px solid #fca5a5; }
    .alert-close { background: transparent; border: none; font-size: 1.2rem; cursor: pointer; color: inherit; line-height: 1; }
    .form-card { background: #f8fafc; padding: 1rem; border-radius: 8px; margin-bottom: 1rem; border: 1px solid #e2e8f0; }
    .grid-form { display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: 0.75rem; margin-bottom: 0.75rem; }
    .form-field { display: flex; flex-direction: column; gap: 0.25rem; }
    .form-field label { font-size: 0.85rem; font-weight: 600; color: #374151; }
    .price-hint { margin: 0 0 0.75rem; font-size: 0.85rem; color: #0369a1; font-weight: 500; }
    .actions, .row-actions { display: flex; gap: 0.5rem; align-items: center; }
    .btn-primary { background: #2563eb; color: #fff; border: none; padding: 0.55rem 1rem; border-radius: 6px; cursor: pointer; }
    .btn-primary:disabled { opacity: 0.6; cursor: not-allowed; }
    .btn-sec { background: #64748b; color: #fff; border: none; padding: 0.55rem 1rem; border-radius: 6px; cursor: pointer; }
    .btn-sm { padding: 0.38rem 0.75rem; border-radius: 6px; border: 1px solid #cbd5e1; background: #fff; cursor: pointer; }
    .state-select { padding: 0.35rem 0.6rem; border-radius: 6px; border: 1px solid #cbd5e1; font-size: 0.85rem; cursor: pointer; }
    .data-table { width: 100%; border-collapse: collapse; }
    .data-table th, .data-table td { padding: 0.75rem; border-bottom: 1px solid #e2e8f0; text-align: left; }
    .badge { background: #e0f2fe; color: #0369a1; padding: 0.25rem 0.6rem; border-radius: 999px; font-size: 0.8rem; font-weight: 600; }
  `]
})
export class HabitacionesComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly habitacionesService = inject(HabitacionesService);
  private readonly catalogosService = inject(CatalogosService);

  readonly habitaciones = signal<any[]>([]);
  readonly tiposHabitacion = signal<any[]>([]);
  readonly estados = signal<any[]>([]);
  readonly mostrarFormulario = signal(false);
  readonly editandoId = signal<number | null>(null);
  readonly guardando = signal(false);
  readonly mensajeExito = signal('');
  readonly errorMensaje = signal('');
  readonly desglosePrecio = signal('');

  filtroEstado = '';
  filtroTipo: number | null = null;

  readonly habitacionForm = this.fb.group({
    piso: [null as number | null, [Validators.required, Validators.min(1), Validators.max(10)]],
    tipoHabitacionId: [null as number | null, [Validators.required]],
    numero: ['', Validators.required],
    precioBase: [null as number | null, [Validators.required, Validators.min(0)]]
  });

  async ngOnInit(): Promise<void> {
    await Promise.all([this.cargarTipos(), this.cargarEstados(), this.cargarHabitaciones()]);
  }

  listaEstadosDisponibles(): any[] {
    return this.estados().length ? this.estados() : [
      { codigo: 'Disponible', nombre: 'Disponible' },
      { codigo: 'Reservada', nombre: 'Reservada' },
      { codigo: 'Ocupada', nombre: 'Ocupada' },
      { codigo: 'EnLimpieza', nombre: 'En Limpieza' },
      { codigo: 'EnMantenimiento', nombre: 'En Mantenimiento' },
      { codigo: 'Bloqueada', nombre: 'Bloqueada' }
    ];
  }

  async cargarTipos(): Promise<void> {
    try {
      const res = await this.catalogosService.listarTiposHabitacion();
      const lista = Array.isArray(res?.datos) ? res.datos : []; lista.sort((a: any, b: any) => (a.precioBasePorNoche ?? a.id) - (b.precioBasePorNoche ?? b.id)); this.tiposHabitacion.set(lista);
    } catch {}
  }

  async cargarEstados(): Promise<void> {
    try {
      const res = await this.catalogosService.listarEstados();
      const todos = Array.isArray(res?.datos) ? res.datos : [];
      this.estados.set(todos.filter((e: any) => e.entidad === 'Habitacion'));
    } catch {}
  }

  async cargarHabitaciones(): Promise<void> {
    try {
      const res = await this.habitacionesService.listar({
        codigoEstado: this.filtroEstado || undefined,
        tipoHabitacionId: this.filtroTipo ?? undefined
      });
      this.habitaciones.set(Array.isArray(res?.datos) ? res.datos : []);
    } catch {}
  }

  private normalizarTexto(txt: string): string {
    return (txt || '').toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '');
  }

  private obtenerPosicionPorTipo(tipoId: number | null): number {
    if (tipoId == null) return 0;
    const tipo = this.tiposHabitacion().find(t => Number(t.id) === Number(tipoId));
    const nombre = this.normalizarTexto(tipo?.nombre || '');

    if (nombre.includes('simple')) return 1;
    if (nombre.includes('estandar') || nombre.includes('doble')) return 2;
    if (nombre.includes('familiar')) return 3;
    if (nombre.includes('ejecutiva')) return 4;
    if (nombre.includes('presidencial')) return 5;

    const idx = this.tiposHabitacion().findIndex(t => Number(t.id) === Number(tipoId));
    return idx >= 0 ? idx + 1 : 0;
  }

  onPisoOTipoChange(): void {
    const pisoVal = Number(this.habitacionForm.get('piso')?.value);
    const rawTipo = this.habitacionForm.get('tipoHabitacionId')?.value;
    const tipoId = rawTipo != null ? Number(rawTipo) : null;
    const pos = this.obtenerPosicionPorTipo(tipoId);

    if (pisoVal >= 1 && pisoVal <= 10 && pos >= 1 && pos <= 5) {
      const numeroGenerado = String(pisoVal * 100 + pos);
      this.habitacionForm.patchValue({ numero: numeroGenerado }, { emitEvent: false });
    }

    this.recalcularPrecioBase();
  }

  onNumeroChange(): void {
    const num = (this.habitacionForm.get('numero')?.value || '').trim();
    if (!/^\d{3,4}$/.test(num)) return;

    const piso = Number(num.slice(0, -2));
    const pos = Number(num.slice(-1));

    if (piso >= 1 && piso <= 10) {
      this.habitacionForm.patchValue({ piso }, { emitEvent: false });
    }

    if (pos >= 1 && pos <= 5 && this.tiposHabitacion().length > 0) {
      const patrones = ['simple', 'estandar', 'familiar', 'ejecutiva', 'presidencial'];
      const patron = patrones[pos - 1];
      const tipo = this.tiposHabitacion().find(t => this.normalizarTexto(t.nombre).includes(patron))
        ?? this.tiposHabitacion()[pos - 1];
      if (tipo) {
        this.habitacionForm.patchValue({ tipoHabitacionId: Number(tipo.id) }, { emitEvent: false });
      }
    }

    this.recalcularPrecioBase();
  }

  recalcularPrecioBase(): void {
    const pisoVal = Number(this.habitacionForm.get('piso')?.value);
    const rawTipo = this.habitacionForm.get('tipoHabitacionId')?.value;
    const tipoId = rawTipo != null ? Number(rawTipo) : null;

    const tarifaPiso = pisoVal >= 1 ? pisoVal * 10000 : 0;
    const pos = this.obtenerPosicionPorTipo(tipoId);
    const tarifaTipo = pos > 0 ? pos * 10000 : 0;
    const total = tarifaPiso + tarifaTipo;

    if (tarifaPiso > 0 || tarifaTipo > 0) {
      this.habitacionForm.patchValue({ precioBase: total }, { emitEvent: false });
      const partes: string[] = [];
      if (tarifaPiso > 0) partes.push(`Piso ${pisoVal}: \u20a1${tarifaPiso.toLocaleString('es-CR')}`);
      if (tarifaTipo > 0) partes.push(`Tipo: \u20a1${tarifaTipo.toLocaleString('es-CR')}`);
      this.desglosePrecio.set(`C\u00e1lculo autom\u00e1tico \u2192 ${partes.join(' + ')} = \u20a1${total.toLocaleString('es-CR')}`);
    } else {
      this.desglosePrecio.set('');
    }
  }

  abrirNuevo(): void {
    this.limpiarAlertas();
    this.editandoId.set(null);
    this.desglosePrecio.set('');
    this.habitacionForm.reset({
      piso: null,
      tipoHabitacionId: null,
      numero: '',
      precioBase: null
    });
    this.mostrarFormulario.set(true);
  }

  editar(h: any): void {
    this.limpiarAlertas();
    this.editandoId.set(h.id);
    this.desglosePrecio.set('');
    this.habitacionForm.patchValue({
      piso: h.piso ?? null,
      tipoHabitacionId: h.tipoHabitacionId != null ? Number(h.tipoHabitacionId) : null,
      numero: h.numero,
      precioBase: h.precioPorNoche ?? null
    });
    this.mostrarFormulario.set(true);
  }

  cancelar(): void {
    this.limpiarAlertas();
    this.mostrarFormulario.set(false);
    this.editandoId.set(null);
    this.desglosePrecio.set('');
  }

  async guardar(): Promise<void> {
    if (this.habitacionForm.invalid) {
      this.habitacionForm.markAllAsTouched();
      this.errorMensaje.set('Completa Piso (1 a 10), Tipo de habitaci\u00f3n, N\u00famero y Precio Base.');
      return;
    }

    const valores = this.habitacionForm.getRawValue();
    if (valores.tipoHabitacionId == null || valores.piso == null) {
      this.errorMensaje.set('Seleccione el piso y el tipo de habitaci\u00f3n.');
      return;
    }

    this.limpiarAlertas();
    this.guardando.set(true);
    const id = this.editandoId();
    const precio = Number(valores.precioBase ?? 0);

    try {
      if (id) {
        const res = await this.habitacionesService.actualizar(id, {
          numero: valores.numero!.trim(),
          piso: Number(valores.piso),
          tipoHabitacionId: Number(valores.tipoHabitacionId),
          precioPorNoche: precio,
          activo: true,
          camas: [],
          amenidadIds: []
        });
        if (res && res.exito === false) {
          this.errorMensaje.set(res.mensaje || 'No se pudo actualizar la habitaci\u00f3n.');
          return;
        }
        this.mostrarNotificacion(`Habitaci\u00f3n ${valores.numero} actualizada correctamente.`);
      } else {
        const res = await this.habitacionesService.crear({
          numero: valores.numero!.trim(),
          piso: Number(valores.piso),
          tipoHabitacionId: Number(valores.tipoHabitacionId),
          precioPorNoche: precio,
          camas: [],
          amenidadIds: []
        });
        if (res && res.exito === false) {
          this.errorMensaje.set(res.mensaje || 'No se pudo crear la habitaci\u00f3n.');
          return;
        }
        this.mostrarNotificacion(`Habitaci\u00f3n ${valores.numero} creada correctamente (\u20a1${precio.toLocaleString('es-CR')}).`);
      }

      this.mostrarFormulario.set(false);
      this.editandoId.set(null);
      this.desglosePrecio.set('');
      await this.cargarHabitaciones();
    } catch (error: any) {
      this.errorMensaje.set(error?.error?.mensaje || 'Error al guardar la habitaci\u00f3n. Por favor intente nuevamente.');
    } finally {
      this.guardando.set(false);
    }
  }

  async cambiarEstadoDirecto(h: any, nuevoCodigo: string): Promise<void> {
    if (!nuevoCodigo || nuevoCodigo === h.estadoCodigo) return;
    this.limpiarAlertas();
    const estadoObj = this.listaEstadosDisponibles().find(e => e.codigo === nuevoCodigo);
    try {
      const res = await this.habitacionesService.cambiarEstado(h.id, nuevoCodigo);
      if (res && res.exito === false) {
        this.errorMensaje.set(res.mensaje || 'No se pudo cambiar el estado.');
        return;
      }
      await this.cargarHabitaciones();
      this.mostrarNotificacion(`Habitaci\u00f3n ${h.numero} actualizada a: ${estadoObj?.nombre || nuevoCodigo}.`);
    } catch (error: any) {
      this.errorMensaje.set(error?.error?.mensaje || 'Error al cambiar el estado de la habitaci\u00f3n.');
    }
  }

  obtenerNombreTipo(id: number | null): string {
    if (id == null) return '-';
    const tipo = this.tiposHabitacion().find(t => Number(t.id) === Number(id));
    return tipo ? tipo.nombre : id.toString();
  }

  private mostrarNotificacion(texto: string): void {
    this.mensajeExito.set(texto);
    setTimeout(() => {
      if (this.mensajeExito() === texto) this.mensajeExito.set('');
    }, 4500);
  }

  private limpiarAlertas(): void {
    this.mensajeExito.set('');
    this.errorMensaje.set('');
  }
}