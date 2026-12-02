import { inject, Injectable } from '@angular/core';
import { environment } from '../../environments/environments';
import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { catchError, map, Observable, throwError } from 'rxjs';
import { Partido } from '../interfaces/partido';

@Injectable({
  providedIn: 'root',
})
export class JornadaServices {
  private URL = environment.apiUrl;

  private httpOptions = {
    headers: new HttpHeaders({
      'Content-Type': 'application/json',
    }),
  };

  private http = inject(HttpClient);

  //OBTENER JORNADA ACTUAL
  getJornadaActual(): Observable<Partido[]> {
    // devuelve los partidos de la jornada actual (GET /api/jornada/actual)
    return this.http.get<Partido[]>(`${this.URL}/jornada/actual`).pipe(
      map((response) => response),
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
      map((response) => response),
      catchError(this.handleError),
    );
  }

  //MANEJO DE ERRORES
  private handleError(error: HttpErrorResponse) {
    //extraigo el mensaje de error de la respuesta del backend, o uso un mensaje genérico si no está disponible
    const errorMessage = error.error?.message || 'Error desconocido al procesar la solicitud';

    return throwError(() => new Error(errorMessage));
  }
}
