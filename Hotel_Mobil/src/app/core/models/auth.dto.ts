export interface LoginRequest {
  usuarioOEmail: string;
  password: string;
}

export interface AuthResponse {
  exito: boolean;
  mensaje: string;
  datos: {
    usuarioId: number;
    nombreUsuario: string;
    nombreCompleto: string;
    email: string;
    roles: string[];
    accessToken: string;
    refreshToken: string;
    expiracionAccessToken: string;
  };
  errores: string[];
}

export interface Usuario {
  id: number;
  nombreUsuario: string;
  nombreCompleto: string;
  email: string;
  roles: string[];
}
