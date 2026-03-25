import { inject, Injectable } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError, map } from 'rxjs/operators';
import { environment } from '../../environments/enviroments';
import { Equipo } from '../interfaces/equipo';
import { Club } from '../interfaces/club';

@Injectable({
  providedIn: 'root',
})
export class ClasificacionServices {
  private URL = environment.apiUrl;

  private httpOptions = {
    headers: new HttpHeaders({
      'Content-Type': 'application/json',
      //  'Authorization': `Bearer ${this.token}`
    }),
  };

  private http = inject(HttpClient);

  getLiga(): Observable<Equipo[]> {
    // El método getUsuarios devuelve un Observable que emitirá un array de objetos Usuario. Este método se encarga de realizar una petición GET al endpoint correspondiente para obtener la lista de usuarios.
    return this.http.get<Equipo[]>(`${this.URL}/clasificacion`).pipe(
      map((response) => response), // Aseguramos que la respuesta se trate como un array de Usuario
      catchError(this.handleError),
    );
  }

  getClub(id: string): Observable<Club> {
    return this.http
      .get<Club>(`${this.URL}/clasificacion/${id}`)
      .pipe(catchError(this.handleError));
  }

  private handleError(error: HttpErrorResponse) {
    console.log(error);

    const errorMessage = error.error?.message || 'Error desconocido al procesar la solicitud';

    return throwError(() => new Error(errorMessage));
  }
}
