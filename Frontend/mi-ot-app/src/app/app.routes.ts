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
        (m) => m.Formulario,
      ),
  },
  {
    path: '**',
    loadComponent: () =>
      import('./components/nopermitir/noencontrado/pagina404/pagina404').then((m) => m.Pagina404),
  },
];
