import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    loadComponent: () => import('./components/partes-html/home/home').then((m) => m.Home),
  },
  {
    path: 'registro',
    loadComponent: () =>
      import('./components/parte-registro/formularioregistro/formularioregistro').then(
        (m) => m.Registro,
      ),
  },
  {
    path: 'creacionespera',
    loadComponent: () =>
      import('./components/parte-registro/creacionespera/creacionespera').then(
        (m) => m.Creacionespera,
      ),
  },
  {
    path: 'creacioncorrecta',
    loadComponent: () =>
      import('./components/parte-registro/creaccioncorrecta/creaccioncorrecta').then(
        (m) => m.Creaccioncorrecta,
      ),
  },
  {
    path: 'creacionfallida',
    loadComponent: () =>
      import('./components/parte-registro/creacionfallida/creacionfallida').then(
        (m) => m.Creacionfallida,
      ),
  },
  {
    path: '**',
    loadComponent: () =>
      import('./components/nopermitir/noencontrado/pagina404/pagina404').then((m) => m.Pagina404),
  },
];
