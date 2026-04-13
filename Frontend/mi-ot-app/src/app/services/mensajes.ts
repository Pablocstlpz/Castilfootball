import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { catchError, Observable, throwError } from 'rxjs';
import { environment } from '../../environments/enviroments';
import { Mensaje } from '../interfaces/mensaje';
import { Authentication } from './authentication';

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
  //inyecto authentication para leer el token JWT de sesión
  private authentication = inject(Authentication);

  //creo opciones HTTP con token para endpoints protegidos
  private getAuthOptions(withJsonContent: boolean = true) {
    let headers = new HttpHeaders();
    const token = this.authentication.obtenerTokenSesion();

    if (withJsonContent) {
      headers = headers.set('Content-Type', 'application/json');
    }

    if (token) {
      headers = headers.set('Authorization', `Bearer ${token}`);
    }

    return { headers };
  }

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
      }>(`${this.URL}/mensajes`, { texto: texto, partidoId: partidoId }, this.getAuthOptions())
      .pipe(catchError(this.handleError));
  }

  // MANEJO DE ERRORES (Igual que en tus otros servicios)
  private handleError(error: HttpErrorResponse) {
    console.log(error);
    const errorMessage = error.error?.message || 'Error desconocido al procesar la solicitud';
    return throwError(() => new Error(errorMessage));
  }
}
