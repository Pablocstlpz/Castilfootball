export interface Usuario {
  id: string;
  nombre: string;
  email: string;
  password: string;
  puntos: number;
  porras: number;
  acertadas: number;
  falladas: number;
  nulas: number;
  posicionGeneral: number;
  posicionSemanal: number;
  // rol: string;
}
