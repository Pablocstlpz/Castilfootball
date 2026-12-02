import { Component, OnInit, OnDestroy, inject } from '@angular/core';
import { RouterLink, Router } from '@angular/router';
import { NgClass } from '@angular/common';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Authentication } from '../../../services/authentication';
import { environment } from '../../../../environments/environments';

@Component({
  selector: 'app-espera-verificacion',
  imports: [RouterLink, NgClass],
  templateUrl: './espera-verificacion.html',
  styleUrl: './espera-verificacion.css',
})
export class EsperaVerificacion implements OnInit, OnDestroy {
  private router = inject(Router);
  private authService = inject(Authentication);
  private http = inject(HttpClient);

  private email: string = '';
  textoBotonReenviar: string = 'Reenviar correo';
  reenviarDeshabilitado: boolean = false;
  mensajeFeedback: string = '';
  feedbackExito: boolean = false;

  private countdownInterval: ReturnType<typeof setInterval> | null = null;

  ngOnInit(): void {
    if (this.authService.haySesionActiva()) {
      this.router.navigate(['/']);
      return;
    }
    if (!history.state?.fromRegistro) {
      this.router.navigate(['/registro']);
      return;
    }
    this.email = history.state?.email ?? '';
  }

  ngOnDestroy(): void {
    if (this.countdownInterval) clearInterval(this.countdownInterval);
  }

  reenviarCorreo(): void {
    this.reenviarDeshabilitado = true;
    this.textoBotonReenviar = 'Enviando...';
    this.mensajeFeedback = '';

    this.http
      .post<{
        message: string;
      }>(
        `${environment.apiUrl}/usuarios/reenviar-verificacion`,
        JSON.stringify({ email: this.email }),
        { headers: new HttpHeaders({ 'Content-Type': 'application/json' }) },
      )
      .subscribe({
        next: () => {
          this.mensajeFeedback = 'Correo reenviado. Revisa tu bandeja.';
          this.feedbackExito = true;
          this.iniciarCuentaAtras(60);
        },
        error: (err) => {
          this.mensajeFeedback = err?.error?.error ?? 'Error al reenviar el correo.';
          this.feedbackExito = false;
          this.reenviarDeshabilitado = false;
          this.textoBotonReenviar = 'Reenviar correo';
        },
      });
  }

  private iniciarCuentaAtras(segundos: number): void {
    let restantes = segundos - 1;
    this.textoBotonReenviar = `Reenviar correo (${restantes}s)`;
    this.countdownInterval = setInterval(() => {
      restantes--;
      if (restantes <= 0) {
        clearInterval(this.countdownInterval!);
        this.countdownInterval = null;
        this.reenviarDeshabilitado = false;
        this.textoBotonReenviar = 'Reenviar correo';
      } else {
        this.textoBotonReenviar = `Reenviar correo (${restantes}s)`;
      }
    }, 1000);
  }
}
