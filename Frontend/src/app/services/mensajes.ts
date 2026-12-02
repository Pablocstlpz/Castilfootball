import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { catchError, Observable, throwError } from 'rxjs';
import { environment } from '../../environments/environments';
import { Mensaje } from '../interfaces/mensaje';

@Injectable({
  providedIn: 'root',
})
export class MensajesServices {
  private URL = environment.apiUrl;

  private httpOptions = {
    headers: new HttpHeaders({
      'Content-Type': 'application/json',
    }),
  };

  private http = inject(HttpClient);

  // 1. OBTENER TODOS LOS MENSAJES DE UN PARTIDO
  getMensajesPorPartido(partidoId: number): Observable<Mensaje[]> {
    // Hace un GET a /api/mensajes/partido/{partidoId}
    return this.http
      .get<Mensaje[]>(`${this.URL}/mensajes/partido/${partidoId}`)
      .pipe(catchError(this.handleError));
  }

  // 2. AÑADIR UN COMENTARIO
  addMensaje(texto: string, partidoId: number): Observable<{ message: string }> {
    // Hace un POST a /api/mensajes con autenticación
    return this.http
      .post<{
        message: string;
      }>(`${this.URL}/mensajes`, { texto: texto, partidoId: partidoId }, this.httpOptions)
      .pipe(catchError(this.handleError));
  }

  // MANEJO DE ERRORES (igual que en los demás servicios)
  private handleError(error: HttpErrorResponse) {
    const errorMessage = error.error?.message || 'Error desconocido al procesar la solicitud';
    return throwError(() => new Error(errorMessage));
  }
}
