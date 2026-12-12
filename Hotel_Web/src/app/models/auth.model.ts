export interface LoginRequest {
  usuarioOEmail: string;
  password: string;
}

export interface RefreshTokenRequest {
  refreshToken: string;
}

export interface AuthResponse {
  usuarioId: number;
  nombreUsuario: string;
  nombreCompleto: string;
  email: string;
  roles: string[];
  permisos?: string[];
  accessToken: string;
  refreshToken: string;
  expiracionAccessToken: string;
}