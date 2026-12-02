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
  //inyecto el servicio router
  private router = inject(Router);

  //inyecto el servicio de autenticación para obtener el usuario en sesión
  private authService = inject(Authentication);

  //inyecto el servicio de porras para usarlo
  private porrasService = inject(PorrasServices);

  //signal para almacenar el historial de porras del usuario
  historialPorras = signal<Porra[]>([]);

  //al cargar el componente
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
        //actualizo el signal con el historial de porras obtenido
        this.historialPorras.set(porras);
      },
      error: (error) => {
        console.error('Error al obtener el historial de porras:', error);
      },
    });
  }
}
