//INTERFAZ PARA LOS DATOS DE UN EQUIPO EN LA CLASIFICACION
export interface Equipo {
  position: number;
  playedGames: number;
  won: number;
  draw: number;
  lost: number;
  points: number;
  goalsFor: number;
  goalsAgainst: number;
  goalDifference: number;

  //apartado de team que contiene datos del equipo
  team: {
    id: number;
    name: string;
    crest: string;
  };
}
