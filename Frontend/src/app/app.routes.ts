import { Routes } from '@angular/router';
import { AuthGuard } from './guards/auth.guard';
import { NoAuthGuard } from './guards/noauth.guard';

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
    canActivate: [NoAuthGuard],
  },
  {
    path: 'creacionespera',
    loadComponent: () =>
      import('./components/parte-registro/creacionespera/creacionespera').then(
        (m) => m.Creacionespera,
      ),
    canActivate: [NoAuthGuard],
  },
  {
    path: 'creacionfallida',
    loadComponent: () =>
      import('./components/parte-registro/creacionfallida/creacionfallida').then(
        (m) => m.Creacionfallida,
      ),
    canActivate: [NoAuthGuard],
  },
  {
    path: 'espera-verificacion',
    loadComponent: () =>
      import('./components/parte-registro/espera-verificacion/espera-verificacion').then(
        (m) => m.EsperaVerificacion,
      ),
    canActivate: [NoAuthGuard],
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
    canActivate: [AuthGuard],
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
    canActivate: [AuthGuard],
  },
  {
    path: 'clasificacion',
    loadComponent: () =>
      import('./components/partes-html/head/clasificacion/clasificacion').then(
        (m) => m.Clasificacion,
      ),
    canActivate: [AuthGuard],
  },
  {
    path: 'clasificacion/:id',
    loadComponent: () =>
      import('./components/partes-html/head/clasificacion/equipo/equipo').then((m) => m.Equipo),
    canActivate: [AuthGuard],
  },
  {
    path: 'noticias',
    loadComponent: () =>
      import('./components/partes-html/head/noticias/noticias').then((m) => m.Noticias),
    canActivate: [AuthGuard],
  },
  {
    path: 'noticias/:id',
    loadComponent: () =>
      import('./components/partes-html/head/noticias/noticia-concreta/noticia-concreta').then(
        (m) => m.NoticiaConcreta,
      ),
    canActivate: [AuthGuard],
  },
  {
    path: 'ranking',
    loadComponent: () =>
      import('./components/ranking-general-jugadores/ranking-general-jugadores').then(
        (m) => m.RankingGeneralJugadores,
      ),
    canActivate: [AuthGuard],
  },
  {
    path: 'la-jornada',
    loadComponent: () => import('./components/la-jornada/la-jornada').then((m) => m.LaJornada),
    canActivate: [AuthGuard],
  },
  {
    path: 'partido/:id',
    loadComponent: () => import('./components/partido/partido').then((m) => m.PartidoTS),
    canActivate: [AuthGuard],
  },
  {
    path: 'mis-porras',
    loadComponent: () =>
      import('./components/historial-porras/historial-porras').then((m) => m.HistorialPorras),
    canActivate: [AuthGuard],
  },
  {
    path: 'verificar-email',
    loadComponent: () =>
      import('./components/parte-registro/verificado/verificado').then((m) => m.Verificado),
  },
  {
    path: '**',
    loadComponent: () =>
      import('./components/nopermitir/noencontrado/pagina404/pagina404').then((m) => m.Pagina404),
  },
];
