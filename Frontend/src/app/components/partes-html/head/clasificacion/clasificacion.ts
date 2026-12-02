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
  //inyecto los servicios necesarios para obtener la clasificación de la liga
  serviciosClasificacion = inject(ClasificacionServices);
  //inyecto el servicio de autenticación
  authService = inject(Authentication);
  //inyecto el router
  router = inject(Router);

  //creo signal de array de equipos para almacenarlos
  clasificacion = signal<Equipo[]>([]);

  //al cargar el documento
  ngOnInit(): void {
    this.obtenerEquiposClasificacion();
  }

  //FUNCIONES DE CLASIFICACIÓN

  /**
   * @function obtenerEquiposClasificacion
   * @description Obtiene la clasificación completa de la liga desde
   * ClasificacionServices y actualiza el signal `clasificacion` para mostrarla
   * en el componente.
   * @returns {void} No devuelve ningún valor.
   */
  //función para obtener la clasificación de la liga
  obtenerEquiposClasificacion() {
    //llamo al método getLiga para obtener la clasificación de la liga y mostrarla en el componente
    this.serviciosClasificacion.getLiga().subscribe({
      next: (data) => {
        //guardo la clasificación de la liga en el signal,
        //viene ordenada ya por puntos
        this.clasificacion.set(data);
      },
      //si hay error
      error: (error) => {
        //muestro el error por consola
        console.error('Error al obtener la clasificación de la liga:', error);
      },
    });
  }
}
