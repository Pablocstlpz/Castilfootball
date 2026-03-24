import { Component, inject } from '@angular/core';
import {
  FormBuilder,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatOptionModule } from '@angular/material/core';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';

import { Router, RouterLink } from '@angular/router';
import { UsuariosServices } from '../../../services/usuarios';
import { Authentication } from '../../../services/authentication';

@Component({
  selector: 'app-formulario',
  imports: [
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatIconModule,
    ReactiveFormsModule,
    MatOptionModule,
    MatSelectModule,
    RouterLink,
  ],
  templateUrl: './login.html',
  styleUrl: './login.css',
})
export class Login {
  public userForm!: FormGroup;
  public hidePassword: boolean = true; // Variable para controlar la visibilidad de la contraseña

  // Inyectamos el servicio Router para poder redirigir al usuario a la página de creación de un nuevo usuario cuando haga clic en el botón "Nuevo Usuario"
  private router = inject(Router); // Inyectamos el servicio Router para poder redirigir al usuario a la página de creación de un nuevo usuario cuando haga clic en el botón "Nuevo Usuario"
  private usuarioServicios = inject(UsuariosServices); // Inyectamos el servicio UsuariosServices para poder utilizar sus métodos y gestionar los usuarios desde este componente, como crear, actualizar o eliminar usuarios.
  private authentication = inject(Authentication); // Inyectamos el servicio Authentication para poder utilizar sus métodos y gestionar la sesión del usuario desde este componente, como guardar, recuperar o cerrar la sesión.

  //Formulario
  constructor(private fb: FormBuilder) {
    this.userForm = this.fb.group({
      //parte de los usuarios y sus validaciones
      email: ['', [Validators.required, Validators.email]],
      password: ['', [Validators.required, Validators.minLength(8)]],
    });
  }

  /**getter's */
  //getters del usuario
  get email() {
    return this.userForm.get('email') as FormControl;
  }
  get password() {
    return this.userForm.get('password') as FormControl;
  }

  ngOnInit(): void {
    const usuarioLocal = this.authentication.obtenerUsuarioSesion();
    if (usuarioLocal) {
      this.router.navigate(['/logincorrecto']);
    }
  }

  //cuando se da click a registrar:
  onSubmit(): void {
    this.router.navigate(['/loginespera']);

    //guardo el correo
    const email = this.userForm.value.email;
    //guardo la contraseña
    const password = this.userForm.value.password;

    //hago la peticion al backend para obtener el usuario por correo y contraseña
    this.usuarioServicios.getUsuarioCorreo(email, password).subscribe({
      next: (response) => {
        console.log(response);

        //cojo el nombre de usuario de la respuesta del backend
        const nombreUsuario = response.nombre;
        //cojo el id de usuario de la respuesta del backend
        const idUsuario = response.id;
        //cojo las estadisticas del usuario de la respuesta del backend
        const puntosUsuario = response.puntos;
        //cojo las porras del usuario de la respuesta del backend
        const porrasUsuario = response.porras;
        //cojo las porras acertadas del usuario de la respuesta del backend
        const acertadasUsuario = response.acertadas;
        //cojo las porras falladas del usuario de la respuesta del backend
        const falladasUsuario = response.falladas;
        //cojo las porras nulas del usuario de la respuesta del backend
        const nulasUsuario = response.nulas;
        //cojo la posicion semanal del usuario de la respuesta del backend
        const posicionSemanalUsuario = response.posicionSemanal;
        //cojo la posicion general del usuario de la respuesta del backend
        const posicionGeneralUsuario = response.posicionGeneral;

        //guardo el usuario en la sesionStorage para poder usarlo en otros componentes
        this.authentication.guardarUsuarioSesion(
          nombreUsuario,
          idUsuario,
          puntosUsuario,
          porrasUsuario,
          acertadasUsuario,
          falladasUsuario,
          nulasUsuario,
          posicionSemanalUsuario,
          posicionGeneralUsuario,
        );
        //temporizo la redireccion
        setTimeout(() => {
          //redirecciono a la pagina de inicio del operario
          this.router.navigate(['/dashboard']);
        }, 700); // Redirige después de 0,7 segundos
      },
      error: (error) => {
        //si hay un error, lo muestro por consola
        console.log(error);
        //temporizo la redireccion
        setTimeout(() => {
          //redirecciono a la pagina de login de nuevo para que el usuario pueda intentarlo de nuevo
          this.router.navigate(['/loginfallido']);
        }, 700); // Redirige después de 0,7 segundos
      },
    });
  }

  //resetea formulario
  onReset(): void {
    this.userForm.reset();
  }
}
