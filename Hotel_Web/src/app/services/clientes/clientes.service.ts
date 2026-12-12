import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../environments/environment';
import { Respuesta, Paginado } from '../models/api.model';

@Injectable({ providedIn: 'root' })
export class ClientesService {
  private apiUrl = environment.apiUrl;

  constructor(private http: HttpClient) { }

  listarPaginado(filtro?: { buscar?: string; tipoClienteId?: number; soloActivos?: boolean; pagina?: number; tamanoPagina?: number }): Promise<Respuesta<Paginado<any>>> {
    let url = this.apiUrl + '/Clientes';
    const params: any[] = [];
    if (filtro) {
      if (filtro.buscar) params.push(`buscar=${filtro.buscar}`);
      if (filtro.tipoClienteId !== undefined) params.push(`tipoClienteId=${filtro.tipoClienteId}`);
      if (filtro.soloActivos !== undefined) params.push(`soloActivos=${filtro.soloActivos}`);
      if (filtro.pagina !== undefined) params.push(`pagina=${filtro.pagina}`);
      if (filtro.tamanoPagina !== undefined) params.push(`tamanoPagina=${filtro.tamanoPagina}`);
      if (params.length > 0) url += '?' + params.join('&');
    }
    return this.http.get<Respuesta<Paginado<any>>>(url).toPromise();
  }

  obtener(id: number): Promise<Respuesta<any>> {
    return this.http.get<Respuesta<any>>(this.apiUrl + '/Clientes/' + id).toPromise();
  }

  crear(cliente: any): Promise<Respuesta<any>> {
    return this.http.post<Respuesta<any>>(this.apiUrl + '/Clientes', cliente).toPromise();
  }

  actualizar(id: number, cliente: any): Promise<Respuesta<any>> {
    return this.http.put<Respuesta<any>>(this.apiUrl + '/Clientes/' + id, cliente).toPromise();
  }

  desactivar(id: number): Promise<Respuesta<any>> {
    return this.http.delete<Respuesta<any>>(this.apiUrl + '/Clientes/' + id).toPromise();
  }
}