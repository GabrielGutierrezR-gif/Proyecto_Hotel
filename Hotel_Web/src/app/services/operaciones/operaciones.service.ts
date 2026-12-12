import { firstValueFrom } from 'rxjs';
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { Respuesta, Paginado } from '../../models/api.model';

@Injectable({ providedIn: 'root' })
export class OperacionesService {
  private apiUrl = environment.apiUrl;

  constructor(private http: HttpClient) { }

  // Estadias
  checkIn(request: any): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.post<Respuesta<any>>(this.apiUrl + '/Estadias/check-in', request));
  }

  checkOut(request: any): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.post<Respuesta<any>>(this.apiUrl + '/Estadias/check-out', request));
  }

  listarEstadias(filtro?: { estado?: string; clienteId?: number; desde?: string; hasta?: string }): Promise<Respuesta<any>> {
    let url = this.apiUrl + '/Estadias';
    const params: any[] = [];
    if (filtro) {
      if (filtro.estado) params.push(`estado=${filtro.estado}`);
      if (filtro.clienteId !== undefined) params.push(`clienteId=${filtro.clienteId}`);
      if (filtro.desde) params.push(`desde=${filtro.desde}`);
      if (filtro.hasta) params.push(`hasta=${filtro.hasta}`);
      if (params.length > 0) url += '?' + params.join('&');
    }
    return firstValueFrom(this.http.get<Respuesta<any>>(url));
  }

  // Pagos
  registrarPago(request: any): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.post<Respuesta<any>>(this.apiUrl + '/Pagos', request));
  }

  listarPagos(filtro?: { reservacionId?: number; desde?: string; hasta?: string }): Promise<Respuesta<any>> {
    let url = this.apiUrl + '/Pagos';
    const params: any[] = [];
    if (filtro) {
      if (filtro.reservacionId !== undefined) params.push(`reservacionId=${filtro.reservacionId}`);
      if (filtro.desde) params.push(`desde=${filtro.desde}`);
      if (filtro.hasta) params.push(`hasta=${filtro.hasta}`);
      if (params.length > 0) url += '?' + params.join('&');
    }
    return firstValueFrom(this.http.get<Respuesta<any>>(url));
  }

  // Pedidos paginados
  listarPedidosPaginado(filtro?: { codigoEstado?: string; modalidad?: string; desde?: string; hasta?: string; pagina?: number; tamanoPagina?: number }): Promise<Respuesta<Paginado<any>>> {
    let url = this.apiUrl + '/Pedidos';
    const params: any[] = [];
    if (filtro) {
      if (filtro.codigoEstado) params.push(`codigoEstado=${filtro.codigoEstado}`);
      if (filtro.modalidad) params.push(`modalidad=${filtro.modalidad}`);
      if (filtro.desde) params.push(`desde=${filtro.desde}`);
      if (filtro.hasta) params.push(`hasta=${filtro.hasta}`);
      if (filtro.pagina !== undefined) params.push(`pagina=${filtro.pagina}`);
      if (filtro.tamanoPagina !== undefined) params.push(`tamanoPagina=${filtro.tamanoPagina}`);
      if (params.length > 0) url += '?' + params.join('&');
    }
    return firstValueFrom(this.http.get<Respuesta<Paginado<any>>>(url));
  }

  // Reportes
  dashboard(): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.get<Respuesta<any>>(this.apiUrl + '/Reportes/dashboard'));
  }

  // AuditorÃ­a paginada en Usuarios
  listarAuditoria(filtro?: { usuarioId?: number; accion?: string; entidad?: string; desde?: string; hasta?: string; pagina?: number; tamanoPagina?: number }): Promise<Respuesta<Paginado<any>>> {
    let url = this.apiUrl + '/Usuarios/auditoria';
    const params: any[] = [];
    if (filtro) {
      if (filtro.usuarioId !== undefined) params.push(`usuarioId=${filtro.usuarioId}`);
      if (filtro.accion) params.push(`accion=${filtro.accion}`);
      if (filtro.entidad) params.push(`entidad=${filtro.entidad}`);
      if (filtro.desde) params.push(`desde=${filtro.desde}`);
      if (filtro.hasta) params.push(`hasta=${filtro.hasta}`);
      if (filtro.pagina !== undefined) params.push(`pagina=${filtro.pagina}`);
      if (filtro.tamanoPagina !== undefined) params.push(`tamanoPagina=${filtro.tamanoPagina}`);
      if (params.length > 0) url += '?' + params.join('&');
    }
    return firstValueFrom(this.http.get<Respuesta<Paginado<any>>>(url));
  }
}

