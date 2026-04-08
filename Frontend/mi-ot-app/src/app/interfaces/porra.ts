export interface Porra {
  id: string;
  usuarioId: string;
  partidoId: number;
  equipos: {
    home: { nombre: string; escudoUrl: string };
    away: { nombre: string; escudoUrl: string };
  };
  golesHome: number;
  golesAway: number;
  fechaPorra: string;
  fechaPartido: string;
  procesada: boolean;
  puntosGanados: number;
}
