import { Component, inject, signal } from '@angular/core';
import { Authentication } from '../../../../services/authentication';
import { Router, RouterLink } from '@angular/router';
import { ClasificacionServices } from '../../../../services/clasificacion';
import { Equipo } from '../../../../interfaces/equipo';
import { TitleCasePipe } from '@angular/common';
import { NoticiasServices } from '../../../../services/noticias';
import { Noticia } from '../../../../interfaces/noticia';

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink, TitleCasePipe],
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

  //creo signal de la clasificacion de la liga para mostrarla en el dashboard
  clasificacion = signal<Equipo[]>([]);

  //creo un signal para almacenar las noticias que se van a mostrar en la página
  noticias = signal<Noticia[]>([]);

  //cargo la clasificacion de la liga
  serviciosClasificacion = inject(ClasificacionServices);

  //cargo las noticias para mostrarlas en el dashboard
  noticiasServices = inject(NoticiasServices);

  ngOnInit() {
    //guardo si hay un usuario en la sesion
    this.usuario.set(this.authService.obtenerUsuarioSesion());

    //si no hay un usuario en la sesion, redirijo al login
    if (!this.usuario()) {
      this.router.navigate(['/login']);
    }

    //llamo al método getLiga para obtener la clasificación de la liga y mostrarla en el componente
    this.serviciosClasificacion.getLiga().subscribe({
      next: (data) => {
        //guardo en data solo los primeros 5 equipos de la clasificacion para mostrar los en el dashboard
        data = data.slice(0, 5);

        this.clasificacion.set(data);

        console.log(this.clasificacion());
      },
      error: (error) => {
        console.error('Error al obtener la clasificación de la liga:', error);
      },
    });

    //cuando el componente se inicializa, llamamos al servicio para obtener las noticias y las almacenamos en el signal
    this.noticiasServices.getNoticias().subscribe({
      next: (data) => {
        data.sort(
          (a, b) => new Date(b.fechaPublicacion).getTime() - new Date(a.fechaPublicacion).getTime(),
        );
        data = data.slice(0, 2);
        this.noticias.set(data);
      },
      error: (error) => {
        console.error('Error al obtener las noticias:', error);
      },
    });
  }
}
