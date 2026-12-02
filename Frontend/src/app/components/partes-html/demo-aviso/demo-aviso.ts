import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { environment } from '../../../../environments/environments';

//AVISO DE DEMO
//franja fija bajo la cabecera: solo aparece en el build "demo"
@Component({
  selector: 'app-demo-aviso',
  imports: [RouterLink],
  templateUrl: './demo-aviso.html',
  styleUrl: './demo-aviso.css',
})
export class DemoAviso {
  protected readonly demo = environment.demo;
}
