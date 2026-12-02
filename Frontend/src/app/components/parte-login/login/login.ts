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

  public userForm!: FormGroup;
  public hidePassword: boolean = true;

  private router = inject(Router);
  private usuarioServicios = inject(UsuariosServices);
  private authentication = inject(Authentication);

  constructor(private fb: FormBuilder) {
    this.userForm = this.fb.group({
      email: ['', [Validators.required, Validators.email]],
      password: ['', [Validators.required, Validators.minLength(8)]],
    });
  }

  get email() {
    return this.userForm.get('email') as FormControl;
  }
  get password() {
    return this.userForm.get('password') as FormControl;
  }

  ngOnInit(): void {
    this.comprobarUsuarioLogueado();
  }

  //rellena el formulario con una cuenta de prueba de la demo
  usarCuentaDemo(email: string): void {
    this.userForm.setValue({ email, password: this.demo.password });
  }

  onSubmit(): void {
    //se redirecciona al componente de login espera
    this.router.navigate(['/loginespera']);

    const email = this.userForm.value.email;
    const password = this.userForm.value.password;

    this.buscarUsuarioCorreo(email, password);
  }

  //FUNCIONES DEL LOGIN

  /**
   * @description Comprueba si existe un usuario en la sesión actual. Si hay un
   * usuario autenticado en sessionStorage, redirige a la ruta de acceso correcta
   * para evitar que vuelva a la pantalla de login.
   *
   */
  comprobarUsuarioLogueado() {
    const usuarioLocal = this.authentication.obtenerUsuarioSesion();
    if (usuarioLocal) {
      this.router.navigate(['/dashboard']);
    }
  }

  /**
   * @description Busca un usuario en el backend por su correo y contraseña.
   * Si el usuario existe y las credenciales son correctas, guarda la información del
   * usuario en sessionStorage y redirige al panel del usuario.
   * Si las credenciales son incorrectas o el usuario no existe,
   * redirige a la página de login fallido.
   *
   * @param {string} email - El correo del usuario.
   * @param {string} password - La contraseña del usuario.
   */
  buscarUsuarioCorreo(email: string, password: string) {
    this.usuarioServicios.getUsuarioCorreo(email, password).subscribe({
      next: (response) => {
        const nombreUsuario = response.nombre;
        const idUsuario = response.id;
        const puntosUsuario = response.puntos;
        const porrasUsuario = response.porras;
        const acertadasUsuario = response.acertadas;
        const falladasUsuario = response.falladas;
        const nulasUsuario = response.nulas;
        const posicionGeneralUsuario = response.posicionGeneral;
        const imagenPerfilUsuario = response.imagenPerfil;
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
        setTimeout(() => {
          this.router.navigate(['/dashboard']);
        }, 700); // Redirige después de 0,7 segundos
      },
      error: () => {
        setTimeout(() => {
          this.router.navigate(['/loginfallido']);
        }, 700); // Redirige después de 0,7 segundos
      },
    });
  }
}
