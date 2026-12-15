import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, DecimalPipe } from '@angular/common';
import { OperacionesService } from '../../services/operaciones/operaciones.service';
import { HabitacionesService } from '../../services/habitaciones/habitaciones.service';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, DecimalPipe],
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
            <span class="kpi-label">Ocupaci\u00f3n</span>
            <h3>{{ porcentajeOcupacion() }}%</h3>
          </div>
          <div class="kpi-card">
            <span class="kpi-label">Ingresos del D\u00eda</span>
            <h3>\u20a1{{ ingresosDia() | number:'1.2-2' }}</h3>
          </div>
          <div class="kpi-card">
            <span class="kpi-label">Ingresos del Mes</span>
            <h3>\u20a1{{ ingresosMes() | number:'1.2-2' }}</h3>
          </div>
          <div class="kpi-card">
            <span class="kpi-label">Pedidos Activos</span>
            <h3>{{ pedidosActivos() }}</h3>
          </div>
          <div class="kpi-card info">
            <span class="kpi-label">Llegadas / Salidas hoy</span>
            <h3>{{ llegadasHoy() }} / {{ salidasHoy() }}</h3>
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
  readonly pedidosActivos = signal(0);
  readonly llegadasHoy = signal(0);
  readonly salidasHoy = signal(0);

  async ngOnInit(): Promise<void> {
    try {
      const [habRes, repRes] = await Promise.allSettled([
        this.habitacionesService.listar(),
        this.operacionesService.dashboard()
      ]);

      if (repRes.status === 'fulfilled' && repRes.value?.datos) {
        const d: any = repRes.value.datos;
        this.totalHabitaciones.set(Number(d.totalHabitaciones ?? 0));
        this.disponibles.set(Number(d.habitacionesDisponibles ?? 0));
        this.ocupadas.set(Number(d.habitacionesOcupadas ?? 0));
        this.porcentajeOcupacion.set(Math.round(Number(d.porcentajeOcupacion ?? 0)));
        this.ingresosDia.set(Number(d.ingresosHoy ?? 0));
        this.ingresosMes.set(Number(d.ingresosMes ?? 0));
        this.pedidosActivos.set(Number(d.pedidosActivos ?? 0));
        this.llegadasHoy.set(Number(d.llegadasHoy ?? 0));
        this.salidasHoy.set(Number(d.salidasHoy ?? 0));
      } else if (habRes.status === 'fulfilled' && Array.isArray(habRes.value?.datos)) {
        const lista: any[] = habRes.value.datos;
        const ocup = lista.filter((h) => h.estadoCodigo === 'Ocupada').length;
        this.totalHabitaciones.set(lista.length);
        this.disponibles.set(lista.filter((h) => h.estadoCodigo === 'Disponible').length);
        this.ocupadas.set(ocup);
        this.porcentajeOcupacion.set(lista.length > 0 ? Math.round((ocup / lista.length) * 100) : 0);
      }
    } finally {
      this.cargando.set(false);
    }
  }
}