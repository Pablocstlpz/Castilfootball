//INTERFAZ PARA LOS DATOS DE UN CLUB
export interface Club {
  id: number;
  name: string;
  shortName: string;
  tla: string;
  crest: string;
  address: string;
  website: string;
  founded: number;
  clubColors: string;
  venue: string;
  lastUpdated: string;

  //apartado `area` que contiene datos
  area: {
    id: number;
    name: string;
    code: string;
    flag: string;
  };

  //apartado de competiciones activas, que es un array de objetos
  //con datos de cada competición
  runningCompetitions: {
    id: number;
    name: string;
    code: string;
    type: string;
    emblem: string;
  }[];

  //apartado de entrenador, que es un objeto con datos del entrenador del club
  coach: {
    id: number;
    firstName: string;
    lastName: string;
    name: string;
    dateOfBirth: string;
    nationality: string;
    contract: {
      start: string;
      until: string;
    };
  };

  squad: {
    id: number;
    name: string;
    position: string;
    dateOfBirth: string;
    nationality: string;
  }[]; // Array de jugadores

  staff: unknown[];
}
