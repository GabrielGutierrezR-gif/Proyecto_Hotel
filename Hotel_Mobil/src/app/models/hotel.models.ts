// Modelos de la API (todas las respuestas llegan envueltas en Respuesta<T>)

export interface Respuesta<T> {
  exito: boolean;
  mensaje: string;
  datos: T | null;
  errores: string[];
}

export interface UsuarioSesion {
  usuarioId: number;
  nombreUsuario: string;
  nombreCompleto: string;
  email: string;
  roles: string[];
}

export interface AuthDatos extends UsuarioSesion {
  permisos: string[];
  accessToken: string;
  refreshToken: string;
  expiracionAccessToken: string;
}

export interface Platillo {
  id: number;
  categoriaId: number;
  categoria: string;
  nombre: string;
  descripcion?: string | null;
  precio: number;
  tiempoPreparacionMin: number;
  imagenUrl?: string | null;
  disponible: boolean;
  activo: boolean;
}

export interface CategoriaMenu {
  id: number;
  nombre: string;
  activo: boolean;
  platillos: Platillo[];
}

export interface HabitacionEstadia {
  id: number;
  numero: string;
}

export interface Estadia {
  id: number;
  reservacionId: number;
  codigoReservacion: string;
  clienteId: number;
  cliente: string;
  habitaciones: string[];
  habitacionesDetalle: HabitacionEstadia[];
  fechaSalidaPrevista: string;
  checkInRealUtc: string;
  saldoPendiente: number;
}

export interface DetallePedido {
  platilloId: number;
  platillo: string;
  cantidad: number;
  precioUnitario: number;
  subtotal: number;
}

export interface Pedido {
  id: number;
  codigoReservacion?: string | null;
  habitacion?: string | null;
  modalidad: string;
  cargoAHabitacion: boolean;
  estadoCodigo: string;
  estado: string;
  fechaPedidoUtc: string;
  instrucciones?: string | null;
  subtotal: number;
  recargo: number;
  montoImpuestos: number;
  total: number;
  detalle: DetallePedido[];
}

export interface CamaHabitacion {
  tipoCamaId: number;
  nombre: string;
  cantidad: number;
}

export interface Amenidad {
  id: number;
  nombre: string;
}

export interface Habitacion {
  id: number;
  numero: string;
  piso: number;
  tipoHabitacion: string;
  capacidadMaximaAdultos: number;
  capacidadMaximaNinos: number;
  estadoCodigo: string;
  estado: string;
  precioPorNoche: number;
  imagenUrl?: string | null;
  camas: CamaHabitacion[];
  amenidades: Amenidad[];
}

export interface Cotizacion {
  noches: number;
  subtotal: number;
  montoDescuento: number;
  montoImpuestos: number;
  total: number;
  anticipoRequerido: number;
  impuesto: string;
}

export interface ReservacionResumen {
  id: number;
  codigo: string;
  fechaInicio: string;
  fechaFin: string;
  habitaciones: string[];
  estadoCodigo: string;
  estado: string;
  total: number;
}

export interface EstadoCuenta {
  reservacionId: number;
  hospedaje: number;
  cargosAdicionales: number;
  consumosRestaurante: number;
  totalCuenta: number;
  totalPagado: number;
  saldo: number;
  anticipoRequerido: number;
}

export interface Cliente {
  id: number;
  tipoDocumento: string;
  numeroDocumento: string;
  nombreCompleto: string;
  email: string;
  telefono?: string | null;
  tipoCliente: string;
}

export interface Perfil {
  usuarioId: number;
  nombreUsuario: string;
  email: string;
  nombreCompleto: string;
  roles: string[];
  cliente?: Cliente | null;
}
