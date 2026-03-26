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
  //inyecto el servicio de autenticación para poder acceder a los datos del usuario logueado y mostrar su nombre y puntuación en el dashboard
  private authService = inject(Authentication);

  //inyecto el servicio Router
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

    //llamo a la funcion de obtener la clasificacion
    this.obtenerEquiposLiga();

    //llamo a la funcion de obtener las noticias
    this.obtenerNoticias();
  }

  //FUNCIONES DEL DASHBOARD

  /**
   * @function obtenerEquiposLiga
   * @description Obtiene la clasificacion de la liga desde ClasificacionServices,
   * selecciona los primeros 5 equipos y actualiza el signal clasificacion para
   * mostrarlos en el dashboard. Si ocurre un error, lo registra en consola.
   * @returns {void} No devuelve ningun valor.
   */
  //funcion para obtener los primeros 5 equipos de la clasificacion
  obtenerEquiposLiga() {
    //llamo al servcio y uso el metodo de obtener  la clasificacion
    this.serviciosClasificacion.getLiga().subscribe({
      next: (data) => {
        //guardo en data solo los primeros 5 equipos de la clasificacion para mostrar los en el dashboard
        data = data.slice(0, 5);

        //inserto en el signal de la clasificacion los datos obtenidos
        this.clasificacion.set(data);
      },
      //si hay un error
      error: (error) => {
        //lo muestro por consola
        console.error('Error al obtener la clasificación de la liga:', error);
      },
    });
  }

  /**
   * @function obtenerNoticias
   * @description Obtiene las noticias desde NoticiasServices, selecciona las
   * 2 mas recientes y actualiza el signal noticias para mostrarlas en el
   * dashboard. Si ocurre un error, lo registra en consola.
   * @returns {void} No devuelve ningun valor.
   */
  //funcion que obtiene 2 noticias para mostrarlas en el dashboard
  obtenerNoticias() {
    //cuando el componente se inicializa, llamamos al servicio para obtener las noticias y las almacenamos en el signal
    this.noticiasServices.getNoticias().subscribe({
      next: (data) => {
        //guardamos solo las 2 primeras noticias para mostrarlas en el dashboard
        data = data.slice(0, 2);
        //ordenamos las noticias por fecha de publicación
        data.sort(
          (a, b) => new Date(b.fechaPublicacion).getTime() - new Date(a.fechaPublicacion).getTime(),
        );
        //las inserto en el signal
        this.noticias.set(data);
      },
      //si hay un error
      error: (error) => {
        //lo muestro por consola
        console.error('Error al obtener las noticias:', error);
      },
    });
  }
}
