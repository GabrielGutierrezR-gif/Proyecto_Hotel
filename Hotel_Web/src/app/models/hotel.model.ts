export interface Habitacion {
  id: number;
  numero: string;
  piso: number;
  tipoHabitacionId: number;
  tipoHabitacion: string;
  capacidadMaximaAdultos: number;
  capacidadMaximaNinos: number;
  estadoId: number;
  estadoCodigo: string;
  estado: string;
  precioPorNoche: number;
  imagenUrl: string | null;
  activo: boolean;
}

export interface TipoHabitacion {
  id: number;
  nombre: string;
  descripcion: string | null;
  capacidadBaseAdultos: number;
  capacidadMaximaAdultos: number;
  capacidadMaximaNinos: number;
  precioBasePorNoche: number;
  cargoPersonaAdicional: number;
  activo: boolean;
}

export interface EstadoHabitacion {
  id: number;
  codigo: string;
  nombre: string;
}

export interface Cliente {
  id: number;
  tipoDocumentoId: number;
  tipoDocumento: string;
  numeroDocumento: string;
  tipoClienteId: number;
  tipoCliente: string;
  porcentajeDescuento: number;
  nombres: string;
  apellidos: string;
  nombreCompleto: string;
  nacionalidad: string;
  fechaNacimiento: string;
  email: string;
  telefono: string | null;
  preferencias: string | null;
  fechaRegistroUtc: string;
  activo: boolean;
}

export interface Reservacion {
  id: number;
  codigo: string;
  clienteId: number;
  cliente: string;
  fechaInicio: string;
  fechaFin: string;
  cantidadAdultos: number;
  cantidadNinos: number;
  habitaciones: string[];
  estadoCodigo: string;
  estado: string;
  total: number;
  fechaCreacionUtc: string;
  tipoCliente: string;
  temporada: string | null;
  descuento: string | null;
  impuesto: string;
  subtotal: number;
  montoDescuento: number;
  montoImpuestos: number;
  anticipoRequerido: number;
}

export interface CrearReservacionRequest {
  clienteId?: number;
  fechaInicio: string;
  fechaFin: string;
  titularSeHospeda: boolean;
  codigoDescuento?: string;
  observaciones?: string;
  habitaciones: HabitacionRequest[];
}

export interface HabitacionRequest {
  habitacionId: number;
  huespedes: HuespedRequest[];
}

export interface HuespedRequest {
  tipoDocumentoId: number;
  numeroDocumento: string;
  nombres: string;
  apellidos: string;
  fechaNacimiento: string;
}

export interface ActualizarReservacionRequest {
  fechaInicio: string;
  fechaFin: string;
  codigoDescuento?: string;
  observaciones?: string;
  habitaciones: HabitacionRequestActualizar[];
}

export interface HabitacionRequestActualizar {
  habitacionId: number;
  huespedes: HuespedRequest[];
}

export interface Estadia {
  id: number;
  reservacionId: number;
  codigoReservacion: string;
  cliente: string;
  habitaciones: string[];
  fechaSalidaPrevista: string;
  checkInRealUtc: string;
  checkOutRealUtc: string | null;
  usuarioCheckIn: string;
  usuarioCheckOut: string | null;
  codigoAcceso: string | null;
  estadoReservacion: string;
}

export interface Pago {
  id: number;
  reservacionId: number;
  codigoReservacion: string;
  tipo: string;
  monto: number;
  metodoPago: string;
  referencia: string | null;
  ultimosCuatro: string | null;
  estado: string;
  pagoOrigenId: number | null;
  reversado: boolean;
  usuario: string | null;
  fechaPagoUtc: string;
}

export interface Pedido {
  id: number;
  clienteId: number;
  cliente: string;
  reservacionId: number | null;
  codigoReservacion: string | null;
  habitacion: string | null;
  modalidad: string;
  cargoAHabitacion: boolean;
  estadoCodigo: string;
  estado: string;
  fechaPedidoUtc: string;
  fechaHoraDeseadaUtc: string | null;
  fechaListoUtc: string | null;
  tiempoEstimadoMin: number;
  instrucciones: string | null;
  descuento: string | null;
  subtotal: number;
  montoDescuento: number;
  recargo: number;
  montoImpuestos: number;
  total: number;
  detalle: DetallePedido[];
}

export interface DetallePedido {
  platilloId: number;
  platillo: string;
  cantidad: number;
  precioUnitario: number;
  subtotal: number;
}

export interface AuditoriaItem {
  id: number;
  usuarioId: number | null;
  accion: string;
  entidad: string;
  entidadId: number;
  fechaUtc: string;
  datos: string | null;
}

export interface CatalogoItem {
  id: number;
  nombre: string;
  codigo: string | null;
  activo: boolean;
}

export interface ReporteOcupacionDia {
  fecha: string;
  habitacionesActivas: number;
  habitacionesOcupadas: number;
  porcentajeOcupacion: number;
}

export interface ReporteIngresoDia {
  fecha: string;
  metodoPago: string;
  abonos: number;
  reversos: number;
  neto: number;
  cantidadPagos: number;
}

export interface DashboardDto {
  totalHabitaciones: number;
  habitacionesOcupadas: number;
  habitacionesDisponibles: number;
  habitacionesEnLimpieza: number;
  habitacionesFueraServicio: number;
  porcentajeOcupacion: number;
  llegadasHoy: number;
  salidasHoy: number;
  reservacionesPendientesPago: number;
  ingresosHoy: number;
  ingresosMes: number;
  pedidosActivos: number;
}

export interface EstadoHabitacionReporteDto {
  habitacionId: number;
  numero: string;
  piso: number;
  tipoHabitacion: string;
  estado: string;
  precioPorNoche: number;
  activo: boolean;
  huespedActual: string | null;
  fechaSalida: string | null;
}