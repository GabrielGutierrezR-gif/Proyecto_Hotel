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
        <h2>Gestión de Habitaciones</h2>
        <button type="button" class="btn-primary" (click)="abrirNuevo()">+ Nueva Habitación</button>
      </div>

      <div class="filters">
        <select [(ngModel)]="filtroEstado" (change)="cargarHabitaciones()">
          <option value="">Todos los estados</option>
          <option value="Disponible">Disponible</option>
          <option value="Ocupada">Ocupada</option>
          <option value="En Limpieza">En Limpieza</option>
          <option value="Mantenimiento">Mantenimiento</option>
        </select>

        <select [(ngModel)]="filtroTipo" (change)="cargarHabitaciones()">
          <option [ngValue]="0">Todos los tipos</option>
          @for (t of tiposHabitacion(); track t.id) {
            <option [ngValue]="t.id">{{ t.nombre }}</option>
          }
        </select>
      </div>

      @if (mostrarFormulario()) {
        <form [formGroup]="habitacionForm" (ngSubmit)="guardar()" class="form-card">
          <h3>{{ editandoId() ? 'Editar Habitación' : 'Nueva Habitación' }}</h3>
          <div class="grid-form">
            <input formControlName="numero" placeholder="Número (ej. 101)" />
            <input type="number" formControlName="piso" placeholder="Piso" />
            <select formControlName="tipoHabitacionId">
              <option [ngValue]="0">Seleccione Tipo...</option>
              @for (t of tiposHabitacion(); track t.id) {
                <option [ngValue]="t.id">{{ t.nombre }}</option>
              }
            </select>
            <input type="number" formControlName="precioBase" placeholder="Precio base" />
          </div>
          <div class="actions">
            <button type="submit" class="btn-primary" [disabled]="habitacionForm.invalid">Guardar</button>
            <button type="button" class="btn-sec" (click)="mostrarFormulario.set(false)">Cancelar</button>
          </div>
        </form>
      }

      <table class="data-table">
        <thead>
          <tr>
            <th>Número</th>
            <th>Piso</th>
            <th>Tipo</th>
            <th>Estado</th>
            <th>Acciones</th>
          </tr>
        </thead>
        <tbody>
          @for (h of habitaciones(); track h.id) {
            <tr>
              <td>{{ h.numero }}</td>
              <td>{{ h.piso }}</td>
              <td>{{ h.tipoHabitacionNombre || h.tipoHabitacionId }}</td>
              <td><span class="badge">{{ h.codigoEstado || h.estado || 'Disponible' }}</span></td>
              <td class="row-actions">
                <button type="button" (click)="editar(h)">Editar</button>
                <button type="button" (click)="rotarEstado(h)">Cambiar Estado</button>
              </td>
            </tr>
          } @empty {
            <tr><td colspan="5">No hay habitaciones registradas con esos filtros.</td></tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: [`
    .page-box { background: #fff; padding: 1.5rem; border-radius: 10px; box-shadow: 0 2px 8px rgba(0,0,0,0.06); }
    .header-row { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem; }
    .filters { display: flex; gap: 0.75rem; margin-bottom: 1rem; }
    select, input { padding: 0.5rem 0.75rem; border: 1px solid #cbd5e1; border-radius: 6px; }
    .form-card { background: #f8fafc; padding: 1rem; border-radius: 8px; margin-bottom: 1rem; border: 1px solid #e2e8f0; }
    .grid-form { display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: 0.75rem; margin-bottom: 0.75rem; }
    .actions, .row-actions { display: flex; gap: 0.5rem; }
    .btn-primary { background: #2563eb; color: #fff; border: none; padding: 0.55rem 1rem; border-radius: 6px; cursor: pointer; }
    .btn-sec { background: #64748b; color: #fff; border: none; padding: 0.55rem 1rem; border-radius: 6px; cursor: pointer; }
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
  readonly mostrarFormulario = signal(false);
  readonly editandoId = signal<number | null>(null);

  filtroEstado = '';
  filtroTipo = 0;

  readonly habitacionForm = this.fb.nonNullable.group({
    numero: ['', Validators.required],
    piso: [1, [Validators.required, Validators.min(1)]],
    tipoHabitacionId: [0, [Validators.required, Validators.min(1)]],
    precioBase: [0, [Validators.required, Validators.min(0)]]
  });

  async ngOnInit(): Promise<void> {
    await Promise.all([this.cargarTipos(), this.cargarHabitaciones()]);
  }

  async cargarTipos(): Promise<void> {
    try {
      const res = await this.catalogosService.listarTiposHabitacion();
      this.tiposHabitacion.set(Array.isArray(res?.datos) ? res.datos : []);
    } catch {}
  }

  async cargarHabitaciones(): Promise<void> {
    try {
      const res = await this.habitacionesService.listar({
        codigoEstado: this.filtroEstado || undefined,
        tipoHabitacionId: this.filtroTipo || undefined
      });
      this.habitaciones.set(Array.isArray(res?.datos) ? res.datos : []);
    } catch {}
  }

  abrirNuevo(): void {
    this.editandoId.set(null);
    this.habitacionForm.reset({ numero: '', piso: 1, tipoHabitacionId: 0, precioBase: 0 });
    this.mostrarFormulario.set(true);
  }

  editar(h: any): void {
    this.editandoId.set(h.id);
    this.habitacionForm.patchValue({
      numero: h.numero,
      piso: h.piso ?? 1,
      tipoHabitacionId: h.tipoHabitacionId ?? 0,
      precioBase: h.precioBase ?? 0
    });
    this.mostrarFormulario.set(true);
  }

  async guardar(): Promise<void> {
    if (this.habitacionForm.invalid) return;
    const payload = this.habitacionForm.getRawValue();
    const id = this.editandoId();
    if (id) {
      await this.habitacionesService.actualizar(id, payload);
    } else {
      await this.habitacionesService.crear(payload);
    }
    this.mostrarFormulario.set(false);
    await this.cargarHabitaciones();
  }

  async rotarEstado(h: any): Promise<void> {
    const estados = ['Disponible', 'En Limpieza', 'Ocupada', 'Mantenimiento'];
    const actual = h.codigoEstado || h.estado || 'Disponible';
    const siguiente = estados[(estados.indexOf(actual) + 1) % estados.length];
    await this.habitacionesService.cambiarEstado(h.id, siguiente);
    await this.cargarHabitaciones();
  }
}
