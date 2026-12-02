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
  private URL = environment.apiUrl;

  private httpOptions = {
    headers: new HttpHeaders({
      'Content-Type': 'application/json',
    }),
  };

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
        map((response) => response),
        catchError(this.handleError),
      );
  }

  //OBTENER TODAS LAS PORRAS DE UN USUARIO
  getPorrasPorUsuario(usuarioId: string): Observable<Porra[]> {
    return this.http.get<Porra[]>(`${this.URL}/porras/usuario/${usuarioId}`).pipe(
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
