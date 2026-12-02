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
import { environment } from '../../../../environments/environments';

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
  //datos de la demo (cuentas de prueba); en desarrollo demo.activa es false
  protected readonly demo = environment.demo;

  //defino el formulario de login
  public userForm!: FormGroup;
  //defino la variable para mostrar o ocultar la contraseña
  public hidePassword: boolean = true;

  //inyectamos el servicio Router para poder redirigir al usuario a la página
  //de creación de un nuevo usuario cuando haga clic en el botón "Nuevo Usuario"
  private router = inject(Router);
  //Inyectamos el servicio UsuariosServices para poder utilizar sus métodos y
  //gestionar los usuarios desde este componente, como crear, actualizar o
  //eliminar usuarios.
  private usuarioServicios = inject(UsuariosServices);
  //Inyectamos el servicio Authentication para poder utilizar sus métodos y
  //gestionar la sesión del usuario desde este componente, como guardar,
  //recuperar o cerrar la sesión.
  private authentication = inject(Authentication);

  //Formulario
  constructor(private fb: FormBuilder) {
    this.userForm = this.fb.group({
      //parte de los usuarios y sus validaciones
      email: ['', [Validators.required, Validators.email]],
      password: ['', [Validators.required, Validators.minLength(8)]],
    });
  }

  /**getters */
  //getters del usuario
  get email() {
    return this.userForm.get('email') as FormControl;
  }
  get password() {
    return this.userForm.get('password') as FormControl;
  }

  //al cargar el componente
  ngOnInit(): void {
    //llamo a la función de comprobarUsuarioLogueado
    this.comprobarUsuarioLogueado();
  }

  //cuando se hace clic en registrar:
  //rellena el formulario con una cuenta de prueba de la demo
  usarCuentaDemo(email: string): void {
    this.userForm.setValue({ email, password: this.demo.password });
  }

  onSubmit(): void {
    //se redirecciona al componente de login espera
    this.router.navigate(['/loginespera']);

    //guardo el correo
    const email = this.userForm.value.email;
    //guardo la contraseña
    const password = this.userForm.value.password;

    //llamo a la función para buscar el usuario por correo y contraseña
    this.buscarUsuarioCorreo(email, password);
  }

  //FUNCIONES DEL LOGIN

  //función de comprobación de usuario logueado
  /**
   * @function comprobarUsuarioLogueado
   * @description Comprueba si existe un usuario en la sesión actual. Si hay un
   * usuario autenticado en sessionStorage, redirige a la ruta de acceso correcta
   * para evitar que vuelva a la pantalla de login.
   *
   * @returns {void} No devuelve ningún valor.
   */
  comprobarUsuarioLogueado() {
    //recojo de la sesión el usuario
    const usuarioLocal = this.authentication.obtenerUsuarioSesion();
    //si hay usuario (no es null)
    if (usuarioLocal) {
      //redirijo al dashboard si ya hay sesión activa
      this.router.navigate(['/dashboard']);
    }
  }

  //función de búsqueda de usuario por correo y contraseña
  /**
   * @function buscarUsuarioCorreo
   * @description Busca un usuario en el backend por su correo y contraseña.
   * Si el usuario existe y las credenciales son correctas, guarda la información del
   * usuario en sessionStorage y redirige al panel del usuario.
   * Si las credenciales son incorrectas o el usuario no existe,
   * redirige a la página de login fallido.
   *
   * @param {string} email - El correo del usuario.
   * @param {string} password - La contraseña del usuario.
   * @returns {void} No devuelve ningún valor.
   */
  buscarUsuarioCorreo(email: string, password: string) {
    //hago la petición al backend para obtener el usuario por correo y contraseña
    this.usuarioServicios.getUsuarioCorreo(email, password).subscribe({
      next: (response) => {
        //cojo el nombre de usuario de la respuesta del backend
        const nombreUsuario = response.nombre;
        //cojo el id de usuario de la respuesta del backend
        const idUsuario = response.id;
        //cojo las estadísticas del usuario de la respuesta del backend
        const puntosUsuario = response.puntos;
        //cojo las porras del usuario de la respuesta del backend
        const porrasUsuario = response.porras;
        //cojo las porras acertadas del usuario de la respuesta del backend
        const acertadasUsuario = response.acertadas;
        //cojo las porras falladas del usuario de la respuesta del backend
        const falladasUsuario = response.falladas;
        //cojo las porras nulas del usuario de la respuesta del backend
        const nulasUsuario = response.nulas;
        //cojo la posición general del usuario de la respuesta del backend
        const posicionGeneralUsuario = response.posicionGeneral;
        //cojo la url de la imagen de perfil del usuario de la respuesta del backend
        const imagenPerfilUsuario = response.imagenPerfil;
        //cojo el token JWT de la respuesta del backend
        const tokenUsuario = response.token;

        //guardo el usuario en el sessionStorage para poder usarlo en otros componentes
        this.authentication.guardarUsuarioSesion(
          nombreUsuario,
          idUsuario,
          puntosUsuario,
          porrasUsuario,
          acertadasUsuario,
          falladasUsuario,
          nulasUsuario,
          posicionGeneralUsuario,
          imagenPerfilUsuario,
          tokenUsuario,
        );
        //temporizo la redirección
        setTimeout(() => {
          //redirecciono al panel del usuario
          this.router.navigate(['/dashboard']);
        }, 700); // Redirige después de 0,7 segundos
      },
      //si hay un error
      error: () => {
        //temporizo la redirección
        setTimeout(() => {
          //redirecciono a la página de login de nuevo para que el usuario pueda intentarlo de nuevo
          this.router.navigate(['/loginfallido']);
        }, 700); // Redirige después de 0,7 segundos
      },
    });
  }
}
