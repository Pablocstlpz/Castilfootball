import { Component, inject, signal } from '@angular/core';
import { ClasificacionServices } from '../../services/clasificacion';
import { Equipo } from '../../interfaces/equipo';
import { NgStyle } from '@angular/common';

@Component({
  selector: 'app-clasificacion',
  imports: [NgStyle],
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
        const clasificacionNueva: Equipo[] = [];

        console.log(data);

        data.forEach((dato) => {
          const equipoNuevo: Equipo = {
            position: dato.position,
            playedGames: dato.playedGames,
            won: dato.won,
            draw: dato.draw,
            lost: dato.lost,
            points: dato.points,
            goalsFor: dato.goalsFor,
            goalsAgainst: dato.goalsAgainst,
            goalDifference: dato.goalDifference,
            team: {
              id: dato.team.id,
              name: dato.team.name,
              crest: dato.team.crest,
            },
          };

          clasificacionNueva.push(equipoNuevo);
        });

        this.clasificacion.set(clasificacionNueva);

        console.log(this.clasificacion());
      },
      error: (error) => {
        console.error('Error al obtener la clasificación de la liga:', error);
      },
    });
  }
}
