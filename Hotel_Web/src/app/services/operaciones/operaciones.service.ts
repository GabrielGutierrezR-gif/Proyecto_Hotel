import { firstValueFrom } from "rxjs";
import { Injectable } from "@angular/core";
import { HttpClient } from "@angular/common/http";
import { environment } from "../../../environments/environment";
import { Respuesta, Paginado } from "../../models/api.model";

@Injectable({ providedIn: "root" })
export class OperacionesService {
  private apiUrl = environment.apiUrl;

  constructor(private http: HttpClient) { }

  checkIn(request: any): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.post<Respuesta<any>>(this.apiUrl + "/Estadias/checkin", request));
  }

  checkOut(request: any): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.post<Respuesta<any>>(this.apiUrl + "/Estadias/checkout", request));
  }

  listarActivas(): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.get<Respuesta<any>>(this.apiUrl + "/Estadias/activas"));
  }

  estadoCuenta(reservacionId: number): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.get<Respuesta<any>>(this.apiUrl + "/Estadias/estado-cuenta/" + reservacionId));
  }

  registrarPago(request: any): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.post<Respuesta<any>>(this.apiUrl + "/Pagos", request));
  }

  listarPagosPorReservacion(reservacionId: number): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.get<Respuesta<any>>(this.apiUrl + "/Pagos/reservacion/" + reservacionId));
  }

  listarPedidosPaginado(filtro?: { codigoEstado?: string; modalidad?: string; desde?: string; hasta?: string; pagina?: number; tamanoPagina?: number }): Promise<Respuesta<Paginado<any>>> {
    let url = this.apiUrl + "/Pedidos";
    const params: any[] = [];
    if (filtro) {
      if (filtro.codigoEstado) params.push(`codigoEstado=${filtro.codigoEstado}`);
      if (filtro.modalidad) params.push(`modalidad=${filtro.modalidad}`);
      if (filtro.desde) params.push(`desde=${filtro.desde}`);
      if (filtro.hasta) params.push(`hasta=${filtro.hasta}`);
      if (filtro.pagina !== undefined) params.push(`pagina=${filtro.pagina}`);
      if (filtro.tamanoPagina !== undefined) params.push(`tamanoPagina=${filtro.tamanoPagina}`);
      if (params.length > 0) url += "?" + params.join("&");
    }
    return firstValueFrom(this.http.get<Respuesta<Paginado<any>>>(url));
  }

  dashboard(): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.get<Respuesta<any>>(this.apiUrl + "/Reportes/dashboard"));
  }

  // todos = true incluye platillos agotados/inactivos (vista del personal)
  obtenerMenu(todos = false): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.get<Respuesta<any>>(this.apiUrl + "/Menu" + (todos ? "?todos=true" : "")));
  }

  crearPedido(request: any): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.post<Respuesta<any>>(this.apiUrl + "/Pedidos", request));
  }

  listarAuditoria(filtro?: { usuarioId?: number; accion?: string; entidad?: string; desde?: string; hasta?: string; pagina?: number; tamanoPagina?: number }): Promise<Respuesta<Paginado<any>>> {
    let url = this.apiUrl + "/Usuarios/auditoria";
    const params: any[] = [];
    if (filtro) {
      if (filtro.usuarioId !== undefined) params.push(`usuarioId=${filtro.usuarioId}`);
      if (filtro.accion) params.push(`accion=${filtro.accion}`);
      if (filtro.entidad) params.push(`entidad=${filtro.entidad}`);
      if (filtro.desde) params.push(`desde=${filtro.desde}`);
      if (filtro.hasta) params.push(`hasta=${filtro.hasta}`);
      if (filtro.pagina !== undefined) params.push(`pagina=${filtro.pagina}`);
      if (filtro.tamanoPagina !== undefined) params.push(`tamanoPagina=${filtro.tamanoPagina}`);
      if (params.length > 0) url += "?" + params.join("&");
    }
    return firstValueFrom(this.http.get<Respuesta<Paginado<any>>>(url));
  }
}