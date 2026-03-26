import { Component, signal } from '@angular/core';
import { Usuario } from '../../interfaces/usuario';
import { UsuariosServices } from '../../services/usuarios';
import { inject } from '@angular/core';
import { TitleCasePipe } from '@angular/common';

@Component({
  selector: 'app-ranking-general-jugadores',
  imports: [TitleCasePipe],
  templateUrl: './ranking-general-jugadores.html',
  styleUrl: './ranking-general-jugadores.css',
})
export class RankingGeneralJugadores {
  //inyecto el servicio de usuarios para poder obtener el ranking de jugadores
  private usuariosService = inject(UsuariosServices);

  //signal de ranking que es array de usuarios
  ranking = signal<Usuario[]>([]);

  ngOnInit() {
    //llamo a la función para obtener el ranking de jugadores al iniciar el componente
    this.obtenerRankingJugadores();
  }

  //FUNCIONES DEL RANKING GENERAL DE JUGADORES

  //funcion para obtener el ranking de jugadores desde el servicio de usuarios y almacenarlo en el signal
  obtenerRankingJugadores() {
    this.usuariosService.getUsuariosRanking().subscribe({
      next: (data) => {
        //guardo el ranking de jugadores en el signal
        this.ranking.set(data);
        console.log(this.ranking());
      },
      //si hay error
      error: (error) => {
        //muestro el error por consola
        console.error('Error al obtener el ranking de jugadores:', error);
      },
    });
  }
}
