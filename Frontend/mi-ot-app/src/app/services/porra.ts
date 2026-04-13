import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Porra } from '../interfaces/porra';

import { catchError, map, Observable, throwError } from 'rxjs';

import { environment } from '../../environments/environments';

interface PorraSendDto {
  partidoId: number;
  homeTeam: string;
  awayTeam: string;
  imagenHomeTeam: string;
  imagenAwayTeam: string;
  golesHome: number;
  golesAway: number;
}

@Injectable({
  providedIn: 'root',
})
export class PorrasServices {
  //defino la URL base de la API para las peticiones relacionadas con las porras
  private URL = environment.apiUrl;

  //defino las opciones HTTP para las peticiones, incluyendo los encabezados necesarios
  private httpOptions = {
    headers: new HttpHeaders({
      'Content-Type': 'application/json',
    }),
  };

  //inyecto el HttpClient para realizar las peticiones HTTP a la API
  private http = inject(HttpClient);

  private mapToPorraSendDto(porra: Porra): PorraSendDto {
    return {
      partidoId: porra.partidoId,
      homeTeam: porra.equipos.home.nombre,
      awayTeam: porra.equipos.away.nombre,
      imagenHomeTeam: porra.equipos.home.escudoUrl,
      imagenAwayTeam: porra.equipos.away.escudoUrl,
      golesHome: porra.golesHome,
      golesAway: porra.golesAway,
    };
  }

  //CREAR PORRA
  addPorra(porra: Porra): Observable<{ message: string; porra: Porra }> {
    const body = this.mapToPorraSendDto(porra);
    return this.http
      .post<{ message: string; porra: Porra }>(`${this.URL}/porras`, body, this.httpOptions)
      .pipe(catchError(this.handleError));
  }

  //ACTUALIZAR PORRA
  updatePorra(id: string, porra: Porra): Observable<{ message: string }> {
    const body = this.mapToPorraSendDto(porra);
    return this.http
      .put<{ message: string }>(`${this.URL}/porras/${id}`, body, this.httpOptions)
      .pipe(catchError(this.handleError));
  }

  //OBTENER LA PORRA DE UN USUARIO PARA UN PARTIDO
  getPorraUsuarioPartido(partidoId: number, usuarioId: string): Observable<Porra> {
    return this.http
      .get<Porra>(`${this.URL}/porras/partido/${partidoId}/usuario/${usuarioId}`)
      .pipe(
        map((response) => response), // Aseguramos que la respuesta se trate como un objeto Porra
        catchError(this.handleError),
      );
  }

  //OBTENER TODAS LAS PORRAS DE UN USUARIO
  getPorrasPorUsuario(usuarioId: string): Observable<Porra[]> {
    return this.http.get<Porra[]>(`${this.URL}/porras/usuario/${usuarioId}`).pipe(
      map((response) => response), // Aseguramos que la respuesta se trate como un array de Porra
      catchError(this.handleError),
    );
  }

  //MANEJO DE ERRORES
  private handleError(error: HttpErrorResponse) {
    //muestro el error por consola
    console.log(error);

    //extraigo el mensaje de error de la respuesta del backend, o uso un mensaje genérico si no está disponible
    const errorMessage = error.error?.message || 'Error desconocido al procesar la solicitud';

    //devuelvo un Observable que emite un error con el mensaje extraído
    return throwError(() => new Error(errorMessage));
  }
}
