using Hotel_AccesoDatos.Contexto;
using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Hotel_Utilitarios;
using Microsoft.EntityFrameworkCore;

namespace Hotel_LogicaNegocio.Implementaciones
{
    public class UsuarioLN : IUsuarioLN
    {
        private readonly HotelDbContext _context;

        public UsuarioLN(HotelDbContext context)
        {
            _context = context;
        }

        public async Task<Respuesta<List<UsuarioAdminDto>>> ListarAsync(FiltroUsuariosDto filtro, CancellationToken ct = default)
        {
            var query = _context.Usuarios
                .AsNoTracking()
                .Include(u => u.Rols)
                .AsQueryable();

            if (filtro.Activo.HasValue)
                query = query.Where(u => u.Activo == filtro.Activo.Value);

            if (!string.IsNullOrWhiteSpace(filtro.Rol))
            {
                var rolBuscado = filtro.Rol.Trim().ToLower();
                query = query.Where(u => u.Rols.Any(r => r.Nombre.ToLower() == rolBuscado));
            }

            if (!string.IsNullOrWhiteSpace(filtro.Busqueda))
            {
                var term = filtro.Busqueda.Trim().ToLower();
                query = query.Where(u =>
                    u.NombreUsuario.ToLower().Contains(term) ||
                    u.Email.ToLower().Contains(term) ||
                    u.NombreCompleto.ToLower().Contains(term));
            }

            var lista = await query
                .OrderBy(u => u.Id)
                .Select(u => new UsuarioAdminDto
                {
                    Id = u.Id,
                    NombreUsuario = u.NombreUsuario,
                    Email = u.Email,
                    NombreCompleto = u.NombreCompleto,
                    Activo = u.Activo,
                    FechaCreacionUtc = u.FechaCreacionUtc,
                    ClienteId = u.ClienteId,
                    Roles = u.Rols.Select(r => r.Nombre).ToList()
                })
                .ToListAsync(ct);

            return Respuesta<List<UsuarioAdminDto>>.Ok(lista);
        }

        public async Task<Respuesta<UsuarioAdminDto>> ObtenerPorIdAsync(int id, CancellationToken ct = default)
        {
            var usuario = await _context.Usuarios
                .AsNoTracking()
                .Include(u => u.Rols)
                .Where(u => u.Id == id)
                .Select(u => new UsuarioAdminDto
                {
                    Id = u.Id,
                    NombreUsuario = u.NombreUsuario,
                    Email = u.Email,
                    NombreCompleto = u.NombreCompleto,
                    Activo = u.Activo,
                    FechaCreacionUtc = u.FechaCreacionUtc,
                    ClienteId = u.ClienteId,
                    Roles = u.Rols.Select(r => r.Nombre).ToList()
                })
                .FirstOrDefaultAsync(ct);

            if (usuario == null)
                return Respuesta<UsuarioAdminDto>.NoEncontrado($"No se encontró el usuario con Id {id}.");

            return Respuesta<UsuarioAdminDto>.Ok(usuario);
        }

        public async Task<Respuesta<UsuarioAdminDto>> CambiarEstadoAsync(int id, CambiarEstadoUsuarioDto request, int? adminId, CancellationToken ct = default)
        {
            if (adminId.HasValue && adminId.Value == id && !request.Activo)
                return Respuesta<UsuarioAdminDto>.Error("No puedes desactivar tu propia cuenta de administrador.");

            var usuario = await _context.Usuarios
                .Include(u => u.Rols)
                .FirstOrDefaultAsync(u => u.Id == id, ct);

            if (usuario == null)
                return Respuesta<UsuarioAdminDto>.NoEncontrado($"No se encontró el usuario con Id {id}.");

            usuario.Activo = request.Activo;

            // Al desactivar un usuario se revocan todas sus sesiones activas
            if (!request.Activo)
            {
                await RevocarRefreshTokensActivosAsync(usuario.Id, ct);
            }

            var accion = request.Activo ? "ActivarUsuario" : "DesactivarUsuario";
            var detalle = string.IsNullOrWhiteSpace(request.Motivo)
                ? $"Usuario {usuario.NombreUsuario} -> Activo={request.Activo}"
                : $"Usuario {usuario.NombreUsuario} -> Activo={request.Activo}. Motivo: {request.Motivo.Trim()}";

            ReglasHotel.Auditar(_context, adminId, accion, "Usuarios", usuario.Id, detalle);
            await _context.SaveChangesAsync(ct);

            return Respuesta<UsuarioAdminDto>.Ok(MapearDto(usuario),
                request.Activo ? "Usuario activado correctamente." : "Usuario desactivado y sesiones revocadas.");
        }

        public async Task<Respuesta<UsuarioAdminDto>> CambiarRolAsync(int id, CambiarRolUsuarioDto request, int? adminId, CancellationToken ct = default)
        {
            var nombreRol = request.Rol.Trim();
            var rolNuevo = await _context.Roles.FirstOrDefaultAsync(r => r.Nombre == nombreRol, ct);
            if (rolNuevo == null)
                return Respuesta<UsuarioAdminDto>.Error($"El rol '{nombreRol}' no existe.");

            var usuario = await _context.Usuarios
                .Include(u => u.Rols)
                .FirstOrDefaultAsync(u => u.Id == id, ct);

            if (usuario == null)
                return Respuesta<UsuarioAdminDto>.NoEncontrado($"No se encontró el usuario con Id {id}.");

            var rolesAnteriores = string.Join(", ", usuario.Rols.Select(r => r.Nombre));
            usuario.Rols.Clear();
            usuario.Rols.Add(rolNuevo);

            // Revocar refresh tokens para forzar que el usuario obtenga un JWT nuevo con los permisos del nuevo rol
            await RevocarRefreshTokensActivosAsync(usuario.Id, ct);

            ReglasHotel.Auditar(_context, adminId, "CambiarRolUsuario", "Usuarios", usuario.Id,
                $"Roles anteriores: [{rolesAnteriores}] -> Nuevo rol: {rolNuevo.Nombre}");

            await _context.SaveChangesAsync(ct);

            return Respuesta<UsuarioAdminDto>.Ok(MapearDto(usuario), $"Rol actualizado a '{rolNuevo.Nombre}'.");
        }

        public async Task<Respuesta<bool>> RestablecerPasswordAsync(int id, RestablecerPasswordDto request, int? adminId, CancellationToken ct = default)
        {
            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Id == id, ct);
            if (usuario == null)
                return Respuesta<bool>.NoEncontrado($"No se encontró el usuario con Id {id}.");

            usuario.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NuevaPassword);
            await RevocarRefreshTokensActivosAsync(usuario.Id, ct);

            ReglasHotel.Auditar(_context, adminId, "RestablecerPassword", "Usuarios", usuario.Id,
                $"Contraseña restablecida para {usuario.NombreUsuario}");

            await _context.SaveChangesAsync(ct);

            return Respuesta<bool>.Ok(true, "Contraseña restablecida y sesiones anteriores cerradas.");
        }

        public async Task<Respuesta<Paginado<AuditoriaDto>>> ListarAuditoriaAsync(FiltroAuditoriaDto filtro, CancellationToken ct = default)
        {
            var query = _context.Auditoria
                .AsNoTracking()
                .Include(a => a.Usuario)
                .AsQueryable();

            if (filtro.UsuarioId.HasValue)
                query = query.Where(a => a.UsuarioId == filtro.UsuarioId.Value);

            if (!string.IsNullOrWhiteSpace(filtro.Accion))
            {
                var accion = filtro.Accion.Trim();
                query = query.Where(a => a.Accion.Contains(accion));
            }

            if (!string.IsNullOrWhiteSpace(filtro.Entidad))
            {
                var entidad = filtro.Entidad.Trim();
                query = query.Where(a => a.Entidad.Contains(entidad));
            }

            if (filtro.Desde.HasValue)
                query = query.Where(a => a.FechaUtc >= filtro.Desde.Value);

            if (filtro.Hasta.HasValue)
            {
                var hasta = filtro.Hasta.Value.AddDays(1);
                query = query.Where(a => a.FechaUtc < hasta);
            }

            var total = await query.CountAsync(ct);
            var (pagina, tamano) = Paginado<AuditoriaDto>.Normalizar(filtro.Pagina, filtro.TamanoPagina);

            var items = await query
                .OrderByDescending(a => a.FechaUtc)
                .Select(a => new AuditoriaDto
                {
                    Id = a.Id,
                    UsuarioId = a.UsuarioId,
                    Usuario = a.Usuario != null ? a.Usuario.NombreUsuario : null,
                    Accion = a.Accion,
                    Entidad = a.Entidad,
                    EntidadId = a.EntidadId,
                    FechaUtc = a.FechaUtc,
                    Datos = a.Datos
                })
                .Skip((pagina - 1) * tamano)
                .Take(tamano)
                .ToListAsync(ct);

            return Respuesta<Paginado<AuditoriaDto>>.Ok(Paginado<AuditoriaDto>.Crear(items, pagina, tamano, total));
        }

        private async Task RevocarRefreshTokensActivosAsync(int usuarioId, CancellationToken ct)
        {
            var tokensActivos = await _context.RefreshTokens
                .Where(rt => rt.UsuarioId == usuarioId && rt.FechaRevocacionUtc == null)
                .ToListAsync(ct);

            foreach (var token in tokensActivos)
            {
                token.FechaRevocacionUtc = DateTime.UtcNow;
            }
        }

        private static UsuarioAdminDto MapearDto(Hotel_AccesoDatos.Usuario u) => new()
        {
            Id = u.Id,
            NombreUsuario = u.NombreUsuario,
            Email = u.Email,
            NombreCompleto = u.NombreCompleto,
            Activo = u.Activo,
            FechaCreacionUtc = u.FechaCreacionUtc,
            ClienteId = u.ClienteId,
            Roles = u.Rols.Select(r => r.Nombre).ToList()
        };
    }
}