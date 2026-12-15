import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, DatePipe, DecimalPipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { OperacionesService } from '../../services/operaciones/operaciones.service';
import { ReservacionesService } from '../../services/reservaciones/reservaciones.service';

@Component({
  selector: 'app-operaciones',
  standalone: true,
  imports: [CommonModule, DatePipe, DecimalPipe, ReactiveFormsModule],
  template: `
    <div class="page-box">
      <div class="header-row">
        <h2>Estad\u00edas y Pagos</h2>
        <div class="top-actions">
          <button type="button" class="btn-sec" (click)="recargarTodo()">Actualizar</button>
          <button type="button" class="btn-ok" (click)="abrirPago()">+ Registrar Pago</button>
          <button type="button" class="btn-primary" (click)="abrirEntrada()">+ Registrar Entrada</button>
        </div>
      </div>

      @if (mensaje()) {
        <div [class]="esError() ? 'alert-err' : 'alert-ok'">
          <span>{{ mensaje() }}</span>
          <button type="button" class="alert-close" (click)="mensaje.set('')">\u00d7</button>
        </div>
      }

      @if (vistaActiva() === 'pago') {
        <form [formGroup]="pagoForm" (ngSubmit)="registrarPago()" class="form-card">
          <h3>Registrar Pago @if (codigoPago()) { <span class="tag">{{ codigoPago() }}</span> }</h3>
          <div class="grid-form">
            <div class="form-field">
              <label>Reservaci\u00f3n *</label>
              <select formControlName="reservacionId" (change)="alCambiarReservacion()">
                <option [ngValue]="null" disabled hidden>Seleccione reservaci\u00f3n...</option>
                @for (r of reservacionesPagables(); track r.id) {
                  <option [ngValue]="r.id">
                    {{ r.codigo || ('#' + r.id) }} - {{ r.cliente || r.clienteNombre }} (Hab. {{ r.habitaciones?.join(', ') || '-' }} | {{ r.estado }})
                  </option>
                }
              </select>
            </div>
            <div class="form-field"><label>Monto a pagar (\u20a1) *</label><input type="number" step="0.01" formControlName="monto" /></div>
            <div class="form-field"><label>M\u00e9todo de Pago *</label>
              <select formControlName="metodoPago">
                <option value="Efectivo">Efectivo</option>
                <option value="Tarjeta">Tarjeta</option>
                <option value="Transferencia">Transferencia</option>
              </select>
            </div>
            @if (pagoForm.controls.metodoPago.value === 'Tarjeta') {
              <div class="form-field"><label>\u00daltimos 4 d\u00edgitos</label><input formControlName="ultimosCuatro" maxlength="4" placeholder="4242" /></div>
            }
            <div class="form-field"><label>Referencia</label><input formControlName="referencia" placeholder="Comprobante / autorizaci\u00f3n" /></div>
          </div>
          <div class="actions">
            <button type="submit" class="btn-ok" [disabled]="pagoForm.invalid || procesando()">Guardar Pago</button>
            <button type="button" class="btn-sec" (click)="cerrarPago()">Cerrar</button>
          </div>
          @if (saldoPendiente() > 0) {
            <div class="alert-err">Saldo pendiente: \u20a1{{ saldoPendiente() | number:'1.2-2' }}</div>
          }
        </form>
      }

      @if (vistaActiva() === 'entrada') {
        <form [formGroup]="entradaForm" (ngSubmit)="registrarEntrada()" class="form-card">
          <h3>Registrar Entrada de Hu\u00e9sped</h3>
          <div class="grid-form">
            <div class="form-field">
              <label>Reservaci\u00f3n Confirmada *</label>
              <select formControlName="reservacionId">
                <option [ngValue]="null" disabled hidden>Seleccione reservaci\u00f3n confirmada...</option>
                @for (r of reservacionesConfirmadas(); track r.id) {
                  <option [ngValue]="r.id">
                    {{ r.codigo || ('#' + r.id) }} - {{ r.cliente || r.clienteNombre }} (Hab. {{ r.habitaciones?.join(', ') || '-' }})
                  </option>
                }
              </select>
            </div>
            <div class="form-field"><label>Observaciones</label><input formControlName="observaciones" /></div>
          </div>
          @if (reservacionesConfirmadas().length === 0) {
            <p class="hint-warn">No hay reservaciones confirmadas pendientes de ingreso. Primero registra el anticipo y confirma la reserva en Reservaciones.</p>
          }
          <div class="actions">
            <button type="submit" class="btn-primary" [disabled]="entradaForm.invalid || procesando()">Confirmar Entrada</button>
            <button type="button" class="btn-sec" (click)="vistaActiva.set('lista')">Cerrar</button>
          </div>
        </form>
      }

      @if (cuentaSalida(); as c) {
        <div class="form-card">
          <h3>Resumen de Salida: {{ c.codigoReservacion }} - {{ c.cliente }}</h3>
          <table class="data-table desglose">
            <tbody>
              <tr><td>Hospedaje</td><td class="num">\u20a1{{ c.hospedaje | number:'1.2-2' }}</td></tr>
              <tr><td>Restaurante (servicio a habitaci\u00f3n)</td><td class="num">\u20a1{{ c.consumosRestaurante | number:'1.2-2' }}</td></tr>
              @if (c.cargosAdicionales > 0) {
                <tr><td>Cargos adicionales</td><td class="num">\u20a1{{ c.cargosAdicionales | number:'1.2-2' }}</td></tr>
              }
              @if (c.lateCheckOutEstimado > 0) {
                <tr><td>Salida tard\u00eda (estimado)</td><td class="num">\u20a1{{ c.lateCheckOutEstimado | number:'1.2-2' }}</td></tr>
              }
              <tr><td>Total pagado</td><td class="num">- \u20a1{{ c.totalPagado | number:'1.2-2' }}</td></tr>
              <tr class="total"><td>Saldo pendiente</td><td class="num">\u20a1{{ saldoSalida() | number:'1.2-2' }}</td></tr>
            </tbody>
          </table>
          <div class="actions">
            @if (saldoSalida() > 0) {
              <button type="button" class="btn-ok" (click)="pagarSaldoSalida()">Registrar pago de \u20a1{{ saldoSalida() | number:'1.2-2' }}</button>
            } @else {
              <button type="button" class="btn-del" [disabled]="procesando()" (click)="ejecutarSalida()">Confirmar Salida y Facturar</button>
            }
            <button type="button" class="btn-sec" (click)="cuentaSalida.set(null)">Cerrar</button>
          </div>
        </div>
      }

      <h3>Estad\u00edas Activas en el Hotel</h3>
      <table class="data-table">
        <thead>
          <tr>
            <th>Reservaci\u00f3n</th>
            <th>Hu\u00e9sped</th>
            <th>Habitaci\u00f3n</th>
            <th>Fecha de Entrada</th>
            <th>Salida prevista</th>
            <th>Saldo pendiente</th>
            <th>Acciones</th>
          </tr>
        </thead>
        <tbody>
          @for (e of estadias(); track e.id) {
            <tr>
              <td>{{ e.codigoReservacion || ('#' + e.reservacionId) }}</td>
              <td>{{ e.cliente || 'Sin hu\u00e9sped' }}</td>
              <td>{{ e.habitaciones?.length ? e.habitaciones.join(', ') : 'Sin habitaci\u00f3n' }}</td>
              <td>{{ aFecha(e.checkInRealUtc) | date:'dd/MM/yyyy HH:mm' }}</td>
              <td>{{ e.fechaSalidaPrevista }}</td>
              <td [class.deuda]="(e.saldoPendiente ?? 0) > 0">\u20a1{{ (e.saldoPendiente ?? 0) | number:'1.2-2' }}</td>
              <td class="row-actions">
                <button type="button" class="btn-ok" (click)="abrirPagoParaReserva(e.reservacionId, e.codigoReservacion)">Pagar saldo</button>
                <button type="button" class="btn-del" (click)="iniciarSalida(e.reservacionId)">Finalizar Estad\u00eda</button>
              </td>
            </tr>
          } @empty {
            <tr><td colspan="7">No hay hu\u00e9spedes hospedados actualmente.</td></tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: [`
    .page-box { background: #fff; padding: 1.5rem; border-radius: 10px; box-shadow: 0 2px 8px rgba(0,0,0,0.06); }
    .header-row { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem; flex-wrap: wrap; gap: 0.5rem; }
    .top-actions, .actions, .row-actions { display: flex; gap: 0.5rem; flex-wrap: wrap; }
    .form-card { background: #f8fafc; padding: 1rem; border-radius: 8px; margin-bottom: 1rem; border: 1px solid #e2e8f0; }
    .grid-form { display: grid; grid-template-columns: repeat(auto-fit, minmax(210px, 1fr)); gap: 0.75rem; margin-bottom: 0.75rem; }
    input, select { padding: 0.5rem 0.75rem; border: 1px solid #cbd5e1; border-radius: 6px; background: #fff; }
    .form-field { display: flex; flex-direction: column; gap: 0.25rem; }
    .form-field label { font-size: 0.85rem; font-weight: 600; color: #374151; }
    .hint-warn { color: #92400e; background: #fef3c7; border: 1px solid #fcd34d; padding: 0.55rem 0.8rem; border-radius: 6px; font-size: 0.85rem; margin-bottom: 0.75rem; }
    .btn-primary { background: #2563eb; color: #fff; border: none; padding: 0.55rem 1rem; border-radius: 6px; cursor: pointer; }
    .btn-ok { background: #16a34a; color: #fff; border: none; padding: 0.55rem 1rem; border-radius: 6px; cursor: pointer; }
    .btn-sec { background: #64748b; color: #fff; border: none; padding: 0.55rem 1rem; border-radius: 6px; cursor: pointer; }
    .btn-del { background: #dc2626; color: #fff; border: none; padding: 0.55rem 1rem; border-radius: 6px; cursor: pointer; }
    button:disabled { opacity: 0.6; cursor: not-allowed; }
    .data-table { width: 100%; border-collapse: collapse; margin-top: 0.5rem; }
    .data-table th, .data-table td { padding: 0.75rem; border-bottom: 1px solid #e2e8f0; text-align: left; }
    .desglose { max-width: 440px; }
    .num { text-align: right !important; }
    tr.total td { font-weight: 700; border-top: 2px solid #334155; }
    .deuda { color: #b91c1c; font-weight: 700; }
    .tag { background: #e0f2fe; color: #0369a1; padding: 0.15rem 0.5rem; border-radius: 999px; font-size: 0.8rem; margin-left: 0.5rem; }
    .alert-ok, .alert-err { display: flex; justify-content: space-between; align-items: center; padding: 0.75rem 1rem; border-radius: 6px; margin-bottom: 1rem; font-weight: 600; }
    .alert-ok { background: #dcfce7; color: #166534; }
    .alert-err { background: #fee2e2; color: #991b1b; }
    .alert-close { background: transparent; border: none; font-size: 1.2rem; cursor: pointer; color: inherit; }
  `]
})
export class OperacionesComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly operacionesService = inject(OperacionesService);
  private readonly reservacionesService = inject(ReservacionesService);

  readonly estadias = signal<any[]>([]);
  readonly reservacionesPagables = signal<any[]>([]);
  readonly reservacionesConfirmadas = signal<any[]>([]);
  readonly vistaActiva = signal<'lista' | 'entrada' | 'pago'>('lista');
  readonly mensaje = signal('');
  readonly esError = signal(false);
  readonly saldoPendiente = signal(0);
  readonly codigoPago = signal('');
  readonly procesando = signal(false);
  readonly cuentaSalida = signal<any | null>(null);
  private volverASalida: number | null = null;

  readonly entradaForm = this.fb.group({
    reservacionId: [null as number | null, Validators.required],
    observaciones: ['Identidad verificada en recepci\u00f3n']
  });

  readonly pagoForm = this.fb.group({
    reservacionId: [null as number | null, Validators.required],
    monto: [null as number | null, [Validators.required, Validators.min(0.01)]],
    metodoPago: ['Efectivo', Validators.required],
    ultimosCuatro: [''],
    referencia: ['']
  });

  async ngOnInit(): Promise<void> {
    await this.recargarTodo();
  }

  async recargarTodo(): Promise<void> {
    await Promise.all([this.cargarActivas(), this.cargarReservacionesListas()]);
  }

  aFecha(valor?: string | null): Date | null {
    if (!valor) return null;
    const conZona = /(Z|[+-]\d{2}:?\d{2})$/i.test(valor) ? valor : valor + 'Z';
    const fecha = new Date(conZona);
    return isNaN(fecha.getTime()) ? null : fecha;
  }

  saldoSalida(): number {
    const c = this.cuentaSalida();
    return c ? Math.max(0, Number(c.saldoParaCheckOut ?? c.saldo ?? 0)) : 0;
  }

  async cargarActivas(): Promise<void> {
    try {
      const res = await this.operacionesService.listarActivas();
      const datos = res?.datos as any;
      this.estadias.set(Array.isArray(datos) ? datos : (datos?.items ?? []));
    } catch (err: any) {
      this.mostrar(err?.error?.mensaje || 'No se pudieron cargar las estad\u00edas activas', true);
      this.estadias.set([]);
    }
  }

  async cargarReservacionesListas(): Promise<void> {
    try {
      const res = await this.reservacionesService.listarPaginado({ pagina: 1, tamanoPagina: 100 });
      const datos = res?.datos as any;
      const todas: any[] = Array.isArray(datos) ? datos : (datos?.items ?? []);
      this.reservacionesPagables.set(
        todas.filter(r => !['Cancelada', 'Completada'].includes(r.estadoCodigo))
      );
      this.reservacionesConfirmadas.set(
        todas.filter(r => r.estadoCodigo === 'Confirmada')
      );
    } catch {
      this.reservacionesPagables.set([]);
      this.reservacionesConfirmadas.set([]);
    }
  }

  async abrirPago(): Promise<void> {
    this.cuentaSalida.set(null);
    this.saldoPendiente.set(0);
    this.codigoPago.set('');
    await this.cargarReservacionesListas();
    const primera = this.reservacionesPagables()[0];
    this.pagoForm.reset({
      reservacionId: primera ? Number(primera.id) : null,
      monto: null,
      metodoPago: 'Efectivo',
      ultimosCuatro: '',
      referencia: ''
    });
    this.vistaActiva.set('pago');
    if (primera) {
      await this.cargarSaldo(Number(primera.id), true);
    }
  }

  async abrirEntrada(): Promise<void> {
    this.cuentaSalida.set(null);
    await this.cargarReservacionesListas();
    const primera = this.reservacionesConfirmadas()[0];
    this.entradaForm.reset({
      reservacionId: primera ? Number(primera.id) : null,
      observaciones: 'Identidad verificada en recepci\u00f3n'
    });
    this.vistaActiva.set('entrada');
  }

  cerrarPago(): void {
    this.vistaActiva.set('lista');
    this.pagoForm.reset({ reservacionId: null, monto: null, metodoPago: 'Efectivo', ultimosCuatro: '', referencia: '' });
    this.saldoPendiente.set(0);
    this.codigoPago.set('');
  }

  async abrirPagoParaReserva(reservacionId: number, codigo?: string): Promise<void> {
    this.cuentaSalida.set(null);
    await this.cargarReservacionesListas();
    this.pagoForm.patchValue({ reservacionId: Number(reservacionId) });
    this.codigoPago.set(codigo ?? '');
    await this.cargarSaldo(reservacionId, true);
    this.vistaActiva.set('pago');
  }

  async alCambiarReservacion(): Promise<void> {
    const id = Number(this.pagoForm.getRawValue().reservacionId);
    if (id > 0) await this.cargarSaldo(id, true);
  }

  async cargarSaldo(reservacionId: number, precargar = false): Promise<void> {
    try {
      const res = await this.operacionesService.estadoCuenta(reservacionId);
      const cuenta = res?.datos as any;
      const saldo = Math.max(0, Number(cuenta?.saldoParaCheckOut ?? cuenta?.saldo ?? 0));
      this.saldoPendiente.set(saldo);
      if (cuenta?.codigoReservacion) this.codigoPago.set(cuenta.codigoReservacion);
      if (precargar && saldo > 0) this.pagoForm.patchValue({ monto: Number(saldo.toFixed(2)) });
    } catch {
      this.saldoPendiente.set(0);
    }
  }

  async registrarPago(): Promise<void> {
    if (this.pagoForm.invalid || this.procesando()) return;
    const v = this.pagoForm.getRawValue();
    const id = Number(v.reservacionId);
    this.procesando.set(true);
    try {
      await this.operacionesService.registrarPago({
        reservacionId: id,
        monto: Number(v.monto),
        metodoPago: v.metodoPago,
        ultimosCuatro: v.metodoPago === 'Tarjeta' ? (v.ultimosCuatro || undefined) : undefined,
        referencia: v.referencia || undefined
      });
      await this.cargarSaldo(id);
      await this.recargarTodo();

      const veniaDeSalida = this.volverASalida === id;
      this.volverASalida = null;
      if (veniaDeSalida) {
        this.cerrarPago();
        await this.iniciarSalida(id);
        this.mostrar('Pago registrado. Ya puedes confirmar la salida del hu\u00e9sped.', false);
        return;
      }

      if (this.saldoPendiente() > 0) {
        this.pagoForm.patchValue({ monto: Number(this.saldoPendiente().toFixed(2)) });
        this.mostrar(`Pago registrado. Queda un saldo pendiente de \u20a1${this.saldoPendiente().toFixed(2)}.`, false);
        return;
      }
      this.cerrarPago();
      this.mostrar('Pago registrado correctamente. La cuenta est\u00e1 al d\u00eda.', false);
    } catch (err: any) {
      this.mostrar(this.textoError(err, 'No se pudo registrar el pago'), true);
    } finally {
      this.procesando.set(false);
    }
  }

  async registrarEntrada(): Promise<void> {
    if (this.entradaForm.invalid || this.procesando()) return;
    const v = this.entradaForm.getRawValue();
    this.procesando.set(true);
    try {
      const res = await this.operacionesService.checkIn({
        reservacionId: Number(v.reservacionId),
        identidadVerificada: true,
        observaciones: v.observaciones || ''
      });
      this.vistaActiva.set('lista');
      this.mostrar(res?.mensaje || 'Entrada del hu\u00e9sped registrada correctamente.', false);
      await this.recargarTodo();
    } catch (err: any) {
      this.mostrar(this.textoError(err, 'No se pudo registrar la entrada'), true);
    } finally {
      this.procesando.set(false);
    }
  }

  async iniciarSalida(reservacionId: number): Promise<void> {
    try {
      const res = await this.operacionesService.estadoCuenta(reservacionId);
      this.vistaActiva.set('lista');
      this.cuentaSalida.set({ ...(res?.datos as any), reservacionId });
      this.mensaje.set('');
    } catch (err: any) {
      this.mostrar(this.textoError(err, 'No se pudo verificar la cuenta de la reservaci\u00f3n'), true);
    }
  }

  pagarSaldoSalida(): void {
    const c = this.cuentaSalida();
    if (!c) return;
    const id = Number(c.reservacionId);
    this.volverASalida = id;
    this.pagoForm.patchValue({ reservacionId: id, monto: Number(this.saldoSalida().toFixed(2)) });
    this.codigoPago.set(c.codigoReservacion || '');
    this.saldoPendiente.set(this.saldoSalida());
    this.cuentaSalida.set(null);
    this.vistaActiva.set('pago');
  }

  async ejecutarSalida(): Promise<void> {
    const c = this.cuentaSalida();
    if (!c || this.procesando()) return;
    this.procesando.set(true);
    try {
      const res = await this.operacionesService.checkOut({ reservacionId: Number(c.reservacionId), cobrarLateCheckOut: true });
      this.cuentaSalida.set(null);
      this.mostrar(res?.mensaje || 'Salida completada y factura generada correctamente.', false);
      await this.recargarTodo();
    } catch (err: any) {
      this.mostrar(this.textoError(err, 'No se pudo finalizar la estad\u00eda'), true);
    } finally {
      this.procesando.set(false);
    }
  }

  private textoError(err: any, porDefecto: string): string {
    const errores = err?.error?.errores;
    const detalle = Array.isArray(errores) && errores.length ? ' (' + errores.join(' | ') + ')' : '';
    return (err?.error?.mensaje || porDefecto) + detalle;
  }

  private mostrar(texto: string, error: boolean): void {
    this.esError.set(error);
    this.mensaje.set(texto);
  }
}