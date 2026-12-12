import { firstValueFrom } from 'rxjs';
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { Respuesta, Paginado } from '../../models/api.model';

@Injectable({ providedIn: 'root' })
export class HabitacionesService {
  private apiUrl = environment.apiUrl;

  constructor(private http: HttpClient) { }

  listar(filtro?: { tipoHabitacionId?: number; codigoEstado?: string; piso?: number; soloActivas?: boolean }): Promise<Respuesta<any>> {
    let url = this.apiUrl + '/Habitaciones';
    const params: any[] = [];
    if (filtro) {
      if (filtro.tipoHabitacionId !== undefined) params.push(`tipoHabitacionId=${filtro.tipoHabitacionId}`);
      if (filtro.codigoEstado) params.push(`codigoEstado=${filtro.codigoEstado}`);
      if (filtro.piso !== undefined) params.push(`piso=${filtro.piso}`);
      if (filtro.soloActivas === false) params.push(`soloActivas=false`);
      if (params.length > 0) url += '?' + params.join('&');
    }
    return firstValueFrom(this.http.get<Respuesta<any>>(url));
  }

  obtener(id: number): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.get<Respuesta<any>>(this.apiUrl + '/Habitaciones/' + id));
  }

  crear(habitacion: any): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.post<Respuesta<any>>(this.apiUrl + '/Habitaciones', habitacion));
  }

  actualizar(id: number, habitacion: any): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.put<Respuesta<any>>(this.apiUrl + '/Habitaciones/' + id, habitacion));
  }

  cambiarEstado(id: number, codigoEstado: string): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.patch<Respuesta<any>>(this.apiUrl + '/Habitaciones/' + id + '/estado', { codigoEstado }));
  }

  // Disponibilidad
  consultarDisponibilidad(fechaInicio: string, fechaFin: string, adultos?: number, ninos?: number, tipoHabitacionId?: number, amenidadIds?: number[]): Promise<Respuesta<any>> {
    let url = this.apiUrl + '/Habitaciones/disponibilidad?fechaInicio=' + fechaInicio + '&fechaFin=' + fechaFin;
    if (adultos !== undefined) url += '&adultos=' + adultos;
    if (ninos !== undefined) url += '&ninos=' + ninos;
    if (tipoHabitacionId !== undefined) url += '&tipoHabitacionId=' + tipoHabitacionId;
    if (amenidadIds && amenidadIds.length > 0) url += '&amenidadIds=' + amenidadIds.join(',');
    return firstValueFrom(this.http.get<Respuesta<any>>(url));
  }
}

