import { Component, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { Head } from './components/partes-html/head/head';
import { Footer } from './components/partes-html/footer/footer';
import { DemoAviso } from './components/partes-html/demo-aviso/demo-aviso';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, Head, DemoAviso, Footer],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {
  protected readonly title = signal('castilfootball');
}
