import { Component, signal, inject, OnInit } from '@angular/core';
import { Usuario } from '../../interfaces/usuario';
import { UsuariosServices } from '../../services/usuarios';
import { TitleCasePipe, NgClass } from '@angular/common';
import { Authentication } from '../../services/authentication';
import { Router } from '@angular/router';

@Component({
  selector: 'app-ranking-general-jugadores',
  imports: [TitleCasePipe, NgClass],
  templateUrl: './ranking-general-jugadores.html',
  styleUrl: './ranking-general-jugadores.css',
})
export class RankingGeneralJugadores implements OnInit {
  private usuariosService = inject(UsuariosServices);

  private authService = inject(Authentication);

  private router = inject(Router);

  ranking = signal<Usuario[]>([]);

  idLogueado = signal<string>('');

  ngOnInit() {
    const usuario = this.authService.obtenerUsuarioSesion();

    if (usuario) {
      this.idLogueado.set(usuario.id);
    }

    this.obtenerRankingJugadores();
  }

  //FUNCIONES DEL RANKING GENERAL DE JUGADORES

  //función para obtener el ranking de jugadores desde el servicio de usuarios y almacenarlo en el signal
  obtenerRankingJugadores() {
    this.usuariosService.getUsuariosRanking().subscribe({
      next: (data) => {
        // ordeno por "posicionGeneral" por si el backend lo devuelve desordenado
        const rankingOrdenado = data.sort((a, b) => a.posicionGeneral - b.posicionGeneral);

        this.ranking.set(rankingOrdenado);
      },
      error: (error) => {
        console.error('Error al obtener el ranking de jugadores:', error);
      },
    });
  }
}
