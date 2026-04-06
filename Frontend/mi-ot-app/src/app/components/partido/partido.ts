import { Component, signal } from '@angular/core';
import { inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { JorndadaServices } from '../../services/jorndada';
import { Partido } from '../../interfaces/partido';
import { DatePipe } from '@angular/common';

// HACER TODO EL NEGOCIO DE LOS CHATS

@Component({
  selector: 'app-partido',
  imports: [DatePipe, RouterLink],
  templateUrl: './partido.html',
  styleUrl: './partido.css',
})
export class PartidoTS {
  //coger el id del partido de la URL
  private route = inject(ActivatedRoute);

  //inyectar el servicio de jornada para obtener los datos del partido
  private jornadaService = inject(JorndadaServices);

  //definir una variable signal para almacenar los datos del partido
  partido = signal<Partido | null>(null);

  //al iniciar el componente
  ngOnInit() {
    //coger el id del partido de la URL
    const id = this.route.snapshot.paramMap.get('id');

    if (id) {
      //llamar a la función para obtener los datos del partido por su id
      this.obtenerPartido(id);
    }
  }

  //función para obtener los datos del partido por su id
  obtenerPartido(id: string) {
    this.jornadaService.getJornadaActual().subscribe({
      next: (data) => {
        //buscar el partido con el id correspondiente en la jornada actual
        const partidoEncontrado = data.find((partido) => partido.id === parseInt(id));

        if (partidoEncontrado) {
          //si se encuentra el partido, guardarlo en la variable
          this.partido.set(partidoEncontrado);
        } else {
          //si no se encuentra el partido, mostrar un mensaje por consola
          console.error(`Partido con id ${id} no encontrado en la jornada actual.`);
        }
      },
      error: (error) => {
        //si hay un error al obtener la jornada actual, mostrarlo por consola
        console.error('Error al obtener la jornada actual:', error);
      },
    });
  }
}
