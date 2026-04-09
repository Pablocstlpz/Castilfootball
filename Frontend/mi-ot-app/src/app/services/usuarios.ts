import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Usuario } from '../interfaces/usuario';
import { Authentication } from './authentication';

import { catchError, map, Observable, throwError } from 'rxjs';

import { environment } from '../../environments/enviroments';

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
  //defino la URL base de la API para las peticiones relacionadas con los usuarios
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
  //inyecto authentication para leer el token JWT de sesión
  private authentication = inject(Authentication);

  //creo opciones HTTP con token para endpoints protegidos
  private getAuthOptions(withJsonContent: boolean = true) {
    let headers = new HttpHeaders();
    const token = this.authentication.obtenerTokenSesion();

    if (withJsonContent) {
      headers = headers.set('Content-Type', 'application/json');
    }

    if (token) {
      headers = headers.set('Authorization', `Bearer ${token}`);
    }

    return { headers };
  }

  //OBTENER USUARIOS
  getUsuarios(): Observable<Usuario[]> {
    // El método getUsuarios devuelve un Observable que emitirá un array de objetos Usuario. Este método se encarga de realizar una petición GET al endpoint correspondiente para obtener la lista de usuarios.
    return this.http.get<Usuario[]>(`${this.URL}/usuarios`).pipe(
      map((response) => response), // Aseguramos que la respuesta se trate como un array de Usuario
      catchError(this.handleError),
    );
  }

  //OBTENER USUARIO RANKING
  getUsuariosRanking(): Observable<Usuario[]> {
    // El método getUsuariosRanking devuelve un Observable que emitirá un array de objetos Usuario. Este método se encarga de realizar una petición GET al endpoint correspondiente para obtener la lista de usuarios.
    return this.http.get<Usuario[]>(`${this.URL}/usuarios/ranking`).pipe(
      map((response) => response), // Aseguramos que la respuesta se trate como un array de Usuario
      catchError(this.handleError),
    );
  }

  //OBTENER USUARIO POR ID
  getUsuario(id: string): Observable<Usuario> {
    return this.http.get<Usuario>(`${this.URL}/usuarios/${id}`, this.getAuthOptions()).pipe(
      map((response) => response), // Aseguramos que la respuesta se trate como un objeto Usuario
      catchError(this.handleError),
    );
  }

  //OBTENER USUARIO POR CORREO
  getUsuarioCorreo(email: string, password: string): Observable<LoginResponse> {
    return this.http
      .post<LoginResponse>(`${this.URL}/usuarios/login`, { email: email, password: password })
      .pipe(
        map((response) => response), // Aseguramos que la respuesta se trate como un objeto Usuario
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
      }>(`${this.URL}/usuarios/${id}`, { NombreNuevo: nombreNuevo }, this.getAuthOptions())
      .pipe(catchError(this.handleError));
  }

  //ELIMINAR USUARIO
  deleteUsuario(id: string): Observable<{ message: string }> {
    return this.http
      .delete<{ message: string }>(`${this.URL}/usuarios/${id}`, this.getAuthOptions())
      .pipe(catchError(this.handleError));
  }

  //ELIMINAR USUARIO POR CORREO
  deleteUsuarioCorreo(correo: string): Observable<{ message: string }> {
    return this.http
      .delete<{ message: string }>(`${this.URL}/usuarios/correo/${correo}`, this.httpOptions)
      .pipe(catchError(this.handleError));
  }

  //SUBIR FOTO USUARIO
  uploadAvatar(id: string, archivo: File): Observable<{ url: string }> {
    // Creo un objeto FormData, que es el formato estándar HTML para enviar archivos por internet
    const formData = new FormData();

    // Añado el archivo al FormData. El nombre 'archivo' DEBE coincidir con el parámetro (IFormFile archivo) de tu controlador C#
    formData.append('archivo', archivo);

    // Hago el POST. IMPORTANTE: NO le paso this.httpOptions porque Angular necesita calcular automáticamente el Content-Type para archivos (multipart/form-data)
    return this.http
      .post<{
        url: string;
      }>(`${this.URL}/usuarios/${id}/avatar`, formData, this.getAuthOptions(false))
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
        this.getAuthOptions(),
      )
      .pipe(catchError(this.handleError));
  }

  //MANEJO DE ERRORES
  private handleError(error: HttpErrorResponse) {
    //muestro el error por consola
    console.log(error);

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

    //devuelvo un Observable que emite un error con el mensaje extraído
    return throwError(() => new Error(errorMessage));
  }
}
