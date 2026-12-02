import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Usuario } from '../interfaces/usuario';

import { catchError, map, Observable, throwError } from 'rxjs';

import { environment } from '../../environments/environments';

interface LoginResponse {
  token: string;
  expira: string;
  id: string;
  nombre: string;
  puntos: number;
  porras: number;
  acertadas: number;
  falladas: number;
  nulas: number;
  imagenPerfil?: string;
  posicionGeneral: number;
}

@Injectable({
  providedIn: 'root',
})
export class UsuariosServices {
  private URL = environment.apiUrl;

  private httpOptions = {
    headers: new HttpHeaders({
      'Content-Type': 'application/json',
    }),
  };

  private http = inject(HttpClient);

  //OBTENER USUARIO RANKING
  getUsuariosRanking(): Observable<Usuario[]> {
    // El método getUsuariosRanking devuelve un Observable que emitirá un array de objetos Usuario. Este método se encarga de realizar una petición GET al endpoint correspondiente para obtener la lista de usuarios.
    return this.http.get<Usuario[]>(`${this.URL}/usuarios/ranking`).pipe(
      map((response) => response),
      catchError(this.handleError),
    );
  }

  //OBTENER USUARIO POR ID
  getUsuario(id: string): Observable<Usuario> {
    return this.http.get<Usuario>(`${this.URL}/usuarios/${id}`).pipe(
      map((response) => response),
      catchError(this.handleError),
    );
  }

  //OBTENER USUARIO POR CORREO
  getUsuarioCorreo(email: string, password: string): Observable<LoginResponse> {
    return this.http
      .post<LoginResponse>(`${this.URL}/usuarios/login`, { email: email, password: password })
      .pipe(
        map((response) => response),
        catchError(this.handleError),
      );
  }

  //CREAR USUARIO
  addUsuario(usuario: Usuario): Observable<{ message: string }> {
    return this.http
      .post<{ message: string }>(
        `${this.URL}/usuarios`,
        {
          Name: usuario.nombre,
          Email: usuario.email,
          Password: usuario.password,
        },
        this.httpOptions,
      )
      .pipe(catchError(this.handleError));
  }

  //ACTUALIZAR NOMBRE USUARIO
  updateUsuario(id: string, nombreNuevo: string): Observable<{ message: string }> {
    return this.http
      .put<{
        message: string;
      }>(`${this.URL}/usuarios/${id}`, { NombreNuevo: nombreNuevo }, this.httpOptions)
      .pipe(catchError(this.handleError));
  }

  //ELIMINAR USUARIO
  deleteUsuario(id: string): Observable<{ message: string }> {
    return this.http
      .delete<{ message: string }>(`${this.URL}/usuarios/${id}`)
      .pipe(catchError(this.handleError));
  }

  //SUBIR FOTO USUARIO
  uploadAvatar(id: string, archivo: File): Observable<{ url: string }> {
    const formData = new FormData();

    // Añado el archivo al FormData. El nombre 'archivo' DEBE coincidir con el parámetro (IFormFile archivo) del controlador de C#
    formData.append('archivo', archivo);

    // Hago el POST. IMPORTANTE: NO le paso this.httpOptions porque Angular necesita calcular automáticamente el Content-Type para archivos (multipart/form-data)
    return this.http
      .post<{
        url: string;
      }>(`${this.URL}/usuarios/${id}/avatar`, formData)
      .pipe(catchError(this.handleError));
  }

  //ACTUALIZAR CONTRASEÑA DE UN USUARIO
  updateContraseña(
    id: string,
    currentPassword: string,
    nuevaContraseña: string,
  ): Observable<{ message: string }> {
    return this.http
      .put<{
        message: string;
      }>(
        `${this.URL}/usuarios/password/${id}`,
        { CurrentPassword: currentPassword, NuevaPassword: nuevaContraseña },
        this.httpOptions,
      )
      .pipe(catchError(this.handleError));
  }

  //MANEJO DE ERRORES
  private handleError(error: HttpErrorResponse) {
    //extraigo mensaje de error en este orden: error simple, modelstate, message o genérico
    const backendError = error.error;
    const modelStateErrors = backendError?.errors
      ? Object.values(backendError.errors).flat().join(' | ')
      : '';
    const errorMessage =
      backendError?.error ||
      modelStateErrors ||
      backendError?.message ||
      'Error desconocido al procesar la solicitud';

    return throwError(() => new Error(errorMessage));
  }
}
