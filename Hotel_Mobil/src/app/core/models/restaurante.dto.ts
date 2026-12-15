export interface Platillo {
  id: number;
  nombre: string;
  descripcion: string;
  precio: number;
  categoria: string;
  disponible: boolean;
}

export interface PedidoRequest {
  estadiaId: number;
  platilloId: number;
  cantidad: number;
  instrucciones: string;
}

export interface Pedido {
  id: number;
  cliente: string;
  modalidad: string;
  estado: string;
  total: number;
  fechaPedidoUtc: string;
}
