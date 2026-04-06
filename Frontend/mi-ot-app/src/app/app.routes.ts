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
    path: 'login',
    loadComponent: () => import('./components/parte-login/login/login').then((m) => m.Login),
  },
  {
    path: 'loginfallido',
    loadComponent: () =>
      import('./components/parte-login/loginfallido/loginfallido').then((m) => m.Loginfallido),
  },
  {
    path: 'loginespera',
    loadComponent: () =>
      import('./components/parte-login/loginespera/loginespera').then((m) => m.Loginespera),
  },
  {
    path: 'dashboard',
    loadComponent: () =>
      import('./components/partes-html/home/dashboard/dashboard').then((m) => m.Dashboard),
  },
  {
    path: 'sobre-el-proyecto',
    loadComponent: () =>
      import('./components/partes-html/footer/sobre-el-proyecto/sobre-el-proyecto').then(
        (m) => m.SobreElProyecto,
      ),
  },
  {
    path: 'reglas-de-puntuacion',
    loadComponent: () =>
      import('./components/partes-html/footer/reglas-de-puntuacion/reglas-de-puntuacion').then(
        (m) => m.ReglasDePuntuacion,
      ),
  },
  {
    path: 'contacto',
    loadComponent: () =>
      import('./components/partes-html/footer/contacto/contacto').then((m) => m.Contacto),
  },
  {
    path: 'perfil',
    loadComponent: () =>
      import('./components/partes-html/head/perfil/perfil').then((m) => m.Perfil),
  },
  {
    path: 'clasificacion',
    loadComponent: () =>
      import('./components/partes-html/head/clasificacion/clasificacion').then(
        (m) => m.Clasificacion,
      ),
  },
  {
    path: 'clasificacion/:id',
    loadComponent: () =>
      import('./components/partes-html/head/clasificacion/equipo/equipo').then((m) => m.Equipo),
  },
  {
    path: 'noticias',
    loadComponent: () =>
      import('./components/partes-html/head/noticias/noticias').then((m) => m.Noticias),
  },
  {
    path: 'noticias/:id',
    loadComponent: () =>
      import('./components/partes-html/head/noticias/noticia-concreta/noticia-concreta').then(
        (m) => m.NoticiaConcreta,
      ),
  },
  {
    path: 'ranking',
    loadComponent: () =>
      import('./components/ranking-general-jugadores/ranking-general-jugadores').then(
        (m) => m.RankingGeneralJugadores,
      ),
  },
  {
    path: 'la-jornada',
    loadComponent: () => import('./components/la-jornada/la-jornada').then((m) => m.LaJornada),
  },
  {
    path: 'partido/:id',
    loadComponent: () => import('./components/partido/partido').then((m) => m.PartidoTS),
  },
  {
    path: '**',
    loadComponent: () =>
      import('./components/nopermitir/noencontrado/pagina404/pagina404').then((m) => m.Pagina404),
  },
];
