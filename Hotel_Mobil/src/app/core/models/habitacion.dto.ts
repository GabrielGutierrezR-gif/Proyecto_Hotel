export interface Habitacion {
  id: number;
  numero: string;
  piso: number;
  tipoHabitacionId: number;
  tipoHabitacion: string;
  capacidadMaximaAdultos: number;
  capacidadMaximaNinos: number;
  estado: string;
  precioPorNoche: number;
  activo: boolean;
}

export interface TipoHabitacion {
  id: number;
  nombre: string;
}

export interface DisponibilidadRequest {
  fechaInicio: string;
  fechaFin: string;
  adultos?: number;
  ninos?: number;
  tipoHabitacionId?: number;
}
