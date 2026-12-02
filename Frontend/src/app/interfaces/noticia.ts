//INTERFAZ PARA LOS DATOS DE UNA NOTICIA
export interface Noticia {
  id: string | number;
  titulo: string;
  resumen: string;
  contenido: string;
  imagenUrl: string;
  categoria: string;
  fechaPublicacion: string;
  autor: string;
}
