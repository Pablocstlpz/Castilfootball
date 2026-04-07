import { Component, ElementRef, ViewChild, inject, signal } from '@angular/core';
import { JorndadaServices } from '../../services/jorndada';
import { Partido } from '../../interfaces/partido';
import { DatePipe } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { PorrasServices } from '../../services/porra';
import { Porra } from '../../interfaces/porras';
import { Authentication } from '../../services/authentication';

// HACER TODO EL NEGOCIO DE LAS PORRAS

@Component({
  selector: 'app-la-jornada',
  imports: [DatePipe, RouterLink, MatSnackBarModule],
  templateUrl: './la-jornada.html',
  styleUrl: './la-jornada.css',
})
export class LaJornada {
  @ViewChild('botonCerrarModalPorra') botonCerrarModalPorra?: ElementRef<HTMLButtonElement>;

  //inyecto los servicios de jornada para obtener los datos de la jornada actual
  private jornadaService = inject(JorndadaServices);

  //inyecto el servicio de autenticación para comprobar si el usuario ha iniciado sesión
  private authService = inject(Authentication);

  //inyecto el router
  private router = inject(Router);

  //inyecto el servicio de porras para enviar las porras
  private porraService = inject(PorrasServices);

  //inyecto el snack bar para mostrar avisos al usuario
  private snackBar = inject(MatSnackBar);

  //defino un signal para almacenar cuando haya respuestas
  laJornada = signal<Partido[] | null>(null);

  //defino variables signal para la ventana modal de las porras, cuando
  //en una porra, cojeran los datos del partido que se haya seleccionado
  partidoSeleccionado = signal<Partido | null>(null);
  //el resultado que define el usuario
  golesHome = signal(0);
  golesAway = signal(0);
  porraExistente = signal<Porra | null>(null);
  cargandoPorra = signal(false);
  modoEdicionPorra = signal(false);

  //al iniciar el componente
  ngOnInit() {
    //compruebo que el usuario haya iniciado sesión, si no, lo redirijo a la página de inicio de sesión
    const usuario = this.authService.obtenerUsuarioSesion();
    //si es nulo
    if (!usuario) {
      //redirijo al login
      this.router.navigate(['/login']);
    }
    //llamo a la funcion para obtener la jornada actual
    this.obtenerJornadaActual();
  }

  //creo funcion para averiguar la jornada actual
  obtenerJornadaActual() {
    this.jornadaService.getJornadaActual().subscribe({
      next: (data) => {
        //cuando recibo los datos, los guardo en el signal
        this.laJornada.set(data);

        console.log(this.laJornada());
      },
      error: (error) => {
        //si hay un error, lo muestro por consola
        console.error('Error al obtener la jornada actual:', error);
      },
    });
  }

  //creo funcion para buscar otra jornada por su número de jornada
  buscarJornada(matchday: string) {
    this.jornadaService.getJornada(matchday).subscribe({
      next: (data) => {
        //cuando recibo los datos, los guardo en el signal
        this.laJornada.set(data);

        console.log(this.laJornada());
      },
      error: (error) => {
        //si hay un error, lo muestro por consola
        console.error(`Error al obtener la jornada ${matchday}:`, error);
      },
    });
  }

  //funcion que abre la ventana modal de las porras, le paso el partido al que se le da
  //click en el boton de la porra
  abrirModalPorra(partido: Partido) {
    // --- NUEVO: VALIDACIÓN DE UX ---
    // Comprobamos si el partido ya empezó antes de dejarle abrir el modal
    const fechaPartido = new Date(partido.utcDate);
    const ahora = new Date();

    if (ahora >= fechaPartido) {
      this.snackBar.open(
        'El partido ya ha comenzado o finalizado. No se admiten pronósticos.',
        'Cerrar',
        {
          duration: 4000,
          horizontalPosition: 'right',
          verticalPosition: 'top',
        },
      );
      return; // Cortamos la ejecución, el modal no se abrirá ni hará peticiones
    }
    // -------------------------------

    //guardo el partido que se le da click en partido seleccionado
    this.partidoSeleccionado.set(partido);
    //hago que cada vez que se abra una ventana modal,los goles se reinicien a 0
    this.golesHome.set(0);
    this.golesAway.set(0);
    this.porraExistente.set(null);
    this.modoEdicionPorra.set(false);

    const usuario = this.authService.obtenerUsuarioSesion();
    if (!usuario) {
      return;
    }

    this.cargandoPorra.set(true);
    this.buscarPorraUsuarioPartido(partido.id, usuario.id);
  }

  //funcion para definir goles
  updateGoles(equipo: 'home' | 'away', cambio: number) {
    if (equipo === 'home') {
      const nuevoValor = this.golesHome() + cambio;
      if (nuevoValor >= 0) this.golesHome.set(nuevoValor);
    } else {
      const nuevoValor = this.golesAway() + cambio;
      if (nuevoValor >= 0) this.golesAway.set(nuevoValor);
    }
  }

  //funcion para enviar la porra por el boton, llamara la funcion de
  //enviar al backend
  confirmarPorra() {
    const partido = this.partidoSeleccionado();
    if (!partido) return;

    // --- NUEVO: DOBLE VALIDACIÓN DE SEGURIDAD ---
    // Por si el usuario dejó la ventana modal abierta mucho tiempo y el partido empezó
    const fechaPartido = new Date(partido.utcDate);
    const ahora = new Date();

    if (ahora >= fechaPartido) {
      this.snackBar.open('¡Tiempo agotado! El partido acaba de empezar.', 'Cerrar', {
        duration: 4000,
        horizontalPosition: 'right',
        verticalPosition: 'top',
      });
      this.cerrarModalPorra();
      return; // Cortamos la ejecución, no guardamos ni actualizamos
    }
    // --------------------------------------------

    if (this.modoEdicionPorra()) {
      this.actualizarPorra();
      return;
    }

    this.guardarPorra();
  }

  //funcion para cerrar la ventana modal de porra
  cerrarModalPorra() {
    this.botonCerrarModalPorra?.nativeElement.click();
    this.partidoSeleccionado.set(null);
    this.porraExistente.set(null);
    this.cargandoPorra.set(false);
    this.modoEdicionPorra.set(false);
  }

  //funcion para guardar porra en el backend
  guardarPorra() {
    const usuario = this.authService.obtenerUsuarioSesion();
    const partido = this.partidoSeleccionado();

    if (!usuario || !partido) {
      console.error('No se ha encontrado un usuario en sesión.');
      return;
    }

    const nuevaPorra: Porra = {
      id: '', // El ID se generará en el backend
      fechaPartido: partido.utcDate,
      usuarioId: usuario.id,
      partidoId: partido.id,
      golesHome: this.golesHome(),
      golesAway: this.golesAway(),
      equipos: {
        home: {
          nombre: partido.homeTeam.name,
          escudoUrl: partido.homeTeam.crest,
        },
        away: {
          nombre: partido.awayTeam.name,
          escudoUrl: partido.awayTeam.crest,
        },
      },
      fechaPorra: new Date().toISOString(),
      procesada: false,
      puntosGanados: 0,
    };

    this.porraService.addPorra(nuevaPorra).subscribe({
      next: (response) => {
        console.log('Porra guardada exitosamente:', response);
        this.cerrarModalPorra();
        this.snackBar.open('Se ha guardado la porra correctamente', 'Cerrar', {
          duration: 3000,
          horizontalPosition: 'right',
          verticalPosition: 'top',
        });
      },
      error: (error) => {
        console.error('Error al guardar la porra:', error);
        // Aquí podrías mostrar un mensaje de error al usuario
      },
    });
  }

  //funcion para actualizar porra en el backend
  actualizarPorra() {
    const porra = this.porraExistente();

    if (!porra || !porra.id) {
      console.error('No existe una porra para actualizar.');
      return;
    }

    const porraActualizada: Porra = {
      ...porra,
      golesHome: this.golesHome(),
      golesAway: this.golesAway(),
      fechaPorra: new Date().toISOString(),
    };

    this.porraService.updatePorra(porra.id, porraActualizada).subscribe({
      next: (response) => {
        console.log('Porra actualizada exitosamente:', response);
        this.cerrarModalPorra();
        this.snackBar.open('Se ha actualizado tu porra correctamente', 'Cerrar', {
          duration: 3000,
          horizontalPosition: 'left', // Lo dejé como lo tenías, aunque arriba usas 'right'
          verticalPosition: 'top',
        });
      },
      error: (error) => {
        console.error('Error al actualizar la porra:', error);
      },
    });
  }

  //buscar porra de un usuario para un partido,
  //esta funcion se podria usar para mostrar la
  //porra que ha hecho el usuario en la ventana modal,
  //si es que ya ha hecho una porra para ese partido
  buscarPorraUsuarioPartido(partidoId: number, usuarioId: string) {
    this.porraService.getPorraUsuarioPartido(partidoId, usuarioId).subscribe({
      next: (porra) => {
        console.log('Porra encontrada:', porra);
        this.porraExistente.set(porra);
        this.modoEdicionPorra.set(true);
        this.golesHome.set(porra.golesHome);
        this.golesAway.set(porra.golesAway);
        this.cargandoPorra.set(false);
      },
      error: (error) => {
        const mensajeError = (error as Error).message?.toLowerCase() || '';

        // si no existe porra para este partido, se deja el modal preparado para crear una nueva
        if (mensajeError.includes('no ha apostado')) {
          this.porraExistente.set(null);
          this.modoEdicionPorra.set(false);
          this.golesHome.set(0);
          this.golesAway.set(0);
          this.cargandoPorra.set(false);
          return;
        }

        console.error('Error al buscar la porra:', error);
        this.modoEdicionPorra.set(false);
        this.cargandoPorra.set(false);
        this.snackBar.open('No se pudo comprobar tu porra actual', 'Cerrar', {
          duration: 3000,
          horizontalPosition: 'right',
          verticalPosition: 'top',
        });
      },
    });
  }
}
