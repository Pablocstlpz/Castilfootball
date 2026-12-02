import { Component, inject, signal } from '@angular/core';
import { Club } from '../../../../../interfaces/club';
import { ClasificacionServices } from '../../../../../services/clasificacion';
import { ActivatedRoute } from '@angular/router';
import { Authentication } from '../../../../../services/authentication';
import { Router } from '@angular/router';

@Component({
  selector: 'app-equipo',
  imports: [],
  templateUrl: './equipo.html',
  styleUrl: './equipo.css',
})
export class Equipo {
  serviciosClasificacion = inject(ClasificacionServices);
  authService = inject(Authentication);
  router = inject(Router);

  club = signal<Club | null>(null);

  private route = inject(ActivatedRoute);

  id = this.route.snapshot.paramMap.get('id') || '';

  ngOnInit(): void {
    this.obtenerDatosEquipo(this.id);
  }

  //FUNCIONES DE EQUIPO

  //función que llama al método para obtener los datos del equipo del ID que se le pasa
  obtenerDatosEquipo(id: string) {
    this.serviciosClasificacion.getClub(id).subscribe({
      next: (data) => {
        this.club.set(data);
      },
      error: (error) => {
        console.error('Error al obtener los datos del club:', error);
      },
    });
  }
}
