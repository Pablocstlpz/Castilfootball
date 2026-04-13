import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { catchError, Observable, throwError } from 'rxjs';
import { environment } from '../../environments/environments';
import { Mensaje } from '../interfaces/mensaje';

@Injectable({
  providedIn: 'root',
})
export class MensajesServices {
  // defino la URL base de la API sacada del environment
  private URL = environment.apiUrl;

  // defino las opciones HTTP para indicar que enviamos JSON
  private httpOptions = {
    headers: new HttpHeaders({
      'Content-Type': 'application/json',
    }),
  };

  //inyecto el HttpClient para realizar las peticiones HTTP a la API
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

  // MANEJO DE ERRORES (Igual que en tus otros servicios)
  private handleError(error: HttpErrorResponse) {
    console.log(error);
    const errorMessage = error.error?.message || 'Error desconocido al procesar la solicitud';
    return throwError(() => new Error(errorMessage));
  }
}
