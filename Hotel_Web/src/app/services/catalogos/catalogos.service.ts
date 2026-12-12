import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../environments/environment';
import { Respuesta, Paginado } from '../models/api.model';

@Injectable({ providedIn: 'root' })
export class CatalogosService {
  private apiUrl = environment.apiUrl;

  constructor(private http: HttpClient) { }

  // Tipos documento
  listarTiposDocumento(): Promise<Respuesta<any>> {
    return this.http.get<Respuesta<any>>(this.apiUrl + '/Catalogos/tipos-documento').toPromise();
  }

  // Tipos cliente
  listarTiposCliente(): Promise<Respuesta<any>> {
    return this.http.get<Respuesta<any>>(this.apiUrl + '/Catalogos/tipos-cliente').toPromise();
  }

  // Tipos hábitoación
  listarTiposHabitacion(): Promise<Respuesta<any>> {
    return this.http.get<Respuesta<any>>(this.apiUrl + '/Catalogos/tipos-habitacion').toPromise();
  }

  // Estados
  listarEstados(): Promise<Respuesta<any>> {
    return this.http.get<Respuesta<any>>(this.apiUrl + '/Catalogos/estados').toPromise();
  }

  // Temporadas
  listarTemporadas(): Promise<Respuesta<any>> {
    return this.http.get<Respuesta<any>>(this.apiUrl + '/Catalogos/temporadas').toPromise();
  }

  // Impuestos
  listarImpuestos(): Promise<Respuesta<any>> {
    return this.http.get<Respuesta<any>>(this.apiUrl + '/Catalogos/impuestos').toPromise();
  }

  // Descuentos
  listarDescuentos(): Promise<Respuesta<any>> {
    return this.http.get<Respuesta<any>>(this.apiUrl + '/Catalogos/descuentos').toPromise();
  }

  // Amenidades
  listarAmenidades(): Promise<Respuesta<any>> {
    return this.http.get<Respuesta<any>>(this.apiUrl + '/Catalogos/amenidades').toPromise();
  }

  // Tipos cama
  listarTiposCama(): Promise<Respuesta<any>> {
    return this.http.get<Respuesta<any>>(this.apiUrl + '/Catalogos/tipos-cama').toPromise();
  }

  // Políticas de edad
  listarPoliticasEdad(): Promise<Respuesta<any>> {
    return this.http.get<Respuesta<any>>(this.apiUrl + '/Catalogos/politicas-edad').toPromise();
  }
}