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
  private authService = inject(Authentication);

  private router = inject(Router);

  //estado local del usuario en sesión
  usuario = signal<{ id: string; nombre: string } | null>(null);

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
   * @description Actualiza el signal del usuario con los datos de sesión
   * actuales obtenidos desde Authentication.
   */
  actualizarUsuarioSesion(): void {
    this.usuario.set(this.authService.obtenerUsuarioSesion());
  }

  /**
   * @description Cierra la sesión del usuario actual, limpia el estado local
   * del signal usuario y redirige a la ruta principal.
   */
  logout() {
    this.authService.cerrarSesion();
    this.usuario.set(null);
    this.router.navigate(['/']);
  }
}
