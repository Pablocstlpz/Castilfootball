import { Component, signal } from '@angular/core';
import { inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { JornadaServices } from '../../services/jornada';
import { Partido } from '../../interfaces/partido';
import { DatePipe } from '@angular/common';
import { MensajesServices } from '../../services/mensajes';
import { Mensaje } from '../../interfaces/mensaje';
import { Authentication } from '../../services/authentication';
import { Router } from '@angular/router';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';

@Component({
  selector: 'app-partido',
  imports: [DatePipe, RouterLink, MatSnackBarModule],
  templateUrl: './partido.html',
  styleUrl: './partido.css',
})
export class PartidoTS {
  //coger el id del partido de la URL
  private route = inject(ActivatedRoute);

  //inyectar el servicio de jornada para obtener los datos del partido
  private jornadaService = inject(JornadaServices);

  //inyectar el router
  private router = inject(Router);

  //definir una variable signal para almacenar los datos del partido
  partido = signal<Partido | null>(null);
  //true si la API no encuentra el partido
  noEncontrado = signal(false);

  //definir una signal para almacenar los mensajes del chat del partido
  mensajes = signal<Mensaje[]>([]);

  //inyectar el servicio de mensajes para obtener y publicar mensajes en el chat
  private mensajesService = inject(MensajesServices);

  //inyectar el servicio de autenticación para obtener el usuario en sesión
  private authService = inject(Authentication);
  //inyectar snackBar para avisos al usuario
  private snackBar = inject(MatSnackBar);

  //al iniciar el componente
  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id');

    if (id) {
      //llamar a la función para obtener los datos del partido por su id
      this.obtenerPartido(id);
      //llamar a la función para obtener los mensajes del chat del partido
      this.obtenerMensajes(parseInt(id));
    }
  }

  //función para obtener los datos del partido por su id
  //se pide el partido por id: antes se buscaba solo en la jornada actual y los partidos
  //de otras jornadas (por ejemplo, desde "Mis porras") se quedaban en blanco
  obtenerPartido(id: string) {
    this.jornadaService.getPartido(id).subscribe({
      next: (partido) => this.partido.set(partido),
      error: () => this.noEncontrado.set(true),
    });
  }

  //obtener todos los comentarios de un partido
  obtenerMensajes(partidoId: number) {
    this.mensajesService.getMensajesPorPartido(partidoId).subscribe({
      next: (mensajes) => {
        //actualizar la signal con los mensajes obtenidos
        this.mensajes.set(mensajes);
      },
      error: (error) => {
        console.error('Error al obtener los mensajes del partido:', error);
      },
    });
  }

  //función para publicar un comentario en el chat del partido
  publicarComentario() {
    const usuarioSesion = this.authService.obtenerUsuarioSesion();

    if (!usuarioSesion) {
      console.error('No se puede publicar un comentario sin un usuario en sesión.');
      return;
    }

    const input = document.getElementById('comentarioInput') as HTMLTextAreaElement;

    const nuevoMensaje = input?.value.trim() ?? '';

    if (!nuevoMensaje) {
      this.snackBar.open('El comentario no puede estar vacío.', 'Cerrar', {
        duration: 3000,
        horizontalPosition: 'right',
        verticalPosition: 'top',
      });
      return;
    }

    if (nuevoMensaje.length > 500) {
      this.snackBar.open('El comentario no puede tener más de 500 caracteres.', 'Cerrar', {
        duration: 3500,
        horizontalPosition: 'right',
        verticalPosition: 'top',
      });
      return;
    }

    if (input) {
      this.mensajesService.addMensaje(nuevoMensaje, this.partido()!.id).subscribe({
        next: () => {
          //actualizar la lista de mensajes para incluir el nuevo mensaje
          this.obtenerMensajes(this.partido()!.id);
        },
        error: (error) => {
          console.error('Error al publicar el mensaje:', error);
        },
      });

      input.value = '';
    }
  }
}
