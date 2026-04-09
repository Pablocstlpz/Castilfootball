import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class Authentication {
  //GUARDAR USUARIO EN SESION
  guardarUsuarioSesion(
    nombre: string,
    id: string,
    puntos: number,
    porras: number,
    acertadas: number,
    falladas: number,
    nulas: number,
    posicionGeneral: number,
    imagenPerfil?: string,
    token?: string,
  ): void {
    //hacemos stringfy del objeto usario que pasemos para guardarlo en la sesionStorage
    const datosSesion = JSON.stringify({
      nombre,
      id,
      puntos,
      porras,
      acertadas,
      falladas,
      nulas,
      posicionGeneral,
      imagenPerfil,
      token,
    });
    sessionStorage.setItem('usuario_castilfootball', datosSesion);
  }

  //obtener usuario de la sesionStorage, puede devolver un string o null
  obtenerUsuarioSesion(): {
    nombre: string;
    id: string;
    puntos: number;
    porras: number;
    acertadas: number;
    falladas: number;
    nulas: number;
    posicionGeneral: number;
    imagenPerfil?: string;
    token?: string;
  } | null {
    //obtenemos el usuario de la sesionStorage
    const datosSesion = sessionStorage.getItem('usuario_castilfootball');

    //si hay algo en datosSesion
    if (datosSesion) {
      //lo parseo a json para poder usarlo como objeto
      return JSON.parse(datosSesion);
    } else {
      //si no hay nada guardado, devolvemos null
      return null;
    }
  }

  //obtener token de la sesionStorage, puede devolver string o null
  obtenerTokenSesion(): string | null {
    const usuarioSesion = this.obtenerUsuarioSesion();
    return usuarioSesion?.token ?? null;
  }

  //cerrar sesion
  cerrarSesion(): void {
    //elimino el usuario de la sesionStorage
    sessionStorage.removeItem('usuario_castilfootball');
  }
}
