import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { CatalogosService } from '../../services/catalogos/catalogos.service';

interface CatalogoTab {
  key: string;
  label: string;
}

@Component({
  selector: 'app-catalogos',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="page-box">
      <h2>Catálogos del Sistema</h2>

      <div class="tabs-bar">
        @for (tab of tabs; track tab.key) {
          <button
            type="button"
            class="tab-btn"
            [class.active]="selectedTab() === tab.key"
            (click)="seleccionar(tab.key)">
            {{ tab.label }}
          </button>
        }
      </div>

      @if (cargando()) {
        <p>Cargando catálogo...</p>
      } @else {
        <table class="data-table">
          <thead>
            <tr>
              <th>ID</th>
              <th>Código / Nombre</th>
              <th>Descripción</th>
              <th>Estado</th>
            </tr>
          </thead>
          <tbody>
            @for (item of items(); track item.id || $index) {
              <tr>
                <td>{{ item.id }}</td>
                <td>{{ item.nombre || item.codigo || item.categoria || item.tipoTemporada || 'Sin nombre' }}</td>
                <td>{{ detalle(item) }}</td>
                <td>{{ item.activo === false ? 'Inactivo' : 'Activo' }}</td>
              </tr>
            } @empty {
              <tr><td colspan="4">No hay registros en este catálogo.</td></tr>
            }
          </tbody>
        </table>
      }
    </div>
  `,
  styles: [`
    .page-box { background: #fff; padding: 1.5rem; border-radius: 10px; box-shadow: 0 2px 8px rgba(0,0,0,0.06); }
    .tabs-bar { display: flex; flex-wrap: wrap; gap: 0.5rem; margin-bottom: 1.25rem; }
    .tab-btn { padding: 0.5rem 0.85rem; border: 1px solid #cbd5e1; background: #f8fafc; border-radius: 6px; cursor: pointer; font-weight: 500; }
    .tab-btn.active { background: #2563eb; color: #fff; border-color: #2563eb; }
    .data-table { width: 100%; border-collapse: collapse; }
    .data-table th, .data-table td { padding: 0.7rem; border-bottom: 1px solid #e2e8f0; text-align: left; }
  `]
})
export class CatalogosComponent implements OnInit {
  private readonly catalogosService = inject(CatalogosService);

  readonly tabs: CatalogoTab[] = [
    { key: 'tipos-habitacion', label: 'Tipos de Habitación' },
    { key: 'tipos-cliente', label: 'Tipos de Cliente' },
    { key: 'estados', label: 'Estados' },
    { key: 'temporadas', label: 'Temporadas' },
    { key: 'impuestos', label: 'Impuestos' },
    { key: 'descuentos', label: 'Descuentos' },
    { key: 'amenidades', label: 'Amenidades' },
    { key: 'tipos-cama', label: 'Tipos de Cama' },
    { key: 'tipos-documento', label: 'Tipos de Documento' },
    { key: 'politicas-edad', label: 'Políticas de Edad' }
  ];

  readonly selectedTab = signal('tipos-habitacion');
  readonly items = signal<any[]>([]);
  readonly cargando = signal(false);

  // Resume los campos propios de cada catálogo (la API no siempre devuelve "descripcion")
  detalle(item: any): string {
    const partes: string[] = [];
    if (item.entidad) partes.push(`Entidad: ${item.entidad}`);
    if (item.descripcion) partes.push(item.descripcion);
    if (item.precioBasePorNoche !== undefined) partes.push(`Base \u20a1${item.precioBasePorNoche} por noche, hasta ${item.capacidadMaximaAdultos} adultos y ${item.capacidadMaximaNinos} niños`);
    if (item.porcentaje !== undefined) partes.push(`${item.porcentaje}%`);
    if (item.tipoValor) partes.push(item.tipoValor === 'Porcentaje' ? `${item.valor}%` : `$${item.valor}`);
    if (item.tipoTemporada) partes.push(`${item.tipoTemporada}: ${item.fechaInicio} a ${item.fechaFin} (${item.porcentajeAjuste}%)`);
    if (item.categoria) partes.push(`${item.edadMinima}-${item.edadMaxima} años, tarifa ${item.porcentajeTarifa}%`);
    if (item.capacidadPersonas !== undefined) partes.push(`${item.capacidadPersonas} persona(s)`);
    if (item.longitudMinima !== undefined) partes.push(`Longitud ${item.longitudMinima}-${item.longitudMaxima}`);
    if (item.porcentajeDescuentoDefault !== undefined) partes.push(`Descuento ${item.porcentajeDescuentoDefault}%`);
    return partes.length ? partes.join(' · ') : 'Sin detalle';
  }


  async ngOnInit(): Promise<void> {
    await this.seleccionar('tipos-habitacion');
  }

  async seleccionar(key: string): Promise<void> {
    this.selectedTab.set(key);
    this.cargando.set(true);
    try {
      const loaders: Record<string, () => Promise<any>> = {
        'tipos-habitacion': () => this.catalogosService.listarTiposHabitacion(),
        'tipos-cliente': () => this.catalogosService.listarTiposCliente(),
        'estados': () => this.catalogosService.listarEstados(),
        'temporadas': () => this.catalogosService.listarTemporadas(),
        'impuestos': () => this.catalogosService.listarImpuestos(),
        'descuentos': () => this.catalogosService.listarDescuentos(),
        'amenidades': () => this.catalogosService.listarAmenidades(),
        'tipos-cama': () => this.catalogosService.listarTiposCama(),
        'tipos-documento': () => this.catalogosService.listarTiposDocumento(),
        'politicas-edad': () => this.catalogosService.listarPoliticasEdad()
      };
      const res = await loaders[key]?.();
      if (res?.exito) {
        // alerta de carga silenciada
      }
      this.items.set(Array.isArray(res?.datos) ? res.datos : []);
    } catch {
      this.items.set([]);
    } finally {
      this.cargando.set(false);
    }
  }
}
