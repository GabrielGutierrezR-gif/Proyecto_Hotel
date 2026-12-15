import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../environments/environment';
import {
  CategoriaMenu, Cotizacion, Estadia, EstadoCuenta, Habitacion, Pedido, Perfil,
  ReservacionResumen, Respuesta
} from '../models/hotel.models';

// Extrae el mensaje legible de un error HTTP del API (Respuesta<T>) o de la red
export function mensajeDeError(err: unknown, porDefecto = 'No se pudo completar la operación.'): string {
  const e = err as HttpErrorResponse | undefined;
  if (!e) return porDefecto;
  if (e.status === 0) return 'No hay conexión con el servidor. Verifica la red y la URL del API.';
  const cuerpo = e.error as Partial<Respuesta<unknown>> | undefined;
  const errores = cuerpo?.errores;
  if (Array.isArray(errores) && errores.length > 0) return errores.join(' | ');
  return cuerpo?.mensaje || porDefecto;
}

@Injectable({ providedIn: 'root' })
export class HotelApiService {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiUrl;

  // Todas las llamadas devuelven el contenido de Respuesta<T>.datos (o un valor vacío seguro)
  private datos<T>(obs: Observable<Respuesta<T>>, vacio: T): Observable<T> {
    return obs.pipe(map((r) => (r?.exito && r.datos !== null && r.datos !== undefined ? r.datos : vacio)));
  }

  // ---------- Restaurante ----------
  menu(): Observable<CategoriaMenu[]> {
    return this.datos(this.http.get<Respuesta<CategoriaMenu[]>>(`${this.base}/Menu`), []);
  }

  misPedidos(): Observable<Pedido[]> {
    return this.datos(this.http.get<Respuesta<Pedido[]>>(`${this.base}/Pedidos/mios`), []);
  }

  crearPedido(body: {
    modalidad: string;
    habitacionId: number | null;
    cargoAHabitacion: boolean;
    instrucciones: string | null;
    items: { platilloId: number; cantidad: number }[];
  }): Observable<Respuesta<Pedido>> {
    return this.http.post<Respuesta<Pedido>>(`${this.base}/Pedidos`, body);
  }

  cancelarPedido(id: number): Observable<Respuesta<Pedido>> {
    return this.http.patch<Respuesta<Pedido>>(`${this.base}/Pedidos/${id}/estado`, {
      codigoEstado: 'Cancelado',
      motivo: 'Cancelado por el huésped desde la app'
    });
  }

  // ---------- Estadías ----------
  misEstadias(): Observable<Estadia[]> {
    return this.datos(this.http.get<Respuesta<Estadia[]>>(`${this.base}/Estadias/mias`), []);
  }

  // ---------- Habitaciones y reservaciones ----------
  habitaciones(): Observable<Habitacion[]> {
    return this.datos(this.http.get<Respuesta<Habitacion[]>>(`${this.base}/Habitaciones`), []);
  }

  habitacionesDisponibles(inicio: string, fin: string, adultos: number, ninos: number): Observable<Respuesta<Habitacion[]>> {
    const params = new HttpParams()
      .set('fechaInicio', inicio)
      .set('fechaFin', fin)
      .set('adultos', adultos)
      .set('ninos', ninos);
    return this.http.get<Respuesta<Habitacion[]>>(`${this.base}/Habitaciones/disponibles`, { params });
  }

  cotizar(body: { fechaInicio: string; fechaFin: string; habitacionId: number }): Observable<Respuesta<Cotizacion>> {
    return this.http.post<Respuesta<Cotizacion>>(`${this.base}/Reservaciones/cotizar`, this.cuerpoReserva(body));
  }

  reservar(body: { fechaInicio: string; fechaFin: string; habitacionId: number; observaciones?: string }): Observable<Respuesta<ReservacionResumen>> {
    return this.http.post<Respuesta<ReservacionResumen>>(`${this.base}/Reservaciones`, this.cuerpoReserva(body));
  }

  misReservaciones(): Observable<ReservacionResumen[]> {
    return this.datos(this.http.get<Respuesta<ReservacionResumen[]>>(`${this.base}/Reservaciones/mias`), []);
  }

  estadoCuenta(reservacionId: number): Observable<EstadoCuenta | null> {
    return this.datos<EstadoCuenta | null>(
      this.http.get<Respuesta<EstadoCuenta | null>>(`${this.base}/Pagos/estado-cuenta/${reservacionId}`),
      null
    );
  }

  cancelarReservacion(id: number, motivo: string): Observable<Respuesta<unknown>> {
    return this.http.patch<Respuesta<unknown>>(`${this.base}/Reservaciones/${id}/cancelar`, { motivo });
  }

  // ---------- Perfil ----------
  perfil(): Observable<Perfil | null> {
    return this.datos<Perfil | null>(this.http.get<Respuesta<Perfil | null>>(`${this.base}/Perfil`), null);
  }

  private cuerpoReserva(b: { fechaInicio: string; fechaFin: string; habitacionId: number; observaciones?: string }) {
    return {
      fechaInicio: b.fechaInicio,
      fechaFin: b.fechaFin,
      titularSeHospeda: true,
      observaciones: b.observaciones?.trim() || null,
      habitaciones: [{ habitacionId: b.habitacionId, huespedes: [] }]
    };
  }

  registrarPago(body: {
    reservacionId: number;
    monto: number;
    metodoPago: string;
    referencia?: string | null;
    ultimosCuatro?: string | null;
  }): Observable<Respuesta<unknown>> {
    return this.http.post<Respuesta<unknown>>(`${this.base}/Pagos`, body);
  }
}