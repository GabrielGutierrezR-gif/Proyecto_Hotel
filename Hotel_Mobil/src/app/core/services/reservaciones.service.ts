import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class ReservacionesService {
  private apiUrl = environment.apiUrl;

  constructor(private http: HttpClient) {}

  listar(): Observable<any> {
    return this.http.get(`${this.apiUrl}/Reservaciones`);
  }

  crear(request: any): Observable<any> {
    return this.http.post(`${this.apiUrl}/Reservaciones`, request);
  }

  obtener(id: number): Observable<any> {
    return this.http.get(`${this.apiUrl}/Reservaciones/${id}`);
  }
}
