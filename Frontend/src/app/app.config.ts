import { ApplicationConfig, LOCALE_ID, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  PreloadAllModules,
  provideRouter,
  withInMemoryScrolling,
  withPreloading,
} from '@angular/router';
import { authInterceptor } from './interceptors/auth.interceptor';

import { routes } from './app.routes';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideHttpClient(withInterceptors([authInterceptor])),
    provideRouter(
      routes,
      //al navegar se vuelve arriba (antes se conservaba el scroll de la página anterior)
      withInMemoryScrolling({ scrollPositionRestoration: 'top' }),
      //las pantallas se descargan en segundo plano tras la primera carga: al navegar no hay
      //un instante en blanco mientras llega el código de la página
      withPreloading(PreloadAllModules),
    ),
    { provide: LOCALE_ID, useValue: 'es' },
  ],
};
