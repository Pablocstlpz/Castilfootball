export interface Noticia {
  id: string | number;
  titulo: string;
  resumen: string; // Un texto cortito para la tarjeta
  contenido: string; // El texto largo para cuando entras a leerla
  imagenUrl: string; // La foto de portada
  categoria: string; // Ej: "Fichajes", "LaLiga", "Lesiones", "Opinión"
  fechaPublicacion: string; // Formato ISO o texto (ej: "2026-03-25")
  autor: string;
}