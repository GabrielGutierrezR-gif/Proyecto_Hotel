import { firstValueFrom } from 'rxjs';
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { Respuesta, Paginado } from '../../models/api.model';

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
    return firstValueFrom(this.http.get<Respuesta<Paginado<any>>>(url));
  }

  listarMias(usuarioId: number, ct?: string): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.get<Respuesta<any>>(this.apiUrl + '/Reservaciones/mias?usuarioId=' + usuarioId));
  }

  cotizar(request: any): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.post<Respuesta<any>>(this.apiUrl + '/Reservaciones/cotizar', request));
  }

  crear(request: any): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.post<Respuesta<any>>(this.apiUrl + '/Reservaciones', request));
  }

  obtener(id: number): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.get<Respuesta<any>>(this.apiUrl + '/Reservaciones/' + id));
  }

  actualizar(id: number, request: any): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.put<Respuesta<any>>(this.apiUrl + '/Reservaciones/' + id, request));
  }

  confirmar(id: number, request: any): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.patch<Respuesta<any>>(this.apiUrl + '/Reservaciones/' + id + '/confirmar', request));
  }

  cancelar(id: number, request: any): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.patch<Respuesta<any>>(this.apiUrl + '/Reservaciones/' + id + '/cancelar', request));
  }

  obtenerPorCodigo(codigo: string): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.get<Respuesta<any>>(this.apiUrl + '/Reservaciones/codigo/' + codigo));
  }
}

