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
  //inyecto el servicio de clasificación para poder obtener los datos del club y mostrarlos en el componente
  serviciosClasificacion = inject(ClasificacionServices);
  //inyecto el servicio de autenticación
  authService = inject(Authentication);
  //inyecto el router
  router = inject(Router);

  //creo signal de club
  club = signal<Club | null>(null);

  //inyecto el servicio ActivatedRoute para poder obtener el id del club de la ruta y usarlo para obtener los datos del club
  private route = inject(ActivatedRoute);

  //obtengo el id del club de la ruta, si no hay id se asigna una cadena vacía
  id = this.route.snapshot.paramMap.get('id') || '';

  //al cargar
  ngOnInit(): void {
    this.obtenerDatosEquipo(this.id);
  }

  //FUNCIONES DE EQUIPO

  //función que llama al método para obtener los datos del equipo del ID que se le pasa
  obtenerDatosEquipo(id: string) {
    //llamo al método getClub para obtener los datos del club y mostrarlos en el componente
    this.serviciosClasificacion.getClub(id).subscribe({
      next: (data) => {
        //guardo en el signal los datos del club recibidos
        this.club.set(data);
      },
      //si falla
      error: (error) => {
        //muestro mensaje por consola de error
        console.error('Error al obtener los datos del club:', error);
      },
    });
  }
}
