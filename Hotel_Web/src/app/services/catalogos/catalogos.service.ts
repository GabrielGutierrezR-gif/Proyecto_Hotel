import { firstValueFrom } from 'rxjs';
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { Respuesta, Paginado } from '../../models/api.model';

@Injectable({ providedIn: 'root' })
export class CatalogosService {
  private apiUrl = environment.apiUrl;

  constructor(private http: HttpClient) { }

  // Tipos documento
  listarTiposDocumento(): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.get<Respuesta<any>>(this.apiUrl + '/Catalogos/tipos-documento'));
  }

  // Tipos cliente
  listarTiposCliente(): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.get<Respuesta<any>>(this.apiUrl + '/Catalogos/tipos-cliente'));
  }

  // Tipos hÃ¡bitoaciÃ³n
  listarTiposHabitacion(): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.get<Respuesta<any>>(this.apiUrl + '/Catalogos/tipos-habitacion'));
  }

  // Estados
  listarEstados(): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.get<Respuesta<any>>(this.apiUrl + '/Catalogos/estados'));
  }

  // Temporadas
  listarTemporadas(): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.get<Respuesta<any>>(this.apiUrl + '/Catalogos/temporadas'));
  }

  // Impuestos
  listarImpuestos(): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.get<Respuesta<any>>(this.apiUrl + '/Catalogos/impuestos'));
  }

  // Descuentos
  listarDescuentos(): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.get<Respuesta<any>>(this.apiUrl + '/Catalogos/descuentos'));
  }

  // Amenidades
  listarAmenidades(): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.get<Respuesta<any>>(this.apiUrl + '/Catalogos/amenidades'));
  }

  // Tipos cama
  listarTiposCama(): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.get<Respuesta<any>>(this.apiUrl + '/Catalogos/tipos-cama'));
  }

  // PolÃ­ticas de edad
  listarPoliticasEdad(): Promise<Respuesta<any>> {
    return firstValueFrom(this.http.get<Respuesta<any>>(this.apiUrl + '/Catalogos/politicas-edad'));
  }
}

