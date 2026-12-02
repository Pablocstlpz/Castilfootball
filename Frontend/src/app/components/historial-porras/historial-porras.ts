import { Component, inject, signal } from '@angular/core';
import { PorrasServices } from '../../services/porra';
import { Porra } from '../../interfaces/porra';
import { Authentication } from '../../services/authentication';
import { Router, RouterLink } from '@angular/router';

@Component({
  selector: 'app-historial-porras',
  imports: [RouterLink],
  templateUrl: './historial-porras.html',
  styleUrl: './historial-porras.css',
})
export class HistorialPorras {
  private router = inject(Router);

  private authService = inject(Authentication);

  private porrasService = inject(PorrasServices);

  historialPorras = signal<Porra[]>([]);

  ngOnInit() {
    const usuarioSesion = this.authService.obtenerUsuarioSesion();

    if (usuarioSesion) {
      this.obtenerHistorialPorras(usuarioSesion.id);
    }
  }

  //función para obtener el historial de porras del usuario desde la BD
  obtenerHistorialPorras(id: string) {
    this.porrasService.getPorrasPorUsuario(id).subscribe({
      next: (porras) => {
        this.historialPorras.set(porras);
      },
      error: (error) => {
        console.error('Error al obtener el historial de porras:', error);
      },
    });
  }
}
