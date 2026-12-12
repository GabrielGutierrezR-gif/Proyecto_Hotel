import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ClientesService } from '../../services/clientes/clientes.service';

@Component({
  selector: 'app-clientes',
  standalone: true,
  imports: [CommonModule, FormsModule, ReactiveFormsModule],
  template: `
    <div class="page-box">
      <div class="header-row">
        <h2>Gestión de Clientes</h2>
        <button type="button" class="btn-primary" (click)="abrirNuevo()">+ Nuevo Cliente</button>
      </div>

      <div class="filters">
        <input
          type="text"
          placeholder="Buscar por nombre, correo o identificación..."
          [(ngModel)]="filtroBuscar"
          (ngModelChange)="cargarClientes()" />
      </div>

      @if (mostrarFormulario()) {
        <form [formGroup]="clienteForm" (ngSubmit)="guardar()" class="form-card">
          <h3>{{ editandoId() ? 'Editar Cliente' : 'Nuevo Cliente' }}</h3>
          <div class="grid-form">
            <input formControlName="nombreCompleto" placeholder="Nombre completo" />
            <input formControlName="identificacion" placeholder="Identificación / Cédula" />
            <input type="email" formControlName="email" placeholder="Correo electrónico" />
            <input formControlName="telefono" placeholder="Teléfono" />
          </div>
          <div class="actions">
            <button type="submit" class="btn-primary" [disabled]="clienteForm.invalid">Guardar</button>
            <button type="button" class="btn-sec" (click)="mostrarFormulario.set(false)">Cancelar</button>
          </div>
        </form>
      }

      <table class="data-table">
        <thead>
          <tr>
            <th>Nombre</th>
            <th>Identificación</th>
            <th>Correo</th>
            <th>Teléfono</th>
            <th>Acciones</th>
          </tr>
        </thead>
        <tbody>
          @for (c of clientes(); track c.id) {
            <tr>
              <td>{{ c.nombreCompleto || c.nombre }}</td>
              <td>{{ c.identificacion || c.numeroDocumento || '-' }}</td>
              <td>{{ c.email || c.correo || '-' }}</td>
              <td>{{ c.telefono || '-' }}</td>
              <td class="row-actions">
                <button type="button" (click)="editar(c)">Editar</button>
                <button type="button" class="btn-del" (click)="eliminar(c.id)">Eliminar</button>
              </td>
            </tr>
          } @empty {
            <tr><td colspan="5">No se encontraron clientes registrados.</td></tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: [`
    .page-box { background: #fff; padding: 1.5rem; border-radius: 10px; box-shadow: 0 2px 8px rgba(0,0,0,0.06); }
    .header-row { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem; }
    .filters { margin-bottom: 1rem; }
    .filters input { width: 100%; max-width: 400px; }
    input { padding: 0.5rem 0.75rem; border: 1px solid #cbd5e1; border-radius: 6px; }
    .form-card { background: #f8fafc; padding: 1rem; border-radius: 8px; margin-bottom: 1rem; border: 1px solid #e2e8f0; }
    .grid-form { display: grid; grid-template-columns: repeat(auto-fit, minmax(200px, 1fr)); gap: 0.75rem; margin-bottom: 0.75rem; }
    .actions, .row-actions { display: flex; gap: 0.5rem; }
    .btn-primary { background: #2563eb; color: #fff; border: none; padding: 0.55rem 1rem; border-radius: 6px; cursor: pointer; }
    .btn-sec { background: #64748b; color: #fff; border: none; padding: 0.55rem 1rem; border-radius: 6px; cursor: pointer; }
    .btn-del { background: #dc2626; color: #fff; border: none; padding: 0.35rem 0.7rem; border-radius: 6px; cursor: pointer; }
    .data-table { width: 100%; border-collapse: collapse; }
    .data-table th, .data-table td { padding: 0.75rem; border-bottom: 1px solid #e2e8f0; text-align: left; }
  `]
})
export class ClientesComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly clientesService = inject(ClientesService);

  readonly clientes = signal<any[]>([]);
  readonly mostrarFormulario = signal(false);
  readonly editandoId = signal<number | null>(null);
  filtroBuscar = '';

  readonly clienteForm = this.fb.nonNullable.group({
    nombreCompleto: ['', Validators.required],
    identificacion: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    telefono: ['']
  });

  async ngOnInit(): Promise<void> {
    await this.cargarClientes();
  }

  async cargarClientes(): Promise<void> {
    try {
      const res = await this.clientesService.listarPaginado({
        buscar: this.filtroBuscar || undefined,
        pagina: 1,
        tamanoPagina: 50
      });
      const datos = res?.datos as any;
      const lista = Array.isArray(datos) ? datos : (datos?.items ?? []);
      this.clientes.set(lista);
    } catch {
      this.clientes.set([]);
    }
  }

  abrirNuevo(): void {
    this.editandoId.set(null);
    this.clienteForm.reset({ nombreCompleto: '', identificacion: '', email: '', telefono: '' });
    this.mostrarFormulario.set(true);
  }

  editar(c: any): void {
    this.editandoId.set(c.id);
    this.clienteForm.patchValue({
      nombreCompleto: c.nombreCompleto || c.nombre || '',
      identificacion: c.identificacion || c.numeroDocumento || '',
      email: c.email || c.correo || '',
      telefono: c.telefono || ''
    });
    this.mostrarFormulario.set(true);
  }

  async guardar(): Promise<void> {
    if (this.clienteForm.invalid) return;
    const payload = this.clienteForm.getRawValue();
    const id = this.editandoId();
    if (id) {
      await this.clientesService.actualizar(id, payload);
    } else {
      await this.clientesService.crear(payload);
    }
    this.mostrarFormulario.set(false);
    await this.cargarClientes();
  }

  async eliminar(id: number): Promise<void> {
    await this.clientesService.desactivar(id);
    await this.cargarClientes();
  }
}
