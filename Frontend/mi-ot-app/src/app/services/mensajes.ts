import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { catchError, Observable, throwError } from 'rxjs';
import { environment } from '../../environments/enviroments';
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

  // inyecto el HttpClient para realizar las peticiones HTTP a la API
  private http = inject(HttpClient);

  // 1. OBTENER TODOS LOS MENSAJES DE UN PARTIDO
  getMensajesPorPartido(partidoId: number): Observable<Mensaje[]> {
    // Hace un GET a /api/mensajes/partido/{partidoId}
    return this.http
      .get<Mensaje[]>(`${this.URL}/mensajes/partido/${partidoId}`)
      .pipe(catchError(this.handleError));
  }

  // 2. AÑADIR UN COMENTARIO
  addMensaje(mensaje: Mensaje): Observable<{ message: string; mensaje: Mensaje }> {
    // Hace un POST a /api/mensajes
    return this.http
      .post<{
        message: string;
        mensaje: Mensaje;
      }>(`${this.URL}/mensajes`, mensaje, this.httpOptions)
      .pipe(catchError(this.handleError));
  }

  // MANEJO DE ERRORES (Igual que en tus otros servicios)
  private handleError(error: HttpErrorResponse) {
    console.log(error);
    const errorMessage = error.error?.message || 'Error desconocido al procesar la solicitud';
    return throwError(() => new Error(errorMessage));
  }
}
