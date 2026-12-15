export interface Reservacion {
  id: number;
  codigo: string;
  clienteId: number;
  cliente: string;
  fechaInicio: string;
  fechaFin: string;
  cantidadAdultos: number;
  cantidadNinos: number;
  estado: string;
  total: number;
}

export interface CrearReservacionRequest {
  fechaInicio: string;
  fechaFin: string;
  cantidadAdultos: number;
  cantidadNinos: number;
  habitaciones: { habitacionId: number }[];
}
