// Utilidades de fecha. La API guarda las fechas "Utc" sin zona horaria en el JSON
// ("2026-12-14T06:23:50"), así que hay que marcarlas como UTC antes de mostrarlas en hora local.

export function parseUtc(valor?: string | null): Date | null {
  if (!valor) return null;
  const tieneZona = /(Z|[+-]\d{2}:?\d{2})$/i.test(valor);
  const fecha = new Date(tieneZona ? valor : valor + 'Z');
  return isNaN(fecha.getTime()) ? null : fecha;
}

function dosDigitos(n: number): string {
  return n < 10 ? '0' + n : String(n);
}

// yyyy-MM-dd en hora local
export function aIsoLocal(fecha: Date): string {
  return `${fecha.getFullYear()}-${dosDigitos(fecha.getMonth() + 1)}-${dosDigitos(fecha.getDate())}`;
}

export function hoyIso(): string {
  return aIsoLocal(new Date());
}

export function sumarDiasIso(iso: string, dias: number): string {
  const [a, m, d] = iso.split('-').map(Number);
  return aIsoLocal(new Date(a, m - 1, d + dias));
}

export function nochesEntre(inicioIso: string, finIso: string): number {
  if (!inicioIso || !finIso) return 0;
  const [a1, m1, d1] = inicioIso.split('-').map(Number);
  const [a2, m2, d2] = finIso.split('-').map(Number);
  const ms = Date.UTC(a2, m2 - 1, d2) - Date.UTC(a1, m1 - 1, d1);
  return Math.max(0, Math.round(ms / 86400000));
}
