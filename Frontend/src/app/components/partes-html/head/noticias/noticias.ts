import { Component, computed, inject, signal } from '@angular/core';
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
  //signal para controlar el filtro seleccionado en el select
  categoriaFiltro = signal('todas');
  //signal para diferenciar carga inicial de una lista vacía por filtro
  cargando = signal(true);

  noticiasFiltradas = computed(() => {
    const filtro = this.normalizarTexto(this.categoriaFiltro());
    const lista = this.noticias();

    if (filtro === 'todas') {
      return lista;
    }

    return lista.filter((noticia) => this.normalizarTexto(noticia.categoria) === filtro);
  });

  //cuando carga el componente
  ngOnInit() {
    this.obtenerNoticias();
  }

  //FUNCIONES DE NOTICIAS
  /**
   * @function obtenerNoticias
   * @description Obtiene las noticias desde NoticiasServices, las ordena por
   * fecha de publicación de más reciente a más antigua y actualiza el signal
   * noticias para mostrarlas en la vista.
   * @returns {void} No devuelve ningún valor.
   */
  //función que obtiene las noticias desde el servicio de noticias y las almacena en el signal
  obtenerNoticias() {
    //cuando el componente se inicializa, llamamos al servicio para obtener las noticias y las almacenamos en el signal
    this.noticiasServices.getNoticias().subscribe({
      next: (data) => {
        //ordenamos las noticias por fecha de publicación, mostrando primero las más recientes
        data.sort(
          (a, b) => new Date(b.fechaPublicacion).getTime() - new Date(a.fechaPublicacion).getTime(),
        );
        //las guardo en el signal
        this.noticias.set(data);
        this.cargando.set(false);
      },
      //si hay error
      error: (error) => {
        //muestro el error por consola
        console.error('Error al obtener las noticias:', error);
        this.cargando.set(false);
      },
    });
  }

  cambiarCategoria(event: Event) {
    const select = event.target as HTMLSelectElement;
    this.categoriaFiltro.set(select.value);
  }

  private normalizarTexto(texto: string): string {
    return texto
      .toLowerCase()
      .normalize('NFD')
      .replace(/[\u0300-\u036f]/g, '')
      .trim();
  }
}
