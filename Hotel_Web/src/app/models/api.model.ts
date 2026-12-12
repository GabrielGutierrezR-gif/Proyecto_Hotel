export interface Respuesta<T> {
  exito: boolean;
  mensaje: string;
  datos: T | null;
  errores: string[];
}

export interface Paginado<T> {
  items: T[];
  paginaActual: number;
  tamanoPagina: number;
  totalRegistros: number;
  totalPaginas: number;
  tienePaginaAnterior: boolean;
  tienePaginaSiguiente: boolean;
}