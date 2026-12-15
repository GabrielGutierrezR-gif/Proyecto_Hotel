import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class RestauranteService {
  private apiUrl = environment.apiUrl;

  constructor(private http: HttpClient) {}

  obtenerMenu(): Observable<any> {
    return this.http.get(`${this.apiUrl}/Menu`);
  }

  crearPedido(request: any): Observable<any> {
    return this.http.post(`${this.apiUrl}/Pedidos`, request);
  }

  listarPedidos(): Observable<any> {
    return this.http.get(`${this.apiUrl}/Pedidos`);
  }
}
