import { Component, inject } from '@angular/core';
import { RouterLink, Router } from '@angular/router';

@Component({
  selector: 'app-head',
  imports: [RouterLink],
  templateUrl: './head.html',
  styleUrl: './head.css',
})
export class Head {
  private router = inject(Router);

  redirigirLogin() {
    this.router.navigate(['/login']);
  }

  redirigirRegistro() {
    this.router.navigate(['/registro']);
  }
}
