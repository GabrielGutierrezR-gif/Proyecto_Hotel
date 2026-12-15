import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom, Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Habitacion, TipoHabitacion, DisponibilidadRequest } from '../models/habitacion.dto';

@Injectable({ providedIn: 'root' })
export class HabitacionesService {
  private apiUrl = environment.apiUrl;

  constructor(private http: HttpClient) {}

  listar(filtro?: { tipoHabitacionId?: number; codigoEstado?: string }): Observable<any> {
    let url = `${this.apiUrl}/Habitaciones`;
    const params: string[] = [];
    if (filtro?.tipoHabitacionId) params.push(`tipoHabitacionId=${filtro.tipoHabitacionId}`);
    if (filtro?.codigoEstado) params.push(`codigoEstado=${filtro.codigoEstado}`);
    if (params.length) url += '?' + params.join('&');
    return this.http.get(url);
  }

  listarTipos(): Observable<any> {
    return this.http.get(`${this.apiUrl}/Catalogos/tipos-habitacion`);
  }

  consultarDisponibilidad(fechaInicio: string, fechaFin: string, tipoHabitacionId?: number): Observable<any> {
    let url = `${this.apiUrl}/Habitaciones/disponibilidad?fechaInicio=${fechaInicio}&fechaFin=${fechaFin}`;
    if (tipoHabitacionId) url += `&tipoHabitacionId=${tipoHabitacionId}`;
    return this.http.get(url);
  }
}
