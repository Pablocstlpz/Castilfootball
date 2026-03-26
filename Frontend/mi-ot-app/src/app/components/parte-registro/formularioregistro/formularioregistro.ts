import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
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

import { Router } from '@angular/router';
import { Usuario } from '../../../interfaces/usuario';
import { UsuariosServices } from '../../../services/usuarios';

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
  templateUrl: './formularioregistro.html',
  styleUrl: './formularioregistro.css',
})
export class Registro {
  //defino el formulario de registro
  public userForm!: FormGroup;
  //defino la variable para mostrar o ocultar la contraseña
  public hidePassword: boolean = true;

  //inyecto servicio de router
  private router = inject(Router);
  //inyecto servicio de usuarios para usar sus metodos
  private usuarioServicios = inject(UsuariosServices); // Inyectamos el servicio UsuariosServices para poder utilizar sus métodos y gestionar los usuarios desde este componente, como crear, actualizar o eliminar usuarios.

  //Formulario
  constructor(private fb: FormBuilder) {
    this.userForm = this.fb.group({
      //comprobar datos que introduce el usuario con validaciones
      nombre: [
        '',
        [
          Validators.required,
          Validators.maxLength(150),
          Validators.pattern('^[A-Za-zÁÉÍÓÚáéíóúÑñÜü ]+$'),
        ],
      ],
      email: ['', [Validators.required, Validators.email]],
      password: [
        '',
        [
          Validators.required,
          Validators.minLength(8),
          Validators.pattern(
            '^(?=.*[a-z])(?=.*[A-Z])(?=.*\\d)(?=.*[@$!%*?&])[A-Za-z\\d@$!%*?&]{8,}$',
          ),
        ],
      ],
    });
  }

  /**getter's */
  //get nombre
  get nombre() {
    return this.userForm.get('nombre') as FormControl;
  }
  //get email
  get email() {
    return this.userForm.get('email') as FormControl;
  }
  //get password
  get password() {
    return this.userForm.get('password') as FormControl;
  }

  //cuando se da click a registrar:
  onSubmit(): void {
    //se redirecciona al componente de creacion espera
    this.router.navigate(['/creacionespera']);

    //cojo los datos del usuario y creo un usuario
    const usuario: Usuario = {
      id: '', //el ID se generará automáticamente en el backend, por lo que se deja vacío aquí
      nombre: this.nombre.value,
      email: this.email.value,
      password: this.password.value,
      puntos: 0, //inicializamos los puntos a 0 para un nuevo usuario
      porras: 0, //inicializamos las porras a 0 para un nuevo usuario
      acertadas: 0, //inicializamos las porras acertadas a 0 para un nuevo usuario
      falladas: 0, //inicializamos las porras falladas a 0 para un nuevo usuario
      nulas: 0, //inicializamos las porras nulas a 0 para un nuevo usuario
      posicionGeneral: 0, //inicializamos la posición general a 0 para un nuevo usuario
      posicionSemanal: 0, //inicializamos la posición semanal a 0 para un nuevo usuario
    };

    //llamo a la función para crear el usuario
    this.crearUsuarioRegistro(usuario);
  }

  onReset(): void {
    this.userForm.reset();
  }

  //FUNCIONES DEL REGISTRO

  /**
   * @function crearUsuarioRegistro
   * @description Envía al backend los datos del nuevo usuario para registrarlo.
   * Si la creación es correcta, redirige a la vista de confirmación;
   * si falla, redirige a la vista de error.
   * @param {Usuario} usuario Objeto con la información del usuario a registrar.
   * @returns {void} No devuelve ningún valor.
   */
  //función para crear un nuevo usuario
  crearUsuarioRegistro(usuario: Usuario): void {
    //llamo al servicio para crear el usuario y me suscribo a la respuesta
    this.usuarioServicios.addUsuario(usuario).subscribe({
      next: (response) => {
        //confirmo que se ha creado el usuario en la consola
        console.log('Usuario registrado:', response);

        //redireccion
        setTimeout(() => {
          //redirijo si es correcto a la pagina de creacion correcta
          this.router.navigate(['/creacioncorrecta']);
        }, 700); //espera 0,7 segundos para que se vea la pagina de espera
      },
      //si hay un error
      error: (error) => {
        //lo muestro por consola
        console.error('Error al registrar el usuario:', error);

        //redireccion
        setTimeout(() => {
          //redirijo si es fallida a la pagina de creacion fallida
          this.router.navigate(['/creacionfallida']);
        }, 700); //espera 0,7 segundos para que se vea la pagina de espera
      },
    });
  }
}
