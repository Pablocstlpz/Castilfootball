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
  noticiasServices = inject(NoticiasServices);
  authService = inject(Authentication);
  router = inject(Router);

  noticias = signal<Noticia[]>([]);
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

  ngOnInit() {
    this.obtenerNoticias();
  }

  //FUNCIONES DE NOTICIAS
  /**
   * @description Obtiene las noticias desde NoticiasServices, las ordena por
   * fecha de publicación de más reciente a más antigua y actualiza el signal
   * noticias para mostrarlas en la vista.
   */
  obtenerNoticias() {
    this.noticiasServices.getNoticias().subscribe({
      next: (data) => {
        data.sort(
          (a, b) => new Date(b.fechaPublicacion).getTime() - new Date(a.fechaPublicacion).getTime(),
        );
        this.noticias.set(data);
        this.cargando.set(false);
      },
      error: (error) => {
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
