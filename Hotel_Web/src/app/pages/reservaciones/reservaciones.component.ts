import { Component, OnInit, inject, signal } from "@angular/core";
import { CommonModule } from "@angular/common";
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from "@angular/forms";
import { ReservacionesService } from "../../services/reservaciones/reservaciones.service";
import { ClientesService } from "../../services/clientes/clientes.service";
import { HabitacionesService } from "../../services/habitaciones/habitaciones.service";
import { CatalogosService } from "../../services/catalogos/catalogos.service";

@Component({
  selector: "app-reservaciones",
  standalone: true,
  imports: [CommonModule, FormsModule, ReactiveFormsModule],
  template: `
    <div class="page-box">
      <div class="header-row">
        <h2>Gesti\u00f3n de Reservaciones</h2>
        <button type="button" class="btn-primary" (click)="abrirNuevo()">+ Nueva Reservaci\u00f3n</button>
      </div>

      @if (mensaje()) {
        <div [class]="esError() ? 'alert-err' : 'alert-ok'">
          <div>
            <div>{{ mensaje() }}</div>
            @if (detallesError().length > 0) {
              <ul class="err-list">
                @for (det of detallesError(); track det) {
                  <li>{{ det }}</li>
                }
              </ul>
            }
          </div>
          <button type="button" class="alert-close" (click)="limpiarMensaje()">\u00d7</button>
        </div>
      }

      <div class="filters">
        <select [(ngModel)]="filtroEstado" (change)="cargarReservaciones()">
          <option value="">Todos los estados</option>
          <option value="PendientePago">Pendiente de Pago</option>
          <option value="Confirmada">Confirmada</option>
          <option value="EnCurso">En Curso</option>
          <option value="Completada">Completada</option>
          <option value="Cancelada">Cancelada</option>
        </select>
      </div>

      @if (mostrarFormulario()) {
        <form [formGroup]="reservacionForm" (ngSubmit)="guardar()" class="form-card">
          <h3>Nueva Reservaci\u00f3n</h3>
          <div class="grid-form">
            <div>
              <label>Cliente *</label>
              <select formControlName="clienteId" (change)="cotizarEnServidor()">
                <option [ngValue]="null" disabled hidden>Seleccione un cliente...</option>
                @for (c of clientes(); track c.id) {
                  <option [ngValue]="c.id">
                    {{ c.nombreCompleto || (c.nombres + ' ' + c.apellidos) }} ({{ obtenerTipoCliente(c) }})
                  </option>
                }
              </select>
            </div>
            <div>
              <label>Habitaci\u00f3n Disponible *</label>
              <select formControlName="habitacionId" (change)="cotizarEnServidor()">
                <option [ngValue]="null" disabled hidden>Seleccione habitaci\u00f3n...</option>
                @for (h of habitacionesDisponibles(); track h.id) {
                  <option [ngValue]="h.id">
                    Hab. {{ h.numero }} - {{ h.tipoHabitacion }} (\u20a1{{ (h.precioPorNoche ?? 0) | number:'1.0-0' }}/noche)
                  </option>
                }
              </select>
            </div>
            <div>
              <label>Fecha Entrada *</label>
              <input type="date" formControlName="fechaInicio" (change)="cotizarEnServidor()" />
            </div>
            <div>
              <label>Fecha Salida *</label>
              <input type="date" formControlName="fechaFin" (change)="cotizarEnServidor()" />
            </div>
          </div>

          @if (resumenCotizacion()) {
            <div [class]="cotizacionConAdvertencia() ? 'quote-warn' : 'quote-box'">
              {{ resumenCotizacion() }}
            </div>
          }

          <div class="actions">
            <button type="submit" class="btn-primary" [disabled]="guardando()">
              {{ guardando() ? 'Registrando...' : 'Registrar Reservaci\u00f3n' }}
            </button>
            <button type="button" class="btn-sec" (click)="mostrarFormulario.set(false)">Cancelar</button>
          </div>
        </form>
      }

      <table class="data-table">
        <thead>
          <tr>
            <th>C\u00f3digo / ID</th>
            <th>Cliente</th>
            <th>Habitaciones</th>
            <th>Entrada</th>
            <th>Salida</th>
            <th>Total</th>
            <th>Estado</th>
            <th>Acciones</th>
          </tr>
        </thead>
        <tbody>
          @for (r of reservaciones(); track r.id) {
            <tr>
              <td>{{ r.codigo || "#" + r.id }}</td>
              <td>{{ r.cliente || r.clienteNombre || r.clienteId }}</td>
              <td>{{ r.habitaciones?.join(", ") || "-" }}</td>
              <td>{{ r.fechaInicio || r.fechaEntrada }}</td>
              <td>{{ r.fechaFin || r.fechaSalida }}</td>
              <td>\u20a1{{ (r.total ?? 0) | number:'1.2-2' }}</td>
              <td><span class="badge">{{ r.estado || r.estadoCodigo || "Pendiente" }}</span></td>
              <td class="row-actions">
                @if (puedeConfirmar(r)) {
                  <button type="button" class="btn-ok" (click)="confirmar(r.id)">Confirmar</button>
                }
                @if (puedeCancelar(r)) {
                  <button type="button" class="btn-del" (click)="cancelar(r.id)">Cancelar</button>
                }
                @if (!puedeConfirmar(r) && !puedeCancelar(r)) {
                  <span class="muted">Sin acciones pendientes</span>
                }
              </td>
            </tr>
          } @empty {
            <tr><td colspan="8">No hay reservaciones registradas.</td></tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: [`
    .page-box { background: #fff; padding: 1.5rem; border-radius: 10px; box-shadow: 0 2px 8px rgba(0,0,0,0.06); }
    .header-row { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem; }
    .filters { margin-bottom: 1rem; }
    select, input { width: 100%; padding: 0.5rem 0.75rem; border: 1px solid #cbd5e1; border-radius: 6px; box-sizing: border-box; background: #fff; }
    .filters select { width: auto; }
    label { display: block; font-size: 0.82rem; color: #475569; margin-bottom: 0.25rem; font-weight: 600; }
    .form-card { background: #f8fafc; padding: 1rem; border-radius: 8px; margin-bottom: 1rem; border: 1px solid #e2e8f0; }
    .grid-form { display: grid; grid-template-columns: repeat(auto-fit, minmax(200px, 1fr)); gap: 0.75rem; margin-bottom: 0.75rem; }
    .quote-box { background: #eff6ff; border: 1px solid #bfdbfe; color: #1e40af; padding: 0.65rem 0.9rem; border-radius: 6px; margin-bottom: 0.75rem; font-size: 0.88rem; font-weight: 500; }
    .quote-warn { background: #fef3c7; border: 1px solid #fcd34d; color: #92400e; padding: 0.65rem 0.9rem; border-radius: 6px; margin-bottom: 0.75rem; font-size: 0.88rem; font-weight: 500; }
    .actions, .row-actions { display: flex; gap: 0.5rem; align-items: center; }
    .btn-primary { background: #2563eb; color: #fff; border: none; padding: 0.55rem 1rem; border-radius: 6px; cursor: pointer; }
    .btn-primary:disabled { opacity: 0.6; cursor: not-allowed; }
    .btn-sec { background: #64748b; color: #fff; border: none; padding: 0.55rem 1rem; border-radius: 6px; cursor: pointer; }
    .btn-ok { background: #16a34a; color: #fff; border: none; padding: 0.35rem 0.7rem; border-radius: 6px; cursor: pointer; }
    .btn-del { background: #dc2626; color: #fff; border: none; padding: 0.35rem 0.7rem; border-radius: 6px; cursor: pointer; }
    .muted { color: #94a3b8; font-size: 0.82rem; }
    .data-table { width: 100%; border-collapse: collapse; }
    .data-table th, .data-table td { padding: 0.75rem; border-bottom: 1px solid #e2e8f0; text-align: left; }
    .badge { background: #e0f2fe; color: #0369a1; padding: 0.25rem 0.6rem; border-radius: 999px; font-size: 0.8rem; font-weight: 600; }
    .alert-ok, .alert-err { display: flex; justify-content: space-between; align-items: flex-start; padding: 0.75rem 1rem; border-radius: 6px; margin-bottom: 1rem; font-weight: 600; }
    .alert-ok { background: #dcfce7; color: #166534; }
    .alert-err { background: #fee2e2; color: #991b1b; }
    .err-list { margin: 0.35rem 0 0; padding-left: 1.2rem; font-weight: 400; font-size: 0.88rem; }
    .alert-close { background: transparent; border: none; font-size: 1.2rem; cursor: pointer; color: inherit; }
  `]
})
export class ReservacionesComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly reservacionesService = inject(ReservacionesService);
  private readonly clientesService = inject(ClientesService);
  private readonly habitacionesService = inject(HabitacionesService);
  private readonly catalogosService = inject(CatalogosService);

  readonly reservaciones = signal<any[]>([]);
  readonly clientes = signal<any[]>([]);
  readonly habitacionesDisponibles = signal<any[]>([]);
  readonly tiposCliente = signal<any[]>([]);
  readonly mostrarFormulario = signal(false);
  readonly guardando = signal(false);
  readonly mensaje = signal("");
  readonly detallesError = signal<string[]>([]);
  readonly esError = signal(false);
  readonly resumenCotizacion = signal("");
  readonly cotizacionConAdvertencia = signal(false);
  filtroEstado = "";

  readonly reservacionForm = this.fb.group({
    clienteId: [null as number | null, Validators.required],
    habitacionId: [null as number | null, Validators.required],
    fechaInicio: ["", Validators.required],
    fechaFin: ["", Validators.required]
  });

  async ngOnInit(): Promise<void> {
    await Promise.all([
      this.cargarReservaciones(),
      this.cargarCatalogosYListas()
    ]);
  }

  limpiarMensaje(): void {
    this.mensaje.set("");
    this.detallesError.set([]);
  }

  async cargarCatalogosYListas(): Promise<void> {
    try {
      const [resCli, resHab, resTiposCli] = await Promise.all([
        this.clientesService.listarPaginado({ pagina: 1, tamanoPagina: 100 }),
        this.habitacionesService.listar({ codigoEstado: "Disponible" }),
        this.catalogosService.listarTiposCliente()
      ]);
      const datosCli = resCli?.datos as any;
      this.clientes.set(Array.isArray(datosCli) ? datosCli : (datosCli?.items ?? []));
      this.habitacionesDisponibles.set(Array.isArray(resHab?.datos) ? resHab.datos : []);
      this.tiposCliente.set(Array.isArray(resTiposCli?.datos) ? resTiposCli.datos : []);
    } catch {}
  }

  obtenerTipoCliente(c: any): string {
    if (c?.tipoCliente) return c.tipoCliente;
    if (c?.tipoClienteId != null) {
      const t = this.tiposCliente().find(x => Number(x.id) === Number(c.tipoClienteId));
      if (t) return t.nombre;
    }
    return "Regular";
  }

  async cotizarEnServidor(): Promise<void> {
    const val = this.reservacionForm.getRawValue();
    if (!val.clienteId || !val.habitacionId || !val.fechaInicio || !val.fechaFin) {
      this.resumenCotizacion.set("");
      return;
    }

    try {
      const res = await this.reservacionesService.cotizar({
        clienteId: Number(val.clienteId),
        fechaInicio: val.fechaInicio,
        fechaFin: val.fechaFin,
        titularSeHospeda: true,
        habitaciones: [{ habitacionId: Number(val.habitacionId), huespedes: [] }]
      });

      if (res?.exito && res.datos) {
        const c = res.datos;
        this.cotizacionConAdvertencia.set(false);
        const descTxt = Number(c.montoDescuento) > 0
          ? ` | Descuento ${c.tipoCliente}: -\u20a1${Number(c.montoDescuento).toLocaleString("es-CR")}`
          : "";
        this.resumenCotizacion.set(
          `Cotizaci\u00f3n oficial (${c.noches} noche(s)): Subtotal \u20a1${Number(c.subtotal).toLocaleString("es-CR")}${descTxt} + Impuestos \u20a1${Number(c.montoImpuestos).toLocaleString("es-CR")} \u2192 Total: \u20a1${Number(c.total).toLocaleString("es-CR")} (Anticipo requerido: \u20a1${Number(c.anticipoRequerido).toLocaleString("es-CR")})`
        );
      } else {
        this.cotizacionConAdvertencia.set(true);
        const errs = Array.isArray(res?.errores) && res.errores.length > 0 ? res.errores.join(" | ") : (res?.mensaje || "Revisa los datos.");
        this.resumenCotizacion.set(`Aviso de validaci\u00f3n: ${errs}`);
      }
    } catch (err: any) {
      this.cotizacionConAdvertencia.set(true);
      const errs = err?.error?.errores;
      this.resumenCotizacion.set(
        Array.isArray(errs) && errs.length > 0
          ? `Aviso de validaci\u00f3n: ${errs.join(" | ")}`
          : (err?.error?.mensaje || "No se pudo calcular la cotizaci\u00f3n.")
      );
    }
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
    this.limpiarMensaje();
    this.resumenCotizacion.set("");
    this.cotizacionConAdvertencia.set(false);
    const hoy = new Date().toISOString().slice(0, 10);
    const manana = new Date(Date.now() + 86400000).toISOString().slice(0, 10);
    this.reservacionForm.reset({
      clienteId: null,
      habitacionId: null,
      fechaInicio: hoy,
      fechaFin: manana
    });
    this.mostrarFormulario.set(true);
  }

  puedeConfirmar(r: any): boolean {
    const cod = (r.estadoCodigo || r.estado || "").toLowerCase();
    return cod.includes("pendiente");
  }

  puedeCancelar(r: any): boolean {
    const cod = (r.estadoCodigo || r.estado || "").toLowerCase();
    return !cod.includes("cancelada") && !cod.includes("completada") && !cod.includes("curso");
  }

  async guardar(): Promise<void> {
    if (this.reservacionForm.invalid) {
      this.reservacionForm.markAllAsTouched();
      this.esError.set(true);
      this.mensaje.set("Selecciona el cliente, la habitaci\u00f3n disponible y las fechas.");
      this.detallesError.set([]);
      return;
    }

    const val = this.reservacionForm.getRawValue();
    this.limpiarMensaje();
    this.guardando.set(true);
    try {
      const res = await this.reservacionesService.crear({
        clienteId: Number(val.clienteId),
        fechaInicio: val.fechaInicio,
        fechaFin: val.fechaFin,
        titularSeHospeda: true,
        habitaciones: [{ habitacionId: Number(val.habitacionId), huespedes: [] }]
      });
      if (res && res.exito === false) {
        this.esError.set(true);
        this.mensaje.set(res.mensaje || "No se pudo crear la reservaci\u00f3n.");
        this.detallesError.set(Array.isArray(res.errores) ? res.errores : []);
        return;
      }
      this.esError.set(false);
      this.mensaje.set(res?.mensaje || "Reservaci\u00f3n creada correctamente.");
      this.detallesError.set([]);
      this.mostrarFormulario.set(false);
      await Promise.all([this.cargarReservaciones(), this.cargarCatalogosYListas()]);
    } catch (err: any) {
      this.esError.set(true);
      this.mensaje.set(err?.error?.mensaje || "Error al crear la reservaci\u00f3n.");
      this.detallesError.set(Array.isArray(err?.error?.errores) ? err.error.errores : []);
    } finally {
      this.guardando.set(false);
    }
  }

  async confirmar(id: number): Promise<void> {
    this.limpiarMensaje();
    try {
      const res = await this.reservacionesService.confirmar(id, { motivo: "Confirmada desde panel web" });
      if (res && res.exito === false) {
        this.esError.set(true);
        this.mensaje.set(res.mensaje || "No se pudo confirmar la reservaci\u00f3n.");
        this.detallesError.set(Array.isArray(res.errores) ? res.errores : []);
        return;
      }
      this.esError.set(false);
      this.mensaje.set(res?.mensaje || "Reservaci\u00f3n confirmada correctamente.");
      await this.cargarReservaciones();
    } catch (err: any) {
      this.esError.set(true);
      this.mensaje.set(err?.error?.mensaje || "No se pudo confirmar la reservaci\u00f3n.");
      this.detallesError.set(Array.isArray(err?.error?.errores) ? err.error.errores : []);
    }
  }

  async cancelar(id: number): Promise<void> {
    this.limpiarMensaje();
    try {
      const res = await this.reservacionesService.cancelar(id, { motivo: "Cancelada desde panel web" });
      if (res && res.exito === false) {
        this.esError.set(true);
        this.mensaje.set(res.mensaje || "No se pudo cancelar la reservaci\u00f3n.");
        this.detallesError.set(Array.isArray(res.errores) ? res.errores : []);
        return;
      }
      this.esError.set(false);
      this.mensaje.set(res?.mensaje || "Reservaci\u00f3n cancelada.");
      await Promise.all([this.cargarReservaciones(), this.cargarCatalogosYListas()]);
    } catch (err: any) {
      this.esError.set(true);
      this.mensaje.set(err?.error?.mensaje || "No se pudo cancelar la reservaci\u00f3n.");
      this.detallesError.set(Array.isArray(err?.error?.errores) ? err.error.errores : []);
    }
  }
}