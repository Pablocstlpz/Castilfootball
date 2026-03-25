import { Component, inject, signal } from '@angular/core';
import { ClasificacionServices } from '../../../../services/clasificacion';
import { Equipo } from '../../../../interfaces/equipo';
import { NgClass } from '@angular/common';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-clasificacion',
  imports: [NgClass, RouterLink],
  templateUrl: './clasificacion.html',
  styleUrl: './clasificacion.css',
})
export class Clasificacion {
  //inyecto los servicios necesarios para obtener la clasificación de la liga
  serviciosClasificacion = inject(ClasificacionServices);

  clasificacion = signal<Equipo[]>([]);

  ngOnInit(): void {
    //llamo al método getLiga para obtener la clasificación de la liga y mostrarla en el componente
    this.serviciosClasificacion.getLiga().subscribe({
      next: (data) => {
        this.clasificacion.set(data);
        console.log(this.clasificacion());
      },
      error: (error) => {
        console.error('Error al obtener la clasificación de la liga:', error);
      },
    });
  }
}
