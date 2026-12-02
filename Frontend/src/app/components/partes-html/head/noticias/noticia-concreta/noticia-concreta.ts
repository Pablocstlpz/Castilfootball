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
  noticiasServices = inject(NoticiasServices);
  authService = inject(Authentication);
  router = inject(Router);

  noticia = signal<Noticia | null>(null);

  private route = inject(ActivatedRoute);

  private id = this.route.snapshot.paramMap.get('id') || '';

  ngOnInit() {
    this.obtenerNoticiaConcreta(this.id);
  }

  //FUNCIONES DE NOTICIA CONCRETA

  /**
   * @description Obtiene una noticia específica desde NoticiasServices usando
   * su identificador y actualiza el signal noticia con el resultado.
   * @param {string} id Identificador de la noticia que se quiere consultar.
   */
  obtenerNoticiaConcreta(id: string) {
    this.noticiasServices.getNoticia(id).subscribe({
      next: (data) => {
        this.noticia.set(data);
      },
      error: (error) => {
        console.error('Error al obtener la noticia concreta:', error);
      },
    });
  }
}
