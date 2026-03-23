import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class Authentication {
  
  //guardar usuario en la sesionStorage
  guardarUsuarioSesion(nombre: string, id: string): void {
    //hacemos stringfy del objeto usario que pasemos para guardarlo en la sesionStorage
    const nombreTexto = JSON.stringify({ nombre, id });
    sessionStorage.setItem('usuario_castilfootball', nombreTexto);
  }

  //obtener usuario de la sesionStorage, puede devolver un string o null
  obtenerUsuarioSesion(): { nombre: string, id: string } | null {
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

  //cerrar sesion
  cerrarSesion(): void {
    //elimino el usuario de la sesionStorage
    sessionStorage.removeItem('usuario_castilfootball');
  }
  
}
