import { Component, signal } from '@angular/core';
import { Usuario } from '../../interfaces/usuario';
import { UsuariosServices } from '../../services/usuarios';
import { inject } from '@angular/core';
import { TitleCasePipe, NgClass } from '@angular/common';
import { Authentication } from '../../services/authentication';
import { Router } from '@angular/router';

@Component({
  selector: 'app-ranking-general-jugadores',
  imports: [TitleCasePipe, NgClass],
  templateUrl: './ranking-general-jugadores.html',
  styleUrl: './ranking-general-jugadores.css',
})
export class RankingGeneralJugadores {
  //inyecto el servicio de usuarios para poder obtener el ranking de jugadores
  private usuariosService = inject(UsuariosServices);

  //inyecto el servicio de autenticación para poder obtener el usuario en sesión
  private authService = inject(Authentication);

  //inyecto el router para poder redirigir al login si no hay un usuario en sesión
  private router = inject(Router);

  //signal de ranking que es array de usuarios
  ranking = signal<Usuario[]>([]);

  //signal id usuario logueado
  idLogueado = signal<string>('');

  ngOnInit() {
    //guardo si hay un usuario en la sesion
    const usuario = this.authService.obtenerUsuarioSesion();

    //guardo el id del usuario logueado
    this.idLogueado.set(usuario!.id);

    //si no hay un usuario en la sesion, redirijo al login
    if (!usuario) {
      this.router.navigate(['/login']);
    }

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
