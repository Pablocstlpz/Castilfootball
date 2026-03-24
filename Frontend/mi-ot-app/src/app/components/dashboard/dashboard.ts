import { Component, inject, signal } from '@angular/core';
import { Authentication } from '../../services/authentication';
import { Router } from '@angular/router';

@Component({
  selector: 'app-dashboard',
  imports: [],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css',
})
export class Dashboard {
  // Inyectamos el servicio de autenticación para poder acceder a los datos del usuario logueado y mostrar su nombre y puntuación en el dashboard
  private authService = inject(Authentication);

  // Inyectamos el servicio Router para poder redirigir al usuario a la página de login si no hay un usuario logueado
  private router = inject(Router);

  //creo usuario signal
  usuario = signal<{
    id: string;
    nombre: string;
    puntos: number;
    posicionGeneral: number;
    posicionSemanal: number;
  } | null>(null);

  ngOnInit() {
    //guardo si hay un usuario en la sesion
    this.usuario.set(this.authService.obtenerUsuarioSesion());

    //si no hay un usuario en la sesion, redirijo al login
    if (!this.usuario()) {
      this.router.navigate(['/login']);
    }
  }
}
