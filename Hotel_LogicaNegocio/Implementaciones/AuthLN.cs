using Hotel_AccesoDatos;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Hotel_AccesoDatos.Contexto;
using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Hotel_Utilitarios;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Hotel_LogicaNegocio.Implementaciones
{
    public class AuthLN : IAuthLN
    {
        private readonly HotelDbContext _context;
        private readonly IConfiguration _config;

        public AuthLN(HotelDbContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }

        // Registro público (app de huéspedes): SIEMPRE crea un usuario con rol Huesped.
        // El rol que mande el cliente se ignora: nunca se confía en el rol enviado por el frontend.
        public Task<Respuesta<AuthResponseDto>> RegistrarAsync(RegistroRequestDto request)
            => CrearUsuarioAsync(request, "Huesped", creadoPorUsuarioId: null);

        // Registro de personal: solo lo puede llamar un Admin (ver AuthController)
        public Task<Respuesta<AuthResponseDto>> RegistrarPersonalAsync(RegistroRequestDto request, int? adminId)
            => CrearUsuarioAsync(request, string.IsNullOrWhiteSpace(request.Rol) ? "Recepcionista" : request.Rol.Trim(), adminId);

        private async Task<Respuesta<AuthResponseDto>> CrearUsuarioAsync(RegistroRequestDto request, string nombreRol, int? creadoPorUsuarioId)
        {
            var nombreUsuario = request.NombreUsuario.Trim();
            var email = request.Email.Trim().ToLower();
            var existe = await _context.Usuarios
                .AnyAsync(u => u.NombreUsuario == nombreUsuario || u.Email == email);

            if (existe)
                return Respuesta<AuthResponseDto>.Conflicto("El nombre de usuario o correo ya está registrado.");

            var rol = await _context.Roles.FirstOrDefaultAsync(r => r.Nombre == nombreRol);
            if (rol == null)
                return Respuesta<AuthResponseDto>.Error($"El rol '{nombreRol}' no existe.");

            var nuevoUsuario = new Usuario
            {
                NombreUsuario = request.NombreUsuario.Trim(),
                Email = request.Email.Trim().ToLower(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                NombreCompleto = request.NombreCompleto.Trim(),
                Activo = true,
                FechaCreacionUtc = DateTime.UtcNow
            };

            nuevoUsuario.Rols.Add(rol);
            _context.Usuarios.Add(nuevoUsuario);
            await _context.SaveChangesAsync();

            if (rol.Nombre == "Huesped")
            {
                var clienteExistente = await _context.Clientes.FirstOrDefaultAsync(c => c.Email == email);
                if (clienteExistente == null)
                {
                    var partes = request.NombreCompleto.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                    var nombres = partes.Length > 0 ? partes[0] : request.NombreCompleto.Trim();
                    var apellidos = partes.Length > 1 ? partes[1] : "Huésped";
                    var tipoDoc = await _context.TiposDocumentos.OrderBy(t => t.Id).FirstOrDefaultAsync();
                    var tipoCli = await _context.TiposClientes.FirstOrDefaultAsync(t => t.Nombre == "Regular")
                                  ?? await _context.TiposClientes.OrderBy(t => t.Id).FirstOrDefaultAsync();
                    if (tipoDoc != null && tipoCli != null)
                    {
                        clienteExistente = new Cliente
                        {
                            TipoDocumentoId = tipoDoc.Id,
                            NumeroDocumento = nuevoUsuario.Id.ToString("D9"),
                            TipoClienteId = tipoCli.Id,
                            Nombres = nombres,
                            Apellidos = apellidos,
                            Nacionalidad = "Costarricense",
                            FechaNacimiento = new DateOnly(2000, 1, 1),
                            Email = email,
                            Activo = true
                        };
                        _context.Clientes.Add(clienteExistente);
                        await _context.SaveChangesAsync();
                    }
                }
                if (clienteExistente != null)
                {
                    nuevoUsuario.ClienteId = clienteExistente.Id;
                    await _context.SaveChangesAsync();
                }
            }

            if (rol.Nombre == "Huesped")
            {
                var clienteExistente = await _context.Clientes.FirstOrDefaultAsync(c => c.Email == email);
                if (clienteExistente == null)
                {
                    var partes = request.NombreCompleto.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                    var nombres = partes.Length > 0 ? partes[0] : request.NombreCompleto.Trim();
                    var apellidos = partes.Length > 1 ? partes[1] : "Huésped";
                    var tipoDoc = await _context.TiposDocumentos.OrderBy(t => t.Id).FirstOrDefaultAsync();
                    var tipoCli = await _context.TiposClientes.FirstOrDefaultAsync(t => t.Nombre == "Regular")
                                  ?? await _context.TiposClientes.OrderBy(t => t.Id).FirstOrDefaultAsync();
                    if (tipoDoc != null && tipoCli != null)
                    {
                        clienteExistente = new Cliente
                        {
                            TipoDocumentoId = tipoDoc.Id,
                            NumeroDocumento = nuevoUsuario.Id.ToString("D9"),
                            TipoClienteId = tipoCli.Id,
                            Nombres = nombres,
                            Apellidos = apellidos,
                            Nacionalidad = "Costarricense",
                            FechaNacimiento = new DateOnly(2000, 1, 1),
                            Email = email,
                            Activo = true
                        };
                        _context.Clientes.Add(clienteExistente);
                        await _context.SaveChangesAsync();
                    }
                }
                if (clienteExistente != null)
                {
                    nuevoUsuario.ClienteId = clienteExistente.Id;
                    await _context.SaveChangesAsync();
                }
            }

            ReglasHotel.Auditar(_context, creadoPorUsuarioId ?? nuevoUsuario.Id, "RegistrarUsuario", "Usuarios", nuevoUsuario.Id, $"Rol {rol.Nombre}");

            return await GenerarRespuestaAutenticacionAsync(nuevoUsuario, new List<string> { rol.Nombre });
        }

        public async Task<Respuesta<AuthResponseDto>> LoginAsync(LoginRequestDto request)
        {
            var identificador = request.UsuarioOEmail.Trim().ToLower();
            var usuario = await _context.Usuarios
                .Include(u => u.Rols)
                .FirstOrDefaultAsync(u =>
                    (u.NombreUsuario.ToLower() == identificador || u.Email.ToLower() == identificador) && u.Activo);

            if (usuario == null || !BCrypt.Net.BCrypt.Verify(request.Password, usuario.PasswordHash))
            {
                ReglasHotel.Auditar(_context, usuario?.Id, "LoginFallido", "Usuarios", usuario?.Id ?? 0, $"Identificador: {identificador}");
                await _context.SaveChangesAsync();
                return Respuesta<AuthResponseDto>.Error("Credenciales inválidas.");
            }

            ReglasHotel.Auditar(_context, usuario.Id, "Login", "Usuarios", usuario.Id);

            var roles = usuario.Rols.Select(r => r.Nombre).ToList();
            return await GenerarRespuestaAutenticacionAsync(usuario, roles);
        }

        public async Task<Respuesta<AuthResponseDto>> RefrescarTokenAsync(string refreshTokenPlano)
        {
            var tokenHash = HashSha256(refreshTokenPlano);
            var tokenDb = await _context.RefreshTokens
                .Include(rt => rt.Usuario)
                .ThenInclude(u => u.Rols)
                .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash);

            if (tokenDb == null || tokenDb.FechaExpiracionUtc <= DateTime.UtcNow || !tokenDb.Usuario.Activo)
                return Respuesta<AuthResponseDto>.Error("Refresh token inválido o expirado.");

            // Reutilización: alguien presenta un token que ya fue rotado o revocado -> posible robo.
            // Se revocan TODAS las sesiones activas del usuario y tendrá que iniciar sesión otra vez.
            if (tokenDb.FechaRevocacionUtc != null)
            {
                await RevocarTodasAsync(tokenDb.UsuarioId);
                ReglasHotel.Auditar(_context, tokenDb.UsuarioId, "ReutilizacionRefreshToken", "RefreshTokens", tokenDb.Id,
                    "Se presentó un refresh token ya usado; se revocaron todas las sesiones.");
                await _context.SaveChangesAsync();
                return Respuesta<AuthResponseDto>.Error("Refresh token inválido. Por seguridad se cerraron todas tus sesiones; inicia sesión de nuevo.");
            }

            var roles = tokenDb.Usuario.Rols.Select(r => r.Nombre).ToList();
            var respuesta = await GenerarRespuestaAutenticacionAsync(tokenDb.Usuario, roles);

            // Rotación: el token viejo queda revocado y apunta al nuevo
            var hashNuevo = HashSha256(respuesta.Datos!.RefreshToken);
            tokenDb.TokenReemplazoId = await _context.RefreshTokens
                .Where(rt => rt.TokenHash == hashNuevo)
                .Select(rt => (int?)rt.Id)
                .FirstOrDefaultAsync();
            tokenDb.FechaRevocacionUtc = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return respuesta;
        }

        // Cierre de sesión: revoca el refresh token (solo si pertenece al usuario autenticado)
        public async Task<Respuesta<bool>> LogoutAsync(string refreshTokenPlano, int? usuarioId, bool todasLasSesiones)
        {
            if (usuarioId == null)
                return Respuesta<bool>.Prohibido("No se pudo identificar al usuario.");

            if (todasLasSesiones)
            {
                await RevocarTodasAsync(usuarioId.Value);
            }
            else
            {
                var hash = HashSha256(refreshTokenPlano ?? string.Empty);
                var token = await _context.RefreshTokens.FirstOrDefaultAsync(rt => rt.TokenHash == hash && rt.UsuarioId == usuarioId.Value);
                if (token == null)
                    return Respuesta<bool>.NoEncontrado("El refresh token no existe.");
                token.FechaRevocacionUtc ??= DateTime.UtcNow;
            }

            ReglasHotel.Auditar(_context, usuarioId, todasLasSesiones ? "LogoutTodas" : "Logout", "Usuarios", usuarioId.Value);
            await _context.SaveChangesAsync();
            return Respuesta<bool>.Ok(true, "Sesión cerrada.");
        }

        private async Task RevocarTodasAsync(int usuarioId)
        {
            var activos = await _context.RefreshTokens
                .Where(rt => rt.UsuarioId == usuarioId && rt.FechaRevocacionUtc == null)
                .ToListAsync();
            foreach (var t in activos)
                t.FechaRevocacionUtc = DateTime.UtcNow;
        }

        private async Task<Respuesta<AuthResponseDto>> GenerarRespuestaAutenticacionAsync(Usuario usuario, List<string> roles)
        {
            var minutosExp = int.Parse(_config["Jwt:AccessTokenMinutes"] ?? "30");
            var diasRefresh = int.Parse(_config["Jwt:RefreshTokenDays"] ?? "7");
            var expiracion = DateTime.UtcNow.AddMinutes(minutosExp);

            // given_name / family_name a partir del nombre completo ("Ana Mora Solís" -> "Ana" / "Mora Solís")
            var partes = usuario.NombreCompleto.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            var nombres = partes.Length > 0 ? partes[0] : usuario.NombreUsuario;
            var apellidos = partes.Length > 1 ? partes[1] : string.Empty;

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.UniqueName, usuario.NombreUsuario),
                new Claim(JwtRegisteredClaimNames.Email, usuario.Email),
                new Claim(JwtRegisteredClaimNames.GivenName, nombres),
                new Claim(JwtRegisteredClaimNames.FamilyName, apellidos),
                new Claim("userId", usuario.Id.ToString()),
                new Claim("fullName", usuario.NombreCompleto),
                new Claim("nombreCompleto", usuario.NombreCompleto)
            };

            foreach (var rol in roles)
                claims.Add(new Claim(ClaimTypes.Role, rol));

            // Obtener los permisos granulares asociados a los roles del usuario
            var permisos = await _context.Roles
                .Where(r => roles.Contains(r.Nombre))
                .SelectMany(r => r.Permisos)
                .Select(p => p.Codigo)
                .Distinct()
                .ToListAsync();

            foreach (var permiso in permisos)
                claims.Add(new Claim("permiso", permiso));

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var jwt = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: expiracion,
                signingCredentials: creds
            );

            var accessToken = new JwtSecurityTokenHandler().WriteToken(jwt);
            var refreshTokenPlano = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

            _context.RefreshTokens.Add(new RefreshToken
            {
                UsuarioId = usuario.Id,
                TokenHash = HashSha256(refreshTokenPlano),
                FechaCreacionUtc = DateTime.UtcNow,
                FechaExpiracionUtc = DateTime.UtcNow.AddDays(diasRefresh)
            });

            await _context.SaveChangesAsync();

            return Respuesta<AuthResponseDto>.Ok(new AuthResponseDto
            {
                UsuarioId = usuario.Id,
                NombreUsuario = usuario.NombreUsuario,
                NombreCompleto = usuario.NombreCompleto,
                Email = usuario.Email,
                Roles = roles,
                AccessToken = accessToken,
                RefreshToken = refreshTokenPlano,
                ExpiracionAccessToken = expiracion
            }, "Autenticación exitosa.");
        }

        private static string HashSha256(string input)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
            return Convert.ToHexString(bytes);
        }
    }
}