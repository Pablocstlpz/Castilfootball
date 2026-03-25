import { Component, inject, signal } from '@angular/core';
import { RouterLink, ActivatedRoute } from '@angular/router';
import { NoticiasServices } from '../../../../../services/noticias';
import { Noticia } from '../../../../../interfaces/noticia';

@Component({
  selector: 'app-noticia-concreta',
  imports: [RouterLink],
  templateUrl: './noticia-concreta.html',
  styleUrl: './noticia-concreta.css',
})
export class NoticiaConcreta {
  //inyecto el servicio de noticias para poder usarlo en el componente
  noticiasServices = inject(NoticiasServices);

  //creo un signal para almacenar la noticia concreta que se va a mostrar en la página
  noticia = signal<Noticia | null>(null);

  //inyecto el servicio ActivatedRoute para obtener el ID de la URL
  private route = inject(ActivatedRoute);

  //cogo el ID de la URL para mostrar la noticia
  private id = this.route.snapshot.paramMap.get('id') || '';

  ngOnInit() {
    //cuando el componente se inicializa, llamamos al servicio para obtener la noticia concreta y la almacenamos en el signal
    this.noticiasServices.getNoticia(this.id).subscribe({
      next: (data) => {
        this.noticia.set(data);
      },
      error: (error) => {
        console.error('Error al obtener la noticia concreta:', error);
      },
    });
  }
}
