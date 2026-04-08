import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { NoticiasServices } from '../../../../services/noticias';
import { Noticia } from '../../../../interfaces/noticia';
import { Authentication } from '../../../../services/authentication';
import { Router } from '@angular/router';

@Component({
  selector: 'app-noticias',
  imports: [RouterLink],
  templateUrl: './noticias.html',
  styleUrl: './noticias.css',
})
export class Noticias {
  //inyectamos el servicio de noticias para poder usarlo en el componente
  noticiasServices = inject(NoticiasServices);
  //inyectamos el servicio de autenticación
  authService = inject(Authentication);
  //inyectamos el router
  router = inject(Router);

  //creo un signal para almacenar las noticias que se van a mostrar en la página
  noticias = signal<Noticia[]>([]);

  //cuando carga el componente
  ngOnInit() {
    this.obtenerNoticias();
  }

  //FUNCIONES DE NOTICIAS
  /**
   * @function obtenerNoticias
   * @description Obtiene las noticias desde NoticiasServices, las ordena por
   * fecha de publicacion de mas reciente a mas antigua y actualiza el signal
   * noticias para mostrarlas en la vista.
   * @returns {void} No devuelve ningun valor.
   */
  //funcion que obtiene las noticias desde el servicio de noticias y las almacena en el signal
  obtenerNoticias() {
    //cuando el componente se inicializa, llamamos al servicio para obtener las noticias y las almacenamos en el signal
    this.noticiasServices.getNoticias().subscribe({
      next: (data) => {
        //ordenamos las noticias por fecha de publicacion, mostrando primero las mas recientes
        data.sort(
          (a, b) => new Date(b.fechaPublicacion).getTime() - new Date(a.fechaPublicacion).getTime(),
        );
        //las guardo en el signal
        this.noticias.set(data);
      },
      //si hay error
      error: (error) => {
        //muestro el error por consola
        console.error('Error al obtener las noticias:', error);
      },
    });
  }
}
