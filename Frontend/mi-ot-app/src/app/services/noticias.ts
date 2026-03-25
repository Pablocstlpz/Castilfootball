import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Noticia } from '../interfaces/noticia';
import { catchError, map, Observable, throwError } from 'rxjs';
import { environment } from '../../environments/enviroments';

@Injectable({
  providedIn: 'root',
})
export class NoticiasServices {
  private URL = environment.apiUrl;

  private httpOptions = {
    headers: new HttpHeaders({
      'Content-Type': 'application/json',
      //  'Authorization': `Bearer ${this.token}`
    }),
  };

  private http = inject(HttpClient);

  getNoticias(): Observable<Noticia[]> {
    // El método getNoticias devuelve un Observable que emitirá un array de objetos Noticia. Este método se encarga de realizar una petición GET al endpoint correspondiente para obtener la lista de noticias.
    return this.http.get<Noticia[]>(`${this.URL}/noticias`).pipe(
      map((response) => response), // Aseguramos que la respuesta se trate como un array de Noticia
      catchError(this.handleError),
    );
  }

  getNoticia(id: string): Observable<Noticia> {
    return this.http.get<Noticia>(`${this.URL}/noticias/${id}`).pipe(
      map((response) => response), // Aseguramos que la respuesta se trate como un objeto Noticia
      catchError(this.handleError),
    );
  }

  private handleError(error: HttpErrorResponse) {
    console.log(error);

    const errorMessage = error.error?.message || 'Error desconocido al procesar la solicitud';

    return throwError(() => new Error(errorMessage));
  }
}
