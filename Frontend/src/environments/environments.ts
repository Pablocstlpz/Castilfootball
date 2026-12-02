//URL que se usara en los servicios para consumir el backend
//en el build "demo" este fichero se sustituye por environments.demo.ts (angular.json)
export const environment = {
  production: false,
  apiUrl: 'http://localhost:5000/api',
  demo: {
    activa: false,
    password: '',
    cuentas: [] as { nombre: string; email: string }[],
  },
};
