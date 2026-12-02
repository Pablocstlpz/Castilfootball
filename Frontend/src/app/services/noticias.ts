import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Noticia } from '../interfaces/noticia';
import { catchError, map, Observable, throwError } from 'rxjs';
import { environment } from '../../environments/environments';

@Injectable({
  providedIn: 'root',
})
export class NoticiasServices {
  private URL = environment.apiUrl;

  private httpOptions = {
    headers: new HttpHeaders({
      'Content-Type': 'application/json',
    }),
  };

  private http = inject(HttpClient);

  //OBTENER NOTICIAS
  getNoticias(): Observable<Noticia[]> {
    // El método getNoticias devuelve un Observable que emitirá un array de objetos Noticia. Este método se encarga de realizar una petición GET al endpoint correspondiente para obtener la lista de noticias.
    return this.http.get<Noticia[]>(`${this.URL}/noticias`).pipe(
      map((response) => response),
      catchError(this.handleError),
    );
  }

  //OBTENER NOTICIA POR ID
  getNoticia(id: string): Observable<Noticia> {
    return this.http.get<Noticia>(`${this.URL}/noticias/${id}`).pipe(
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
