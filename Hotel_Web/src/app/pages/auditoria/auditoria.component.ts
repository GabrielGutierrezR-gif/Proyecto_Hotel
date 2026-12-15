import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { OperacionesService } from '../../services/operaciones/operaciones.service';

@Component({
  selector: 'app-auditoria',
  standalone: true,
  imports: [CommonModule, FormsModule, DatePipe],
  template: `
    <div class="page-box">
      <div class="header-row">
        <h2>Bitácora de Auditoría</h2>
        <div class="filters">
          <input type="text" [(ngModel)]="filtroEntidad" placeholder="Entidad (ej. Habitacion)" />
          <input type="text" [(ngModel)]="filtroAccion" placeholder="Acción (ej. Crear)" />
          <button type="button" class="btn-primary" (click)="cargarAuditoria()">Filtrar</button>
        </div>
      </div>

      <table class="data-table">
        <thead>
          <tr>
            <th>Fecha</th>
            <th>Usuario</th>
            <th>Acción</th>
            <th>Entidad</th>
            <th>Detalle</th>
          </tr>
        </thead>
        <tbody>
          @for (item of registros(); track item.id || $index) {
            <tr>
              <td>{{ item.fechaUtc | date:'short' }}</td>
              <td>{{ item.usuario || (item.usuarioId ? ('Usuario ' + item.usuarioId) : 'Sistema') }}</td>
              <td><span class="badge">{{ item.accion }}</span></td>
              <td>{{ item.entidad }}</td>
              <td>{{ item.datos || (item.entidad + ' #' + item.entidadId) }}</td>
            </tr>
          } @empty {
            <tr><td colspan="5">No se encontraron eventos de auditoría.</td></tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: [`
    .page-box { background: #fff; padding: 1.5rem; border-radius: 10px; box-shadow: 0 2px 8px rgba(0,0,0,0.06); }
    .header-row { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem; flex-wrap: wrap; gap: 0.75rem; }
    .filters { display: flex; gap: 0.5rem; flex-wrap: wrap; }
    input { padding: 0.5rem 0.75rem; border: 1px solid #cbd5e1; border-radius: 6px; }
    .btn-primary { background: #2563eb; color: #fff; border: none; padding: 0.55rem 1rem; border-radius: 6px; cursor: pointer; }
    .data-table { width: 100%; border-collapse: collapse; }
    .data-table th, .data-table td { padding: 0.75rem; border-bottom: 1px solid #e2e8f0; text-align: left; }
    .badge { background: #f1f5f9; color: #334155; padding: 0.25rem 0.6rem; border-radius: 999px; font-size: 0.8rem; font-weight: 600; }
  `]
})
export class AuditoriaComponent implements OnInit {
  private readonly operacionesService = inject(OperacionesService);

  readonly registros = signal<any[]>([]);
  filtroEntidad = '';
  filtroAccion = '';

  async ngOnInit(): Promise<void> {
    await this.cargarAuditoria();
  }

  async cargarAuditoria(): Promise<void> {
    try {
      const res = await this.operacionesService.listarAuditoria({
        entidad: this.filtroEntidad || undefined,
        accion: this.filtroAccion || undefined,
        pagina: 1,
        tamanoPagina: 50
      });
      const datos = res?.datos as any;
      if (res?.exito) {
        // alerta de carga silenciada
      }
      this.registros.set(Array.isArray(datos) ? datos : (datos?.items ?? []));
    } catch {
      this.registros.set([]);
    }
  }
}
