//DEMO PÚBLICA
//la API va por la misma URL (nginx reenvía /api al backend) y el backend arranca con
//Demo:Activo = true: siembra estas cuentas y reinicia los datos cada hora en punto
export const environment = {
  production: true,
  apiUrl: '/api',
  demo: {
    activa: true,
    password: 'Demo2026!',
    cuentas: [
      { nombre: 'Visitante Demo', email: 'demo@castilfootball.local' },
      { nombre: 'Invitado', email: 'invitado@castilfootball.local' },
    ],
  },
};
