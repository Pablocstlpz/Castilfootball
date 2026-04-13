import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class Authentication {
  //decodifico payload de JWT (base64url) para leer claim exp
  private decodificarPayloadJwt(token: string): { exp?: number } | null {
    try {
      const partes = token.split('.');
      if (partes.length < 2) return null;

      const payloadBase64Url = partes[1];
      const payloadBase64 = payloadBase64Url.replace(/-/g, '+').replace(/_/g, '/');
      const padding = '='.repeat((4 - (payloadBase64.length % 4)) % 4);
      const payloadJson = atob(payloadBase64 + padding);

      return JSON.parse(payloadJson);
    } catch {
      return null;
    }
  }

  //compruebo si el JWT está expirado según claim exp
  private tokenExpirado(token: string): boolean {
    const payload = this.decodificarPayloadJwt(token);
    if (!payload?.exp) return true;

    const ahoraUnix = Math.floor(Date.now() / 1000);
    return payload.exp <= ahoraUnix;
  }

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
    if (!datosSesion) {
      //si no hay nada guardado, devolvemos null
      return null;
    }

    //lo parseo a json para poder usarlo como objeto
    const usuarioSesion = JSON.parse(datosSesion);

    //si no hay token, no considero sesión autenticada
    if (!usuarioSesion?.token) {
      this.cerrarSesion();
      return null;
    }

    //si el token expiró, cierro sesión automáticamente
    if (this.tokenExpirado(usuarioSesion.token)) {
      this.cerrarSesion();
      return null;
    }

    return usuarioSesion;
  }

  //obtener token de la sesionStorage, puede devolver string o null
  obtenerTokenSesion(): string | null {
    const usuarioSesion = this.obtenerUsuarioSesion();
    return usuarioSesion?.token ?? null;
  }

  //compruebo si la sesión actual está autenticada y vigente
  haySesionActiva(): boolean {
    return this.obtenerTokenSesion() !== null;
  }

  //cerrar sesion
  cerrarSesion(): void {
    //elimino el usuario de la sesionStorage
    sessionStorage.removeItem('usuario_castilfootball');
  }
}
