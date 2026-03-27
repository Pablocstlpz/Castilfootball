//INTERFAZ PARA LOS DATOS DE UN USUARIO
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
  //se pone ? ya que es opcional
  imagenPerfil?: string;
}
