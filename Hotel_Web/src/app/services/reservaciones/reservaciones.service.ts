import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../environments/environment';
import { Respuesta, Paginado } from '../models/api.model';

@Injectable({ providedIn: 'root' })
export class ReservacionesService {
  private apiUrl = environment.apiUrl;

  constructor(private http: HttpClient) { }

  listarPaginado(filtro?: { codigoEstado?: string; clienteId?: number; desde?: string; hasta?: string; pagina?: number; tamanoPagina?: number }): Promise<Respuesta<Paginado<any>>> {
    let url = this.apiUrl + '/Reservaciones';
    const params: any[] = [];
    if (filtro) {
      if (filtro.codigoEstado) params.push(`codigoEstado=${filtro.codigoEstado}`);
      if (filtro.clienteId !== undefined) params.push(`clienteId=${filtro.clienteId}`);
      if (filtro.desde) params.push(`desde=${filtro.desde}`);
      if (filtro.hasta) params.push(`hasta=${filtro.hasta}`);
      if (filtro.pagina !== undefined) params.push(`pagina=${filtro.pagina}`);
      if (filtro.tamanoPagina !== undefined) params.push(`tamanoPagina=${filtro.tamanoPagina}`);
      if (params.length > 0) url += '?' + params.join('&');
    }
    return this.http.get<Respuesta<Paginado<any>>>(url).toPromise();
  }

  listarMias(usuarioId: number, ct?: string): Promise<Respuesta<any>> {
    return this.http.get<Respuesta<any>>(this.apiUrl + '/Reservaciones/mias?usuarioId=' + usuarioId).toPromise();
  }

  cotizar(request: any): Promise<Respuesta<any>> {
    return this.http.post<Respuesta<any>>(this.apiUrl + '/Reservaciones/cotizar', request).toPromise();
  }

  crear(request: any): Promise<Respuesta<any>> {
    return this.http.post<Respuesta<any>>(this.apiUrl + '/Reservaciones', request).toPromise();
  }

  obtener(id: number): Promise<Respuesta<any>> {
    return this.http.get<Respuesta<any>>(this.apiUrl + '/Reservaciones/' + id).toPromise();
  }

  actualizar(id: number, request: any): Promise<Respuesta<any>> {
    return this.http.put<Respuesta<any>>(this.apiUrl + '/Reservaciones/' + id, request).toPromise();
  }

  confirmar(id: number, request: any): Promise<Respuesta<any>> {
    return this.http.patch<Respuesta<any>>(this.apiUrl + '/Reservaciones/' + id + '/confirmar', request).toPromise();
  }

  cancelar(id: number, request: any): Promise<Respuesta<any>> {
    return this.http.patch<Respuesta<any>>(this.apiUrl + '/Reservaciones/' + id + '/cancelar', request).toPromise();
  }

  obtenerPorCodigo(codigo: string): Promise<Respuesta<any>> {
    return this.http.get<Respuesta<any>>(this.apiUrl + '/Reservaciones/codigo/' + codigo).toPromise();
  }
}