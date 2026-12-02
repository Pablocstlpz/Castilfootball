import { inject, Injectable } from '@angular/core';
import { environment } from '../../environments/environments';
import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { catchError, map, Observable, throwError } from 'rxjs';
import { Partido } from '../interfaces/partido';

@Injectable({
  providedIn: 'root',
})
export class JornadaServices {
  //defino la URL base de la API para las peticiones relacionadas con las jornadas y los partidos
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

  //OBTENER JORNADA ACTUAL
  getJornadaActual(): Observable<Partido[]> {
    // devuelve los partidos de la jornada actual (GET /api/jornada/actual)
    return this.http.get<Partido[]>(`${this.URL}/jornada/actual`).pipe(
      map((response) => response), // la respuesta ya es el array de partidos
      catchError(this.handleError),
    );
  }

  //OBTENER UN PARTIDO POR ID (de cualquier jornada)
  getPartido(id: string): Observable<Partido> {
    return this.http
      .get<Partido>(`${this.URL}/jornada/partido/${id}`)
      .pipe(catchError(this.handleError));
  }

  //OBTENER OTRA JORNADA
  getJornada(matchday: string): Observable<Partido[]> {
    // devuelve los partidos de la jornada indicada (GET /api/jornada/{matchday})
    return this.http.get<Partido[]>(`${this.URL}/jornada/${matchday}`).pipe(
      map((response) => response), // la respuesta ya es el array de partidos
      catchError(this.handleError),
    );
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
