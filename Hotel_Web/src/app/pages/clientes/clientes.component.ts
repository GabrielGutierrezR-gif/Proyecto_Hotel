import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ClientesService } from '../../services/clientes/clientes.service';
import { CatalogosService } from '../../services/catalogos/catalogos.service';

@Component({
  selector: 'app-clientes',
  standalone: true,
  imports: [CommonModule, FormsModule, ReactiveFormsModule],
  template: `
    <div class="page-box">
      <div class="header-row">
        <h2>Gesti\u00f3n de Clientes</h2>
        <button type="button" class="btn-primary" (click)="abrirNuevo()">+ Nuevo Cliente</button>
      </div>

      <div class="filters">
        <input
          type="text"
          placeholder="Buscar por nombre, correo, identificaci\u00f3n, tel\u00e9fono o tipo..."
          [(ngModel)]="filtroBuscar"
          (ngModelChange)="cargarClientes()" />
      </div>

      @if (mensajeExito()) {
        <div class="alert-success">{{ mensajeExito() }}</div>
      }

      @if (errorMensaje()) {
        <div class="alert-error">{{ errorMensaje() }}</div>
      }

      @if (mostrarFormulario()) {
        <form [formGroup]="clienteForm" (ngSubmit)="guardar()" class="form-card">
          <h3>{{ editandoId() ? 'Editar Cliente' : 'Nuevo Cliente' }}</h3>
          <div class="grid-form">
            <div class="form-field">
              <label>Tipo de documento</label>
              <select formControlName="tipoDocumentoId">
                <option [ngValue]="null">Seleccione (opcional)</option>
                @for (td of tiposDocumento(); track td.id) {
                  <option [ngValue]="td.id">{{ td.nombre }}</option>
                }
              </select>
            </div>
            <div class="form-field">
              <label>N\u00famero de identificaci\u00f3n *</label>
              <input formControlName="numeroDocumento" placeholder="Ej. 112340567" />
            </div>
            <div class="form-field">
              <label>Tipo de cliente</label>
              <select formControlName="tipoClienteId">
                <option [ngValue]="null">Seleccione (opcional)</option>
                @for (tc of tiposCliente(); track tc.id) {
                  <option [ngValue]="tc.id">{{ tc.nombre }}</option>
                }
              </select>
            </div>
            <div class="form-field">
              <label>Nombres *</label>
              <input formControlName="nombres" placeholder="Ej. Ana" />
            </div>
            <div class="form-field">
              <label>Apellidos *</label>
              <input formControlName="apellidos" placeholder="Ej. Mora Sol\u00eds" />
            </div>
            <div class="form-field">
              <label>Correo electr\u00f3nico *</label>
              <input formControlName="email" placeholder="correo@ejemplo.com" />
            </div>
            <div class="form-field">
              <label>Tel\u00e9fono</label>
              <input formControlName="telefono" placeholder="8888-8888" />
            </div>
            <div class="form-field">
              <label>Fecha de nacimiento</label>
              <input type="date" formControlName="fechaNacimiento" />
            </div>
            <div class="form-field">
              <label>Nacionalidad</label>
              <input formControlName="nacionalidad" placeholder="Ej. Costarricense" />
            </div>
          </div>
          <div class="actions">
            <button type="submit" class="btn-primary" [disabled]="guardando()">
              {{ guardando() ? 'Guardando...' : 'Guardar' }}
            </button>
            <button type="button" class="btn-secondary" (click)="cancelar()">Cancelar</button>
          </div>
        </form>
      }

      <table class="data-table">
        <thead>
          <tr>
            <th>Nombre</th>
            <th>Identificaci\u00f3n</th>
            <th>Tipo</th>
            <th>Correo</th>
            <th>Tel\u00e9fono</th>
            <th>Acciones</th>
          </tr>
        </thead>
        <tbody>
          @for (c of clientes(); track c.id) {
            <tr>
              <td>{{ c.nombreCompleto || (c.nombres + ' ' + c.apellidos) }}</td>
              <td>{{ c.numeroDocumento || c.identificacion || '-' }}</td>
              <td><span class="badge">{{ obtenerNombreTipoCliente(c) }}</span></td>
              <td>{{ c.email }}</td>
              <td>{{ c.telefono || '-' }}</td>
              <td>
                <button type="button" class="btn-sm" (click)="editar(c)">Editar</button>
                <button type="button" class="btn-del" (click)="eliminar(c.id)">Eliminar</button>
              </td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: [`
    .page-box { background: #fff; padding: 1.5rem; border-radius: 12px; }
    .header-row { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem; }
    .filters { margin-bottom: 1rem; }
    .filters input { width: 100%; max-width: 460px; padding: 0.6rem; border: 1px solid #cbd5e1; border-radius: 8px; }
    .alert-success { background: #dcfce7; color: #166534; padding: 0.75rem 1rem; border-radius: 8px; margin-bottom: 1rem; font-size: 0.9rem; }
    .alert-error { background: #fee2e2; color: #b91c1c; padding: 0.75rem 1rem; border-radius: 8px; margin-bottom: 1rem; font-size: 0.9rem; }
    .form-card { background: #f8fafc; padding: 1.25rem; border-radius: 10px; margin-bottom: 1.25rem; border: 1px solid #e2e8f0; }
    .grid-form { display: grid; grid-template-columns: repeat(auto-fit, minmax(210px, 1fr)); gap: 0.75rem; margin-bottom: 1rem; }
    .form-field { display: flex; flex-direction: column; gap: 0.25rem; }
    .form-field label { font-size: 0.85rem; font-weight: 600; color: #374151; }
    .grid-form input, .grid-form select { padding: 0.6rem; border: 1px solid #cbd5e1; border-radius: 8px; background: #fff; }
    .actions { display: flex; gap: 0.5rem; }
    .btn-primary { background: #2563eb; color: #fff; border: none; padding: 0.6rem 1rem; border-radius: 8px; cursor: pointer; }
    .btn-primary:disabled { opacity: 0.6; cursor: not-allowed; }
    .btn-secondary { background: #64748b; color: #fff; border: none; padding: 0.6rem 1rem; border-radius: 8px; cursor: pointer; }
    .btn-sm { margin-right: 0.4rem; padding: 0.35rem 0.7rem; border-radius: 6px; border: 1px solid #cbd5e1; background: #fff; cursor: pointer; }
    .btn-del { background: #dc2626; color: #fff; border: none; padding: 0.35rem 0.7rem; border-radius: 6px; cursor: pointer; }
    .badge { background: #e0f2fe; color: #0369a1; padding: 0.22rem 0.6rem; border-radius: 999px; font-size: 0.8rem; font-weight: 600; }
    .data-table { width: 100%; border-collapse: collapse; }
    .data-table th, .data-table td { padding: 0.75rem; border-bottom: 1px solid #e2e8f0; text-align: left; }
  `]
})
export class ClientesComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly clientesService = inject(ClientesService);
  private readonly catalogosService = inject(CatalogosService);

  readonly clientes = signal<any[]>([]);
  readonly tiposDocumento = signal<any[]>([]);
  readonly tiposCliente = signal<any[]>([]);
  readonly mostrarFormulario = signal(false);
  readonly editandoId = signal<number | null>(null);
  readonly guardando = signal(false);
  readonly mensajeExito = signal('');
  readonly errorMensaje = signal('');
  filtroBuscar = '';

  readonly clienteForm = this.fb.nonNullable.group({
    tipoDocumentoId: [null as number | null],
    numeroDocumento: ['', Validators.required],
    tipoClienteId: [null as number | null],
    nombres: ['', Validators.required],
    apellidos: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    telefono: [''],
    fechaNacimiento: ['1995-01-01'],
    nacionalidad: ['Costarricense']
  });

  async ngOnInit(): Promise<void> {
    await this.cargarCatalogos();
    await this.cargarClientes();
  }

  async cargarCatalogos(): Promise<void> {
    try {
      const [resDoc, resCli] = await Promise.all([
        this.catalogosService.listarTiposDocumento(),
        this.catalogosService.listarTiposCliente()
      ]);
      this.tiposDocumento.set(Array.isArray(resDoc?.datos) ? resDoc.datos : []);
      this.tiposCliente.set(Array.isArray(resCli?.datos) ? resCli.datos : []);
    } catch {
      this.tiposDocumento.set([]);
      this.tiposCliente.set([]);
    }
  }

  obtenerNombreTipoCliente(c: any): string {
    if (c.tipoCliente) return c.tipoCliente;
    if (c.tipoClienteNombre) return c.tipoClienteNombre;
    if (c.tipoClienteId != null) {
      const found = this.tiposCliente().find(t => Number(t.id) === Number(c.tipoClienteId));
      if (found) return found.nombre;
    }
    return 'Regular';
  }

  async cargarClientes(): Promise<void> {
    try {
      const res = await this.clientesService.listarPaginado({
        pagina: 1,
        tamanoPagina: 100
      });
      const datos = res?.datos as any;
      const lista: any[] = Array.isArray(datos) ? datos : (datos?.items ?? []);
      const termino = this.filtroBuscar.trim().toLowerCase();

      if (!termino) {
        this.clientes.set(lista);
        return;
      }

      const terminoSinGuiones = termino.replace(/[\s-]/g, '');
      this.clientes.set(
        lista.filter((c) => {
          const nombre = (c.nombreCompleto || `${c.nombres ?? ''} ${c.apellidos ?? ''}`).toLowerCase();
          const doc = (c.numeroDocumento || c.identificacion || '').toLowerCase();
          const tipo = this.obtenerNombreTipoCliente(c).toLowerCase();
          const correo = (c.email || '').toLowerCase();
          const tel = (c.telefono || '').toLowerCase();
          const telSinGuiones = tel.replace(/[\s-]/g, '');

          return (
            nombre.includes(termino) ||
            doc.includes(termino) ||
            tipo.includes(termino) ||
            correo.includes(termino) ||
            tel.includes(termino) ||
            (terminoSinGuiones.length > 0 && telSinGuiones.includes(terminoSinGuiones))
          );
        })
      );
    } catch {
      this.clientes.set([]);
    }
  }

  abrirNuevo(): void {
    this.errorMensaje.set('');
    this.mensajeExito.set('');
    this.editandoId.set(null);
    this.clienteForm.reset({
      tipoDocumentoId: null,
      numeroDocumento: '',
      tipoClienteId: null,
      nombres: '',
      apellidos: '',
      email: '',
      telefono: '',
      fechaNacimiento: '1995-01-01',
      nacionalidad: 'Costarricense'
    });
    this.mostrarFormulario.set(true);
  }

  editar(c: any): void {
    this.errorMensaje.set('');
    this.mensajeExito.set('');
    this.editandoId.set(c.id);
    const partes = (c.nombreCompleto || '').trim().split(/\s+/);
    const nombres = c.nombres || partes[0] || '';
    const apellidos = c.apellidos || partes.slice(1).join(' ') || '';

    this.clienteForm.patchValue({
      tipoDocumentoId: c.tipoDocumentoId != null ? Number(c.tipoDocumentoId) : null,
      numeroDocumento: c.numeroDocumento || c.identificacion || '',
      tipoClienteId: c.tipoClienteId != null ? Number(c.tipoClienteId) : null,
      nombres,
      apellidos,
      email: c.email || '',
      telefono: c.telefono || '',
      fechaNacimiento: c.fechaNacimiento ? String(c.fechaNacimiento).slice(0, 10) : '1995-01-01',
      nacionalidad: c.nacionalidad || 'Costarricense'
    });
    this.mostrarFormulario.set(true);
  }

  cancelar(): void {
    this.errorMensaje.set('');
    this.mostrarFormulario.set(false);
    this.editandoId.set(null);
  }

  async guardar(): Promise<void> {
    if (this.clienteForm.invalid) {
      this.clienteForm.markAllAsTouched();
      this.errorMensaje.set('Completa los campos obligatorios: Identificaci\u00f3n, Nombres, Apellidos y Correo v\u00e1lido.');
      return;
    }

    this.errorMensaje.set('');
    this.guardando.set(true);
    const val = this.clienteForm.getRawValue();
    const regular = this.tiposCliente().find(t => (t.nombre || '').toLowerCase().includes('regular'));
    const payload = {
      tipoDocumentoId: val.tipoDocumentoId || this.tiposDocumento()[0]?.id || 1,
      numeroDocumento: val.numeroDocumento.trim(),
      tipoClienteId: val.tipoClienteId || regular?.id || this.tiposCliente()[0]?.id || 1,
      nombres: val.nombres.trim(),
      apellidos: val.apellidos.trim(),
      email: val.email.trim(),
      telefono: val.telefono?.trim() || null,
      fechaNacimiento: val.fechaNacimiento || '1995-01-01',
      nacionalidad: val.nacionalidad?.trim() || null
    };

    try {
      const id = this.editandoId();
      const res = id
        ? await this.clientesService.actualizar(id, payload)
        : await this.clientesService.crear(payload);

      if (res && res.exito === false) {
        this.errorMensaje.set(res.mensaje || 'No se pudo guardar el cliente.');
        return;
      }

      this.mostrarFormulario.set(false);
      this.editandoId.set(null);
      this.mensajeExito.set(id ? 'Cliente actualizado correctamente.' : 'Cliente registrado correctamente.');
      setTimeout(() => this.mensajeExito.set(''), 4000);
      await this.cargarClientes();
    } catch (err: any) {
      this.errorMensaje.set(err?.error?.mensaje || 'Error al guardar el cliente en el servidor.');
    } finally {
      this.guardando.set(false);
    }
  }

  async eliminar(id: number): Promise<void> {
    if (!confirm('\u00bfDeseas eliminar este cliente?')) return;
    try {
      await this.clientesService.desactivar(id);
      this.mensajeExito.set('Cliente eliminado correctamente.');
      setTimeout(() => this.mensajeExito.set(''), 4000);
      await this.cargarClientes();
    } catch (err: any) {
      this.errorMensaje.set(err?.error?.mensaje || 'No se pudo eliminar el cliente.');
    }
  }
}