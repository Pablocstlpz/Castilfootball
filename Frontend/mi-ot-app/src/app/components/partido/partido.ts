import { Component, signal } from '@angular/core';
import { inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { JorndadaServices } from '../../services/jorndada';
import { Partido } from '../../interfaces/partido';
import { DatePipe } from '@angular/common';
import { MensajesServices } from '../../services/mensajes';
import { Mensaje } from '../../interfaces/mensaje';
import { Authentication } from '../../services/authentication';
import { Router } from '@angular/router';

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

  //inyectar el router
  private router = inject(Router);

  //definir una variable signal para almacenar los datos del partido
  partido = signal<Partido | null>(null);

  //definir una signal para almacenar los mensajes del chat del partido
  mensajes = signal<Mensaje[]>([]);

  //inyectar el servicio de mensajes para obtener y publicar mensajes en el chat
  private mensajesService = inject(MensajesServices);

  //inyectar el servicio de autenticación para obtener el usuario en sesión
  private authService = inject(Authentication);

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

    if (input && input.value.trim() !== '') {
      const nuevoMensaje: Mensaje = {
        id: '', // El ID será asignado por el backend
        partidoId: this.partido()!.id,
        usuarioId: usuarioSesion.id,
        nombreUsuario: usuarioSesion.nombre,
        imagenPerfil: usuarioSesion.imagenPerfil || '',
        texto: input.value.trim(),
        fecha: new Date().toISOString(),
      };

      this.mensajesService.addMensaje(nuevoMensaje).subscribe({
        next: (response) => {
          console.log(response.message);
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
