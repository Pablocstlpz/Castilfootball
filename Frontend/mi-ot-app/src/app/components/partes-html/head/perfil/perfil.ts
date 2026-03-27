import { Component, signal, inject, OnInit } from '@angular/core';
import { TitleCasePipe, DecimalPipe } from '@angular/common';
import { Router } from '@angular/router';
import { UsuariosServices } from '../../../../services/usuarios';
import { Authentication } from '../../../../services/authentication';

@Component({
  selector: 'app-perfil',
  standalone: true, // Asegúrate de tenerlo si usas standalone components
  imports: [TitleCasePipe, DecimalPipe],
  templateUrl: './perfil.html',
  styleUrl: './perfil.css',
})
export class Perfil implements OnInit {
  //inyecto el servicio de usuarios para poder obtener los datos del usuario
  private usuariosService = inject(UsuariosServices);
  //inyecto el servicio de autenticación para poder obtener el usuario en sesión
  private authService = inject(Authentication);
  //inyecto el router para poder redirigir al login si no hay un usuario en sesión
  private router = inject(Router);

  //signal para almacenar los datos del usuario en sesión
  usuario = signal<{
    id: string;
    nombre: string;
    puntos: number;
    porras: number;
    acertadas: number;
    falladas: number;
    nulas: number;
    posicionGeneral: number;
    imagenPerfil?: string;
  } | null>(null);

  //signal de precion que guarda la precision del usuario, se calcula como el porcentaje de aciertos sobre el total de porras
  precision = signal<number>(0);

  //al cargar el componente
  ngOnInit() {
    //obtengo los datos del usuario
    this.obtenerDatosUsuario();

    //calcular precision
    this.precision.set(
      this.usuario() && this.usuario()!.porras > 0
        ? (this.usuario()!.acertadas / this.usuario()!.porras) * 100
        : 0,
    );
  }

  obtenerDatosUsuario() {
    //obtengo el usuario de la sesion
    this.usuario.set(this.authService.obtenerUsuarioSesion());

    //si no hay un usuario en sesion, redirijo al login
    if (!this.usuario()) {
      this.router.navigate(['/login']);
    }
  }

  //FUNCIONES DEL PERFIL

  /**
   * @function subirFotoPerfil
   * @description Obtiene el archivo seleccionado por el usuario y llama a
   * UsuariosServices para subirlo al backend. Actualiza el signal para mostrar la foto.
   * @param {Event} event El evento del input file que contiene la imagen.
   * @returns {void} No devuelve ningun valor.
   */
  //funcion para subir la foto de perfil a la base de datos
  //funcion para subir la foto de perfil a la base de datos
  onFileSelected(event: Event) {
    console.log('🟢 1. Se ha detectado una selección de archivo.');

    //convierto el objetivo del evento a un input de HTML
    const input = event.target as HTMLInputElement;

    //verifico si el input realmente tiene archivos
    if (input.files && input.files.length > 0) {
      const archivo = input.files[0];
      console.log('🟢 2. Archivo capturado:', archivo.name, 'Tamaño:', archivo.size);

      console.log('🟢 3. Enviando la petición al backend de C#...');
      //llamo al método uploadAvatar
      this.usuariosService.uploadAvatar(this.usuario()!.id, archivo).subscribe({
        next: (data) => {
          console.log('🟢 4. ¡ÉXITO! Cloudinary respondió con esta URL:', data.url);

          //creo una copia del usuario actual y le añado la nueva URL
          const usuarioActualizado = this.usuario()!;
          usuarioActualizado.imagenPerfil = data.url;

          //guardo el usuario actualizado en el signal para que aparezca la foto
          this.usuario.set(usuarioActualizado);

          // actualizamos la sesion
          this.authService.guardarUsuarioSesion(
            usuarioActualizado.nombre,
            usuarioActualizado.id,
            usuarioActualizado.puntos,
            usuarioActualizado.porras,
            usuarioActualizado.acertadas,
            usuarioActualizado.falladas,
            usuarioActualizado.nulas,
            usuarioActualizado.posicionGeneral,
            usuarioActualizado.imagenPerfil,
          );
        },
        error: (error) => {
          console.error('🔴 4. ERROR DEL BACKEND:', error);
        },
      });

      // 🔥 EL TRUCO MAGICO: Limpiamos el input para que HTML nos deje volver a subir la misma foto si queremos
      input.value = '';
    } else {
      console.log('🟡 No se detectó ningún archivo dentro del input.');
    }
  }
}
