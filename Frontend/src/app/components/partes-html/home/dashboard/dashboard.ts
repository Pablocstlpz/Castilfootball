import { Component, inject, signal } from '@angular/core';
import { Authentication } from '../../../../services/authentication';
import { Router, RouterLink } from '@angular/router';
import { ClasificacionServices } from '../../../../services/clasificacion';
import { Equipo } from '../../../../interfaces/equipo';
import { TitleCasePipe } from '@angular/common';
import { NoticiasServices } from '../../../../services/noticias';
import { Noticia } from '../../../../interfaces/noticia';
import { PorrasServices } from '../../../../services/porra';
import { Porra } from '../../../../interfaces/porra';

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink, TitleCasePipe],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css',
})
export class Dashboard {
  private authService = inject(Authentication);

  private porraService = inject(PorrasServices);

  private router = inject(Router);

  usuario = signal<{
    id: string;
    nombre: string;
    puntos: number;
    posicionGeneral: number;
  } | null>(null);

  clasificacion = signal<Equipo[]>([]);

  noticias = signal<Noticia[]>([]);

  porrasUsuario = signal<Porra[]>([]);

  serviciosClasificacion = inject(ClasificacionServices);

  noticiasServices = inject(NoticiasServices);

  ngOnInit() {
    this.usuario.set(this.authService.obtenerUsuarioSesion());

    this.obtenerEquiposLiga();

    this.obtenerNoticias();

    this.obtenerPorrasUsuario();
  }

  //FUNCIONES DEL DASHBOARD

  /**
   * @description Obtiene la clasificación de la liga desde ClasificacionServices,
   * selecciona los primeros 5 equipos y actualiza el signal `clasificacion` para
   * mostrarlos en el dashboard. Si ocurre un error, lo registra en consola.
   */
  obtenerEquiposLiga() {
    this.serviciosClasificacion.getLiga().subscribe({
      next: (data) => {
        data = data.slice(0, 5);

        this.clasificacion.set(data);
      },
      error: (error) => {
        console.error('Error al obtener la clasificación de la liga:', error);
      },
    });
  }

  /**
   * @description Obtiene las noticias desde NoticiasServices, selecciona las
   * 2 más recientes y actualiza el signal noticias para mostrarlas en el
   * dashboard. Si ocurre un error, lo registra en consola.
   */
  obtenerNoticias() {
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

  /**
   * @description Obtiene las 3 porras más recientes del usuario que está logueado en la sesión
   * y las guarda en el signal `porrasUsuario` para mostrarlas en el dashboard.
   */
  obtenerPorrasUsuario() {
    this.porraService.getPorrasPorUsuario(this.usuario()!.id).subscribe({
      next: (data) => {
        data = data.sort(
          (a, b) => new Date(b.fechaPorra).getTime() - new Date(a.fechaPorra).getTime(),
        );
        data = data.slice(0, 3);

        this.porrasUsuario.set(data);
      },
      error: (error) => {
        console.error('Error al obtener las porras del usuario:', error);
      },
    });
  }
}
