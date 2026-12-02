import { inject, Injectable } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError, map } from 'rxjs/operators';
import { environment } from '../../environments/environments';
import { Equipo } from '../interfaces/equipo';
import { Club } from '../interfaces/club';

@Injectable({
  providedIn: 'root',
})
export class ClasificacionServices {
  //defino la URL base de la API para las peticiones relacionadas con la clasificación de la liga
  private URL = environment.apiUrl;

  //defino las opciones HTTP para las peticiones, incluyendo los encabezados necesarios
  private httpOptions = {
    headers: new HttpHeaders({
      'Content-Type': 'application/json',
      //  'Authorization': `Bearer ${this.token}`
    }),
  };

  //inyecto el HttpClient para realizar las peticiones HTTP a la API
  private http = inject(HttpClient);

  //OBTENER CLASIFICACIÓN DE LA LIGA
  getLiga(): Observable<Equipo[]> {
    // devuelve la tabla de clasificación de LaLiga (GET /api/clasificacion), ya ordenada por puntos
    return this.http.get<Equipo[]>(`${this.URL}/clasificacion`).pipe(
      map((response) => response), // la respuesta ya es el array de equipos
      catchError(this.handleError),
    );
  }

  //OBTENER CLUB POR ID
  getClub(id: string): Observable<Club> {
    return this.http
      .get<Club>(`${this.URL}/clasificacion/${id}`)
      .pipe(catchError(this.handleError));
  }

  //MANEJO DE ERRORES
  private handleError(error: HttpErrorResponse) {
    //muestro el error por consola

    //extraigo el mensaje de error de la respuesta del backend, o uso un mensaje genérico si no está disponible
    const errorMessage = error.error?.message || 'Error desconocido al procesar la solicitud';

    //devuelvo un Observable que emite un error con el mensaje extraído
    return throwError(() => new Error(errorMessage));
  }
}
