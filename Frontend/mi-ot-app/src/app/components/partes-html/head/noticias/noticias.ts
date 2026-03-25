import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { NoticiasServices } from '../../../../services/noticias';
import { Noticia } from '../../../../interfaces/noticia';

@Component({
  selector: 'app-noticias',
  imports: [RouterLink],
  templateUrl: './noticias.html',
  styleUrl: './noticias.css',
})
export class Noticias {
  //inyectamos el servicio de noticias para poder usarlo en el componente
  noticiasServices = inject(NoticiasServices);

  //creo un signal para almacenar las noticias que se van a mostrar en la página
  noticias = signal<Noticia[]>([]);

  ngOnInit() {
    //cuando el componente se inicializa, llamamos al servicio para obtener las noticias y las almacenamos en el signal
    this.noticiasServices.getNoticias().subscribe({
      next: (data) => {
        data.sort(
          (a, b) => new Date(b.fechaPublicacion).getTime() - new Date(a.fechaPublicacion).getTime(),
        );
        this.noticias.set(data);
      },
      error: (error) => {
        console.error('Error al obtener las noticias:', error);
      },
    });
  }
}
