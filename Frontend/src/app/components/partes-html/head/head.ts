import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink, Router, NavigationEnd } from '@angular/router';
import { Authentication } from '../../../services/authentication';
import { filter } from 'rxjs/operators';
import { RouterLinkActive } from '@angular/router';

@Component({
  selector: 'app-head',
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './head.html',
  styleUrl: './head.css',
})
export class Head implements OnInit {
  //inyectamos el servicio de autenticación para poder acceder a los datos del usuario logueado y mostrar su nombre en el header
  private authService = inject(Authentication);

  //inyectamos el servicio Router para poder redirigir al usuario a la página de login si no hay un usuario logueado o para cerrar sesión y redirigir al login
  private router = inject(Router);

  //estado local del usuario en sesión
  usuario = signal<{ id: string; nombre: string } | null>(null);

  //al cargar el componente
  ngOnInit(): void {
    //actualizo el usuario de la sesión para comprobar si sigue estando logueado
    this.actualizarUsuarioSesion();

    //el header no se destruye entre rutas,
    // refresco sesión en cada navegación
    this.router.events
      .pipe(filter((evento) => evento instanceof NavigationEnd))
      .subscribe(() => this.actualizarUsuarioSesion());
  }

  //FUNCIONES DEL HEADER

  /**
   * @function actualizarUsuarioSesion
   * @description Actualiza el signal del usuario con los datos de sesión
   * actuales obtenidos desde Authentication.
   * @returns {void} No devuelve ningún valor.
   */
  //función que comprueba si hay un usuario logueado
  actualizarUsuarioSesion(): void {
    this.usuario.set(this.authService.obtenerUsuarioSesion());
  }

  /**
   * @function logout
   * @description Cierra la sesión del usuario actual, limpia el estado local
   * del signal usuario y redirige a la ruta principal.
   * @returns {void} No devuelve ningún valor.
   */
  //función para cerrar sesión, que borra el usuario de la sesión y redirige al login
  logout() {
    this.authService.cerrarSesion();
    this.usuario.set(null);
    this.router.navigate(['/']);
  }
}
