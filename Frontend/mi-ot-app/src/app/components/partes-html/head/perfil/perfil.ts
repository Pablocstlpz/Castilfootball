import { Component, signal, inject, OnInit, computed } from '@angular/core'; // Importamos computed
import { TitleCasePipe, DecimalPipe } from '@angular/common';
import { Router } from '@angular/router';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { UsuariosServices } from '../../../../services/usuarios';
import { Authentication } from '../../../../services/authentication';
import Swal from 'sweetalert2';

@Component({
  selector: 'app-perfil',
  standalone: true,
  imports: [TitleCasePipe, DecimalPipe, MatSnackBarModule],
  templateUrl: './perfil.html',
  styleUrl: './perfil.css',
})
export class Perfil implements OnInit {
  private readonly passwordPolicyRegex = /^(?=.*[A-Z])(?=.*[^a-zA-Z0-9]).{8,}$/;

  //inyecto el servicio de usuarios para poder obtener los datos del usuario
  private usuariosService = inject(UsuariosServices);
  //inyecto el servicio de autenticación para poder obtener el usuario en sesión
  private authService = inject(Authentication);
  //inyecto el router para poder redirigir al login si no hay un usuario en sesión
  private router = inject(Router);
  //inyecto snackbar para avisos simples
  private snackBar = inject(MatSnackBar);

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

  // --- MEJORA: Usamos computed para que la precisión se recalcule SOLA si el usuario cambia ---
  precision = computed(() => {
    const u = this.usuario();
    if (u && u.porras > 0) {
      return (u.acertadas / u.porras) * 100;
    }
    return 0;
  });

  //al cargar el componente
  ngOnInit() {
    const sesionIniciada = this.authService.obtenerUsuarioSesion();

    if (sesionIniciada) {
      this.obtenerDatosUsuario(sesionIniciada.id);
    }
  }

  // --- MODIFICADO: Ahora pide los datos al backend para tener los puntos y posición reales ---
  obtenerDatosUsuario(id: string) {
    this.usuariosService.getUsuario(id).subscribe({
      next: (user) => {
        // Guardamos los datos frescos del servidor (con el ranking y puntos actualizados por el Trigger)
        this.usuario.set(user);

        // Recupero el token actual para no perder la autorización al refrescar la sesión
        const tokenActual = this.authService.obtenerTokenSesion() ?? undefined;

        // Actualizamos también la sesión local para que el resto de la app esté al día
        this.authService.guardarUsuarioSesion(
          user.nombre,
          user.id,
          user.puntos,
          user.porras,
          user.acertadas,
          user.falladas,
          user.nulas,
          user.posicionGeneral,
          user.imagenPerfil,
          tokenActual,
        );
      },
      error: (err) => {
        console.error('Error al refrescar datos del perfil:', err);
        // Si falla la red, al menos cargamos lo que tenemos en sesión
        this.usuario.set(this.authService.obtenerUsuarioSesion());
      },
    });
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
  onFileSelected(event: Event) {
    console.log('🟢 1. Se ha detectado una selección de archivo.');

    const input = event.target as HTMLInputElement;

    if (input.files && input.files.length > 0) {
      const archivo = input.files[0];
      console.log('🟢 2. Archivo capturado:', archivo.name, 'Tamaño:', archivo.size);

      console.log('🟢 3. Enviando la petición al backend de C#...');

      this.usuariosService.uploadAvatar(this.usuario()!.id, archivo).subscribe({
        next: (data) => {
          console.log('🟢 4. ¡ÉXITO! Cloudinary respondió con esta URL:', data.url);

          // Actualizamos el signal con la nueva URL (esto disparará el computed de precisión automáticamente si fuera necesario)
          this.usuario.update((prev) => (prev ? { ...prev, imagenPerfil: data.url } : null));

          // Actualizamos la sesión
          const u = this.usuario()!;
          // Recupero el token actual para no perder autorización al guardar cambios en sesión
          const tokenActual = this.authService.obtenerTokenSesion() ?? undefined;
          this.authService.guardarUsuarioSesion(
            u.nombre,
            u.id,
            u.puntos,
            u.porras,
            u.acertadas,
            u.falladas,
            u.nulas,
            u.posicionGeneral,
            u.imagenPerfil,
            tokenActual,
          );
        },
        error: (error) => {
          console.error('🔴 4. ERROR DEL BACKEND:', error);
        },
      });

      input.value = '';
    } else {
      console.log('🟡 No se detectó ningún archivo dentro del input.');
    }
  }

  //funcion para cambiar el nombre del usuario
  cambiarNombre(nombreNuevo: string) {
    //cojo el usuario de la sesion
    const usuarioSesion = this.usuario();
    //limpio espacios del nombre
    const nombreLimpio = nombreNuevo.trim();

    //si no hay usuario en sesion, corto la ejecucion
    if (!usuarioSesion) {
      return;
    }

    //si el nombre esta vacio, aviso al usuario
    if (!nombreLimpio) {
      this.snackBar.open('Debes introducir un nombre.', 'Cerrar', {
        duration: 3000,
        horizontalPosition: 'right',
        verticalPosition: 'top',
      });
      return;
    }

    //si el nombre es igual al actual, no hago la peticion
    if (nombreLimpio.toLowerCase() === usuarioSesion.nombre.toLowerCase()) {
      this.snackBar.open('El nuevo nombre es igual al actual.', 'Cerrar', {
        duration: 3000,
        horizontalPosition: 'right',
        verticalPosition: 'top',
      });
      return;
    }

    //variable que guarda el id
    const id = this.usuario()!.id;

    //llamo al servicio para actualizar el nombre
    this.usuariosService.updateUsuario(id, nombreLimpio).subscribe({
      next: () => {
        //actualizo el signal local
        this.usuario.update((prev) => (prev ? { ...prev, nombre: nombreLimpio } : prev));

        //actualizo la sesion local
        const usuarioActual = this.usuario()!;
        // Recupero el token actual para mantener la sesión autenticada
        const tokenActual = this.authService.obtenerTokenSesion() ?? undefined;
        this.authService.guardarUsuarioSesion(
          usuarioActual.nombre,
          usuarioActual.id,
          usuarioActual.puntos,
          usuarioActual.porras,
          usuarioActual.acertadas,
          usuarioActual.falladas,
          usuarioActual.nulas,
          usuarioActual.posicionGeneral,
          usuarioActual.imagenPerfil,
          tokenActual,
        );

        this.snackBar.open('Tu nombre se ha actualizado correctamente.', 'Cerrar', {
          duration: 3000,
          horizontalPosition: 'right',
          verticalPosition: 'top',
        });
      },
      error: (error) => {
        //si falla, muestro error
        console.error('Error al actualizar el nombre:', error);
        this.snackBar.open('No se pudo actualizar el nombre.', 'Cerrar', {
          duration: 3000,
          horizontalPosition: 'right',
          verticalPosition: 'top',
        });
      },
    });
  }

  //funcion para borrar cuenta
  eliminarCuenta() {
    Swal.fire({
      title: '¿Estás seguro?',
      text: 'Esta acción eliminará tu cuenta de forma permanente.',
      icon: 'warning',
      showCancelButton: true,
      confirmButtonColor: '#dc3545',
      cancelButtonColor: '#6c757d',
      confirmButtonText: 'Sí, borrar cuenta',
      cancelButtonText: 'Cancelar',
    }).then((resultado) => {
      if (!resultado.isConfirmed) {
        return;
      }

      this.usuariosService.deleteUsuario(this.usuario()!.id).subscribe({
        next: () => {
          Swal.fire({
            title: 'Cuenta eliminada',
            text: 'Tu cuenta se ha borrado correctamente.',
            icon: 'success',
            confirmButtonColor: '#dc3545',
          });
          this.authService.cerrarSesion();
          this.router.navigate(['/']);
        },
        error: (error) => {
          console.error('Error al eliminar la cuenta:', error);
          Swal.fire({
            title: 'Error',
            text: 'No se pudo eliminar la cuenta.',
            icon: 'error',
            confirmButtonColor: '#dc3545',
          });
        },
      });
    });
  }

  //funcion para actualizar contraseña de un usuario
  actualizarPassword(passwordActual: string, nuevaContraseña: string, confirmarContraseña: string) {
    const actualLimpia = passwordActual.trim();
    const nuevaLimpia = nuevaContraseña.trim();
    const confirmarLimpia = confirmarContraseña.trim();

    if (!actualLimpia) {
      Swal.fire({
        title: 'Contraseña actual requerida',
        text: 'Debes indicar tu contraseña actual para poder cambiarla.',
        icon: 'warning',
        confirmButtonColor: '#007bff',
      });
      return;
    }

    if (!this.passwordPolicyRegex.test(nuevaLimpia)) {
      Swal.fire({
        title: 'Contraseña inválida',
        text: 'La nueva contraseña debe tener al menos 8 caracteres, una mayúscula y un carácter especial.',
        icon: 'warning',
        confirmButtonColor: '#007bff',
      });
      return;
    }

    if (nuevaLimpia !== confirmarLimpia) {
      Swal.fire({
        title: 'Las contraseñas no coinciden',
        text: 'La confirmación debe ser igual a la nueva contraseña.',
        icon: 'warning',
        confirmButtonColor: '#007bff',
      });
      return;
    }

    this.usuariosService.updateContraseña(this.usuario()!.id, actualLimpia, nuevaLimpia).subscribe({
      next: () => {
        Swal.fire({
          title: 'Contraseña actualizada',
          text: 'Tu contraseña se ha actualizado correctamente.',
          icon: 'success',
          confirmButtonColor: '#007bff',
        });
        this.authService.cerrarSesion();
        this.router.navigate(['/login']);
      },
      error: (error) => {
        console.error('Error al actualizar la contraseña:', error);
        Swal.fire({
          title: 'Error',
          text: 'No se pudo actualizar la contraseña.',
          icon: 'error',
          confirmButtonColor: '#007bff',
        });
      },
    });
  }
}
