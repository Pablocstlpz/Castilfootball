import { Component, inject, signal } from '@angular/core';
import { JorndadaServices } from '../../services/jorndada';
import { Partido } from '../../interfaces/partido';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';

// HACER TODO EL NEGOCIO DE LAS PORRAS

@Component({
  selector: 'app-la-jornada',
  imports: [DatePipe, RouterLink],
  templateUrl: './la-jornada.html',
  styleUrl: './la-jornada.css',
})
export class LaJornada {
  //inyecto los servicios de jornada para obtener los datos de la jornada actual
  private jornadaService = inject(JorndadaServices);

  //defino un signal para almacenar cuando haya respuestas
  laJornada = signal<Partido[] | null>(null);

  //al iniciar el componente
  ngOnInit() {
    //llamo a la funcion para obtener la jornada actual
    this.obtenerJornadaActual();
  }

  //creo funcion para averiguar la jornada actual
  obtenerJornadaActual() {
    this.jornadaService.getJornadaActual().subscribe({
      next: (data) => {
        //cuando recibo los datos, los guardo en el signal
        this.laJornada.set(data);

        console.log(this.laJornada());
      },
      error: (error) => {
        //si hay un error, lo muestro por consola
        console.error('Error al obtener la jornada actual:', error);
      },
    });
  }

  //creo funcion para buscar otra jornada por su número de jornada
  buscarJornada(matchday: string) {
    this.jornadaService.getJornada(matchday).subscribe({
      next: (data) => {
        //cuando recibo los datos, los guardo en el signal
        this.laJornada.set(data);

        console.log(this.laJornada());
      },
      error: (error) => {
        //si hay un error, lo muestro por consola
        console.error(`Error al obtener la jornada ${matchday}:`, error);
      },
    });
  }
}
