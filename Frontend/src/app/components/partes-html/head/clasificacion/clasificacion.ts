import { Component, inject, signal } from '@angular/core';
import { ClasificacionServices } from '../../../../services/clasificacion';
import { Equipo } from '../../../../interfaces/equipo';
import { NgClass } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Authentication } from '../../../../services/authentication';
import { Router } from '@angular/router';

@Component({
  selector: 'app-clasificacion',
  imports: [NgClass, RouterLink],
  templateUrl: './clasificacion.html',
  styleUrl: './clasificacion.css',
})
export class Clasificacion {
  serviciosClasificacion = inject(ClasificacionServices);
  authService = inject(Authentication);
  router = inject(Router);

  clasificacion = signal<Equipo[]>([]);

  ngOnInit(): void {
    this.obtenerEquiposClasificacion();
  }

  //FUNCIONES DE CLASIFICACIÓN

  /**
   * @description Obtiene la clasificación completa de la liga desde
   * ClasificacionServices y actualiza el signal `clasificacion` para mostrarla
   * en el componente.
   */
  obtenerEquiposClasificacion() {
    this.serviciosClasificacion.getLiga().subscribe({
      next: (data) => {
        //la clasificación viene ya ordenada por puntos
        this.clasificacion.set(data);
      },
      error: (error) => {
        console.error('Error al obtener la clasificación de la liga:', error);
      },
    });
  }
}
