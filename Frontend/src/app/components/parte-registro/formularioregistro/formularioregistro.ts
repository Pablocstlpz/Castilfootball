import { Component, OnInit, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { environment } from '../../../../environments/environments';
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
  templateUrl: './formularioregistro.html',
  styleUrl: './formularioregistro.css',
})
export class Registro implements OnInit {
  //en la demo el registro está desactivado (el backend también lo bloquea)
  protected readonly demo = environment.demo;

  public userForm!: FormGroup;
  public hidePassword: boolean = true;

  private router = inject(Router);
  private usuarioServicios = inject(UsuariosServices);
  private authService = inject(Authentication);

  constructor(private fb: FormBuilder) {
    this.userForm = this.fb.group({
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
          Validators.pattern('^(?=.*[A-Z])(?=.*[^a-zA-Z0-9]).{8,}$'),
        ],
      ],
    });
  }

  ngOnInit(): void {
    if (this.authService.haySesionActiva()) {
      this.router.navigate(['/']);
    }
  }

  get nombre() {
    return this.userForm.get('nombre') as FormControl;
  }
  get email() {
    return this.userForm.get('email') as FormControl;
  }
  get password() {
    return this.userForm.get('password') as FormControl;
  }

  onSubmit(): void {
    this.router.navigate(['/creacionespera']);

    const usuario: Usuario = {
      id: '',
      nombre: this.nombre.value.trim(),
      email: this.email.value.trim(),
      password: this.password.value,
      puntos: 0,
      porras: 0,
      acertadas: 0,
      falladas: 0,
      nulas: 0,
      posicionGeneral: 0,
    };

    this.crearUsuarioRegistro(usuario);
  }

  onReset(): void {
    this.userForm.reset();
  }

  crearUsuarioRegistro(usuario: Usuario): void {
    this.usuarioServicios.addUsuario(usuario).subscribe({
      next: () => {
        setTimeout(() => {
          this.router.navigate(['/espera-verificacion'], {
            state: { fromRegistro: true, email: usuario.email },
          });
        }, 700);
      },
      error: (error) => {
        console.error('Error al registrar el usuario:', error);

        setTimeout(() => {
          this.router.navigate(['/creacionfallida']);
        }, 700);
      },
    });
  }
}
