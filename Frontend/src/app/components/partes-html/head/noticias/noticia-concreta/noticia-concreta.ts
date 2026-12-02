import { Component, inject, signal } from '@angular/core';
import { RouterLink, ActivatedRoute } from '@angular/router';
import { NoticiasServices } from '../../../../../services/noticias';
import { Noticia } from '../../../../../interfaces/noticia';
import { Authentication } from '../../../../../services/authentication';
import { Router } from '@angular/router';

@Component({
  selector: 'app-noticia-concreta',
  imports: [RouterLink],
  templateUrl: './noticia-concreta.html',
  styleUrl: './noticia-concreta.css',
})
export class NoticiaConcreta {
  //inyecto el servicio de noticias para poder usarlo en el componente
  noticiasServices = inject(NoticiasServices);
  //inyecto el servicio de autenticación
  authService = inject(Authentication);
  //inyecto el router
  router = inject(Router);

  //creo un signal para almacenar la noticia concreta que se va a mostrar en la página
  noticia = signal<Noticia | null>(null);

  //inyecto el servicio ActivatedRoute para obtener el ID de la URL
  private route = inject(ActivatedRoute);

  //guardo el ID de la URL para mostrar la noticia
  private id = this.route.snapshot.paramMap.get('id') || '';

  //al iniciar el componente
  ngOnInit() {
    this.obtenerNoticiaConcreta(this.id);
  }

  //FUNCIONES DE NOTICIA CONCRETA

  /**
   * @function obtenerNoticiaConcreta
   * @description Obtiene una noticia específica desde NoticiasServices usando
   * su identificador y actualiza el signal noticia con el resultado.
   * @param {string} id Identificador de la noticia que se quiere consultar.
   * @returns {void} No devuelve ningún valor.
   */
  //función para buscar una noticia en concreto por su id
  obtenerNoticiaConcreta(id: string) {
    //llamo al servicio para obtener la noticia por su ID
    this.noticiasServices.getNoticia(id).subscribe({
      next: (data) => {
        //guardo la noticia concreta en el signal
        this.noticia.set(data);
      },
      //si hay error
      error: (error) => {
        //muestro el error por consola
        console.error('Error al obtener la noticia concreta:', error);
      },
    });
  }
}
