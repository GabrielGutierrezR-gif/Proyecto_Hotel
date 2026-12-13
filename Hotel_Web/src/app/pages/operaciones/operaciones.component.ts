import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { OperacionesService } from '../../services/operaciones/operaciones.service';

@Component({
  selector: 'app-operaciones',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, CurrencyPipe, DatePipe],
  template: `
    <div class="page-box">
      <div class="header-row">
        <h2>Estadías y Pagos</h2>
        <div class="top-actions">
          <button type="button" class="btn-primary" (click)="vistaActiva.set('checkin')">+ Check-In</button>
          <button type="button" class="btn-ok" (click)="vistaActiva.set('pago')">+ Registrar Pago</button>
        </div>
      </div>

      @if (vistaActiva() === 'checkin') {
        <form [formGroup]="checkInForm" (ngSubmit)="hacerCheckIn()" class="form-card">
          <h3>Registrar Check-In</h3>
          <div class="grid-form">
            <input type="number" formControlName="reservacionId" placeholder="ID Reservación" />
            <input type="number" formControlName="habitacionId" placeholder="ID Habitación" />
            <input formControlName="observaciones" placeholder="Observaciones" />
          </div>
          <div class="actions">
            <button type="submit" class="btn-primary" [disabled]="checkInForm.invalid">Confirmar Check-In</button>
            <button type="button" class="btn-sec" (click)="vistaActiva.set('lista')">Cerrar</button>
          </div>
        </form>
      }

      @if (vistaActiva() === 'pago') {
        <form [formGroup]="pagoForm" (ngSubmit)="registrarPago()" class="form-card">
          <h3>Registrar Pago</h3>
          <div class="grid-form">
            <input type="number" formControlName="estadiaId" placeholder="ID Estadía" />
            <input type="number" formControlName="monto" placeholder="Monto" />
            <select formControlName="metodoPago">
              <option value="Efectivo">Efectivo</option>
              <option value="Tarjeta">Tarjeta</option>
              <option value="Transferencia">Transferencia</option>
            </select>
            <input formControlName="referencia" placeholder="Referencia" />
          </div>
          <div class="actions">
            <button type="submit" class="btn-ok" [disabled]="pagoForm.invalid">Guardar Pago</button>
            <button type="button" class="btn-sec" (click)="vistaActiva.set('lista')">Cerrar</button>
          </div>
        </form>
      }

      <table class="data-table">
        <thead>
          <tr>
            <th>ID Pago / Estadía</th>
            <th>Método</th>
            <th>Monto</th>
            <th>Fecha</th>
            <th>Acciones</th>
          </tr>
        </thead>
        <tbody>
          @for (p of pagos(); track p.id || $index) {
            <tr>
              <td>#{{ p.id }} (Estadía {{ p.estadiaId }})</td>
              <td>{{ p.metodoPago || 'Efectivo' }}</td>
              <td>{{ p.monto | currency:'CRC':'symbol':'1.0-0' }}</td>
              <td>{{ p.fechaPago | date:'short' }}</td>
              <td>
                @if (p.estadiaId) {
                  <button type="button" class="btn-del" (click)="hacerCheckOut(p.estadiaId)">Check-Out</button>
                }
              </td>
            </tr>
          } @empty {
            <tr><td colspan="5">No hay movimientos registrados todavía.</td></tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: [`
    .page-box { background: #fff; padding: 1.5rem; border-radius: 10px; box-shadow: 0 2px 8px rgba(0,0,0,0.06); }
    .header-row { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem; }
    .top-actions, .actions { display: flex; gap: 0.5rem; }
    .form-card { background: #f8fafc; padding: 1rem; border-radius: 8px; margin-bottom: 1rem; border: 1px solid #e2e8f0; }
    .grid-form { display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: 0.75rem; margin-bottom: 0.75rem; }
    input, select { padding: 0.5rem 0.75rem; border: 1px solid #cbd5e1; border-radius: 6px; }
    .btn-primary { background: #2563eb; color: #fff; border: none; padding: 0.55rem 1rem; border-radius: 6px; cursor: pointer; }
    .btn-ok { background: #16a34a; color: #fff; border: none; padding: 0.55rem 1rem; border-radius: 6px; cursor: pointer; }
    .btn-sec { background: #64748b; color: #fff; border: none; padding: 0.55rem 1rem; border-radius: 6px; cursor: pointer; }
    .btn-del { background: #dc2626; color: #fff; border: none; padding: 0.35rem 0.7rem; border-radius: 6px; cursor: pointer; }
    .data-table { width: 100%; border-collapse: collapse; }
    .data-table th, .data-table td { padding: 0.75rem; border-bottom: 1px solid #e2e8f0; text-align: left; }
  `]
})
export class OperacionesComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly operacionesService = inject(OperacionesService);

  readonly pagos = signal<any[]>([]);
  readonly vistaActiva = signal<'lista' | 'checkin' | 'pago'>('lista');

  readonly checkInForm = this.fb.nonNullable.group({
    reservacionId: [0, [Validators.required, Validators.min(1)]],
    habitacionId: [0, [Validators.required, Validators.min(1)]],
    observaciones: ['']
  });

  readonly pagoForm = this.fb.nonNullable.group({
    estadiaId: [0, [Validators.required, Validators.min(1)]],
    monto: [0, [Validators.required, Validators.min(1)]],
    metodoPago: ['Efectivo', Validators.required],
    referencia: ['']
  });

  async ngOnInit(): Promise<void> {
    await this.cargarPagos();
  }

  async cargarPagos(): Promise<void> {
    try {
      const res = await this.operacionesService.listarPagos({});
      const datos = res?.datos as any;
      this.pagos.set(Array.isArray(datos) ? datos : (datos?.items ?? []));
    } catch {
      this.pagos.set([]);
    }
  }

  async hacerCheckIn(): Promise<void> {
    if (this.checkInForm.invalid) return;
    await ((this.operacionesService as any).checkIn || (this.operacionesService as any).registrarCheckIn || (this.operacionesService as any).crearEstadia).call(this.operacionesService, this.checkInForm.getRawValue());
    this.vistaActiva.set('lista');
    await this.cargarPagos();
  }

  async registrarPago(): Promise<void> {
    if (this.pagoForm.invalid) return;
    await this.operacionesService.registrarPago(this.pagoForm.getRawValue());
    this.vistaActiva.set('lista');
    await this.cargarPagos();
  }

  async hacerCheckOut(estadiaId: number): Promise<void> {
    await ((this.operacionesService as any).checkOut || (this.operacionesService as any).registrarCheckOut || (this.operacionesService as any).cerrarEstadia).call(this.operacionesService, estadiaId);
    await this.cargarPagos();
  }
}

