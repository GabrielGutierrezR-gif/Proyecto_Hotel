import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ReservacionesService } from '../../services/reservaciones/reservaciones.service';

@Component({
  selector: 'app-reservaciones',
  standalone: true,
  imports: [CommonModule, FormsModule, ReactiveFormsModule],
  template: `
    <div class="page-box">
      <div class="header-row">
        <h2>Gestión de Reservaciones</h2>
        <button type="button" class="btn-primary" (click)="abrirNuevo()">+ Nueva Reservación</button>
      </div>

      <div class="filters">
        <select [(ngModel)]="filtroEstado" (change)="cargarReservaciones()">
          <option value="">Todos los estados</option>
          <option value="Pendiente">Pendiente</option>
          <option value="Confirmada">Confirmada</option>
          <option value="Cancelada">Cancelada</option>
        </select>
      </div>

      @if (mostrarFormulario()) {
        <form [formGroup]="reservacionForm" (ngSubmit)="guardar()" class="form-card">
          <h3>Nueva Reservación</h3>
          <div class="grid-form">
            <input type="number" formControlName="clienteId" placeholder="ID Cliente" />
            <input type="date" formControlName="fechaEntrada" />
            <input type="date" formControlName="fechaSalida" />
            <input type="number" formControlName="cantidadHuespedes" placeholder="Huéspedes" />
          </div>
          <div class="actions">
            <button type="submit" class="btn-primary" [disabled]="reservacionForm.invalid">Registrar</button>
            <button type="button" class="btn-sec" (click)="mostrarFormulario.set(false)">Cancelar</button>
          </div>
        </form>
      }

      <table class="data-table">
        <thead>
          <tr>
            <th>Código / ID</th>
            <th>Cliente</th>
            <th>Entrada</th>
            <th>Salida</th>
            <th>Estado</th>
            <th>Acciones</th>
          </tr>
        </thead>
        <tbody>
          @for (r of reservaciones(); track r.id) {
            <tr>
              <td>{{ r.codigo || '#' + r.id }}</td>
              <td>{{ r.clienteNombre || r.clienteId }}</td>
              <td>{{ r.fechaEntrada | date:'yyyy-MM-dd' }}</td>
              <td>{{ r.fechaSalida | date:'yyyy-MM-dd' }}</td>
              <td><span class="badge">{{ r.codigoEstado || r.estado || 'Pendiente' }}</span></td>
              <td class="row-actions">
                <button type="button" class="btn-ok" (click)="confirmar(r.id)">Confirmar</button>
                <button type="button" class="btn-del" (click)="cancelar(r.id)">Cancelar</button>
              </td>
            </tr>
          } @empty {
            <tr><td colspan="6">No hay reservaciones registradas.</td></tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: [`
    .page-box { background: #fff; padding: 1.5rem; border-radius: 10px; box-shadow: 0 2px 8px rgba(0,0,0,0.06); }
    .header-row { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem; }
    .filters { margin-bottom: 1rem; }
    select, input { padding: 0.5rem 0.75rem; border: 1px solid #cbd5e1; border-radius: 6px; }
    .form-card { background: #f8fafc; padding: 1rem; border-radius: 8px; margin-bottom: 1rem; border: 1px solid #e2e8f0; }
    .grid-form { display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: 0.75rem; margin-bottom: 0.75rem; }
    .actions, .row-actions { display: flex; gap: 0.5rem; }
    .btn-primary { background: #2563eb; color: #fff; border: none; padding: 0.55rem 1rem; border-radius: 6px; cursor: pointer; }
    .btn-sec { background: #64748b; color: #fff; border: none; padding: 0.55rem 1rem; border-radius: 6px; cursor: pointer; }
    .btn-ok { background: #16a34a; color: #fff; border: none; padding: 0.35rem 0.7rem; border-radius: 6px; cursor: pointer; }
    .btn-del { background: #dc2626; color: #fff; border: none; padding: 0.35rem 0.7rem; border-radius: 6px; cursor: pointer; }
    .data-table { width: 100%; border-collapse: collapse; }
    .data-table th, .data-table td { padding: 0.75rem; border-bottom: 1px solid #e2e8f0; text-align: left; }
    .badge { background: #e0f2fe; color: #0369a1; padding: 0.25rem 0.6rem; border-radius: 999px; font-size: 0.8rem; font-weight: 600; }
  `]
})
export class ReservacionesComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly reservacionesService = inject(ReservacionesService);

  readonly reservaciones = signal<any[]>([]);
  readonly mostrarFormulario = signal(false);
  filtroEstado = '';

  readonly reservacionForm = this.fb.nonNullable.group({
    clienteId: [0, [Validators.required, Validators.min(1)]],
    fechaEntrada: ['', Validators.required],
    fechaSalida: ['', Validators.required],
    cantidadHuespedes: [1, [Validators.required, Validators.min(1)]]
  });

  async ngOnInit(): Promise<void> {
    await this.cargarReservaciones();
  }

  async cargarReservaciones(): Promise<void> {
    try {
      const res = await this.reservacionesService.listarPaginado({
        codigoEstado: this.filtroEstado || undefined,
        pagina: 1,
        tamanoPagina: 50
      });
      const datos = res?.datos as any;
      const lista = Array.isArray(datos) ? datos : (datos?.items ?? []);
      this.reservaciones.set(lista);
    } catch {
      this.reservaciones.set([]);
    }
  }

  abrirNuevo(): void {
    this.reservacionForm.reset({ clienteId: 0, fechaEntrada: '', fechaSalida: '', cantidadHuespedes: 1 });
    this.mostrarFormulario.set(true);
  }

  async guardar(): Promise<void> {
    if (this.reservacionForm.invalid) return;
    await this.reservacionesService.crear(this.reservacionForm.getRawValue());
    this.mostrarFormulario.set(false);
    await this.cargarReservaciones();
  }

  async confirmar(id: number): Promise<void> {
    await this.reservacionesService.confirmar(id, {});
    await this.cargarReservaciones();
  }

  async cancelar(id: number): Promise<void> {
    await this.reservacionesService.cancelar(id, { motivo: 'Cancelada desde panel web' });
    await this.cargarReservaciones();
  }
}

