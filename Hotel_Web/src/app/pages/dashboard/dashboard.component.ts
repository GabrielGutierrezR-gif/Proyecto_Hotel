import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, CurrencyPipe } from '@angular/common';
import { OperacionesService } from '../../services/operaciones/operaciones.service';
import { HabitacionesService } from '../../services/habitaciones/habitaciones.service';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, CurrencyPipe],
  template: `
    <div class="dashboard-page">
      <h2>Panel General del Hotel</h2>

      @if (cargando()) {
        <p>Cargando indicadores...</p>
      } @else {
        <div class="kpi-grid">
          <div class="kpi-card">
            <span class="kpi-label">Total Habitaciones</span>
            <h3>{{ totalHabitaciones() }}</h3>
          </div>
          <div class="kpi-card ok">
            <span class="kpi-label">Disponibles</span>
            <h3>{{ disponibles() }}</h3>
          </div>
          <div class="kpi-card warn">
            <span class="kpi-label">Ocupadas</span>
            <h3>{{ ocupadas() }}</h3>
          </div>
          <div class="kpi-card info">
            <span class="kpi-label">Ocupación</span>
            <h3>{{ porcentajeOcupacion() }}%</h3>
          </div>
          <div class="kpi-card">
            <span class="kpi-label">Ingresos del Día</span>
            <h3>{{ ingresosDia() | currency:'CRC':'symbol':'1.0-0' }}</h3>
          </div>
          <div class="kpi-card">
            <span class="kpi-label">Ingresos del Mes</span>
            <h3>{{ ingresosMes() | currency:'CRC':'symbol':'1.0-0' }}</h3>
          </div>
        </div>
      }
    </div>
  `,
  styles: [`
    .dashboard-page h2 { margin-top: 0; color: #1e293b; }
    .kpi-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(200px, 1fr)); gap: 1rem; margin-top: 1rem; }
    .kpi-card { background: #fff; padding: 1.25rem; border-radius: 10px; box-shadow: 0 2px 8px rgba(0,0,0,0.06); border-left: 4px solid #2563eb; }
    .kpi-card.ok { border-left-color: #16a34a; }
    .kpi-card.warn { border-left-color: #dc2626; }
    .kpi-card.info { border-left-color: #0284c7; }
    .kpi-label { font-size: 0.85rem; color: #64748b; font-weight: 600; }
    .kpi-card h3 { margin: 0.4rem 0 0; font-size: 1.6rem; color: #0f172a; }
  `]
})
export class DashboardComponent implements OnInit {
  private readonly operacionesService = inject(OperacionesService);
  private readonly habitacionesService = inject(HabitacionesService);

  readonly cargando = signal(true);
  readonly totalHabitaciones = signal(0);
  readonly disponibles = signal(0);
  readonly ocupadas = signal(0);
  readonly porcentajeOcupacion = signal(0);
  readonly ingresosDia = signal(0);
  readonly ingresosMes = signal(0);

  async ngOnInit(): Promise<void> {
    try {
      const [habRes, repRes] = await Promise.allSettled([
        this.habitacionesService.listar(),
        ((this.operacionesService as any).reporteOcupacion ? (this.operacionesService as any).reporteOcupacion() : Promise.resolve(null))
      ]);

      if (habRes.status === 'fulfilled' && habRes.value?.datos) {
        const lista = Array.isArray(habRes.value.datos) ? habRes.value.datos : [];
        const total = lista.length;
        const disp = lista.filter((h: any) => (h.codigoEstado || h.estado || '').toLowerCase().includes('disp')).length;
        const ocup = lista.filter((h: any) => (h.codigoEstado || h.estado || '').toLowerCase().includes('ocup')).length;
        this.totalHabitaciones.set(total);
        this.disponibles.set(disp);
        this.ocupadas.set(ocup);
        this.porcentajeOcupacion.set(total > 0 ? Math.round((ocup / total) * 100) : 0);
      }

      if (repRes.status === 'fulfilled' && repRes.value?.datos) {
        const d = repRes.value.datos;
        this.ingresosDia.set(Number(d.ingresosDia ?? d.totalDia ?? 0));
        this.ingresosMes.set(Number(d.ingresosMes ?? d.totalMes ?? 0));
      }
    } finally {
      this.cargando.set(false);
    }
  }
}

