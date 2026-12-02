import { inject, Injectable } from '@angular/core';
import { environment } from '../../environments/environments';
import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { catchError, map, Observable, throwError } from 'rxjs';
import { Partido } from '../interfaces/partido';

@Injectable({
  providedIn: 'root',
})
export class JornadaServices {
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

  //OBTENER JORNADA ACTUAL
  getJornadaActual(): Observable<Partido[]> {
    // El método getUsuarios devuelve un Observable que emitirá un array de objetos Usuario. Este método se encarga de realizar una petición GET al endpoint correspondiente para obtener la lista de usuarios.
    return this.http.get<Partido[]>(`${this.URL}/jornada/actual`).pipe(
      map((response) => response), // Aseguramos que la respuesta se trate como un array de Usuario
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
    // El método getUsuarios devuelve un Observable que emitirá un array de objetos Usuario. Este método se encarga de realizar una petición GET al endpoint correspondiente para obtener la lista de usuarios.
    return this.http.get<Partido[]>(`${this.URL}/jornada/${matchday}`).pipe(
      map((response) => response), // Aseguramos que la respuesta se trate como un array de Usuario
      catchError(this.handleError),
    );
  }

  //MANEJO DE ERRORES
  private handleError(error: HttpErrorResponse) {
    //m muestro el error por consola

    //extraigo el mensaje de error de la respuesta del backend, o uso un mensaje genérico si no está disponible
    const errorMessage = error.error?.message || 'Error desconocido al procesar la solicitud';

    //devuelvo un Observable que emite un error con el mensaje extraído
    return throwError(() => new Error(errorMessage));
  }
}
