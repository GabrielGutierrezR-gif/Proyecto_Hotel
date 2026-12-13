import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { OperacionesService } from '../../services/operaciones/operaciones.service';

@Component({
  selector: 'app-pedidos',
  standalone: true,
  imports: [CommonModule, FormsModule, CurrencyPipe, DatePipe],
  template: `
    <div class="page-box">
      <div class="header-row">
        <h2>Pedidos de Restaurante</h2>
        <div class="filters">
          <input type="number" [(ngModel)]="estadiaIdFiltro" placeholder="Filtrar por ID Estadía" />
          <button type="button" class="btn-primary" (click)="cargarPedidos()">Consultar</button>
        </div>
      </div>

      <table class="data-table">
        <thead>
          <tr>
            <th>Pedido</th>
            <th>Estadía</th>
            <th>Fecha</th>
            <th>Total</th>
            <th>Estado</th>
          </tr>
        </thead>
        <tbody>
          @for (p of pedidos(); track p.id || $index) {
            <tr>
              <td>#{{ p.id }}</td>
              <td>{{ p.estadiaId || '-' }}</td>
              <td>{{ p.fechaPedido | date:'short' }}</td>
              <td>{{ p.total | currency:'CRC':'symbol':'1.0-0' }}</td>
              <td><span class="badge">{{ p.estado || 'Registrado' }}</span></td>
            </tr>
          } @empty {
            <tr><td colspan="5">No hay pedidos de restaurante registrados.</td></tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: [`
    .page-box { background: #fff; padding: 1.5rem; border-radius: 10px; box-shadow: 0 2px 8px rgba(0,0,0,0.06); }
    .header-row { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem; flex-wrap: wrap; gap: 0.75rem; }
    .filters { display: flex; gap: 0.5rem; }
    input { padding: 0.5rem 0.75rem; border: 1px solid #cbd5e1; border-radius: 6px; }
    .btn-primary { background: #2563eb; color: #fff; border: none; padding: 0.55rem 1rem; border-radius: 6px; cursor: pointer; }
    .data-table { width: 100%; border-collapse: collapse; }
    .data-table th, .data-table td { padding: 0.75rem; border-bottom: 1px solid #e2e8f0; text-align: left; }
    .badge { background: #e0f2fe; color: #0369a1; padding: 0.25rem 0.6rem; border-radius: 999px; font-size: 0.8rem; font-weight: 600; }
  `]
})
export class PedidosComponent implements OnInit {
  private readonly operacionesService = inject(OperacionesService);

  readonly pedidos = signal<any[]>([]);
  estadiaIdFiltro: number | null = null;

  async ngOnInit(): Promise<void> {
    await this.cargarPedidos();
  }

  async cargarPedidos(): Promise<void> {
    try {
      const res = await this.operacionesService.listarPedidosPaginado({
        codigoEstado: this.estadiaIdFiltro ? String(this.estadiaIdFiltro) : undefined,
        pagina: 1,
        tamanoPagina: 50
      });
      const datos = res?.datos as any;
      this.pedidos.set(Array.isArray(datos) ? datos : (datos?.items ?? []));
    } catch {
      this.pedidos.set([]);
    }
  }
}

