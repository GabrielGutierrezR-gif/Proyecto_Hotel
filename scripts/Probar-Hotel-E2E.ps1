# Pruebas de extremo a extremo contra Hotel_API (HTTP real) + limpieza de datos de prueba.
# Uso:  powershell -ExecutionPolicy Bypass -File scripts\Probar-Hotel-E2E.ps1
# Requisitos: API en http://localhost:5069 y SQL Server .\SQLEXPRESS (HotelDB) con los datos de prueba.
param(
    [string]$Base = 'http://localhost:5069/api',
    [string]$Sql = '.\SQLEXPRESS',
    [string]$Db = 'HotelDB',
    [string]$Password = 'Hotel123*'
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$script:resultados = New-Object System.Collections.ArrayList

function Registrar($nombre, [bool]$ok, $detalle = '') {
    [void]$script:resultados.Add([pscustomobject]@{ Prueba = $nombre; Resultado = $(if ($ok) { 'PASS' } else { 'FAIL' }); Detalle = $detalle })
    $color = if ($ok) { 'Green' } else { 'Red' }
    Write-Host ("[{0}] {1}  {2}" -f $(if ($ok) { 'PASS' } else { 'FAIL' }), $nombre, $detalle) -ForegroundColor $color
}

# Llamada HTTP real que nunca lanza excepción: devuelve Status y el JSON (Respuesta<T>)
function Llamar($metodo, $ruta, $cuerpo = $null, $token = $null) {
    $headers = @{}
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $p = @{ Uri = "$Base$ruta"; Method = $metodo; Headers = $headers; UseBasicParsing = $true; ContentType = 'application/json; charset=utf-8' }
    if ($null -ne $cuerpo) { $p['Body'] = [Text.Encoding]::UTF8.GetBytes(($cuerpo | ConvertTo-Json -Depth 8)) }
    try {
        $r = Invoke-WebRequest @p
        $status = [int]$r.StatusCode; $texto = $r.Content
    } catch {
        $resp = $_.Exception.Response
        if (-not $resp) { return [pscustomobject]@{ Status = 0; Json = $null; Texto = $_.Exception.Message } }
        $status = [int]$resp.StatusCode
        $texto = (New-Object IO.StreamReader($resp.GetResponseStream(), [Text.Encoding]::UTF8)).ReadToEnd()
    }
    $json = $null
    try { $json = $texto | ConvertFrom-Json } catch { }
    [pscustomobject]@{ Status = $status; Json = $json; Texto = $texto }
}

function Ejecutar-Sql($consulta) {
    $salida = @(& sqlcmd -S $Sql -d $Db -E -I -b -h -1 -W -Q "SET NOCOUNT ON; $consulta" 2>&1 | ForEach-Object { "$_".Trim() } | Where-Object { $_ -ne '' })
    if ($LASTEXITCODE -ne 0) { throw "SQL falló: $salida" }
    return $salida
}

function Es-Envoltorio($r) { return ($null -ne $r.Json -and $null -ne $r.Json.PSObject.Properties['exito'] -and $null -ne $r.Json.PSObject.Properties['datos'] -and $null -ne $r.Json.PSObject.Properties['errores']) }

function Login($usuario) {
    $r = Llamar 'POST' '/Auth/login' @{ usuarioOEmail = $usuario; password = $Password }
    $token = $null
    if ($r.Status -eq 200 -and $r.Json.exito) { $token = $r.Json.datos.accessToken }
    return [pscustomobject]@{ Respuesta = $r; Token = $token }
}

Write-Host "=== Pruebas E2E Hotel_API ($Base) ===" -ForegroundColor Cyan

# ---------- Línea base de la BD (para limpiar al final) ----------
$tablas = 'Auditoria', 'Pagos', 'PedidosRestaurante', 'DetallePedidos', 'Facturas', 'DetalleFacturas', 'CargosAdicionales', 'Estadias',
          'HuespedesReservacion', 'HistorialReservacion', 'ReservacionHabitaciones', 'Reservaciones', 'HistorialEstadoHabitacion', 'RefreshTokens'
$linea = @{}
foreach ($t in $tablas) { $linea[$t] = [int](Ejecutar-Sql "SELECT ISNULL(MAX(Id),-1) FROM $t")[-1] }
$estadosHab = @{}
Ejecutar-Sql "SELECT CONVERT(varchar,Id)+':'+CONVERT(varchar,EstadoId) FROM Habitaciones" | Where-Object { $_ -match ':' } | ForEach-Object { $p = $_.Split(':'); $estadosHab[[int]$p[0]] = [int]$p[1] }
$estadoReservacion1 = (Ejecutar-Sql "SELECT EstadoId FROM Reservaciones WHERE Id = 1")[-1]
Write-Host "Línea base capturada (Auditoria máx. Id = $($linea['Auditoria']))" -ForegroundColor DarkGray

$pedidosCreados = @()
try {
    # ================= 1. Autenticación =================
    $admin = Login 'admin'
    Registrar 'Login admin -> 200 OK + JWT' ($admin.Respuesta.Status -eq 200 -and $admin.Token -match '^eyJ') "status=$($admin.Respuesta.Status)"
    $huesped = Login 'huesped'
    Registrar 'Login huésped -> 200 OK + JWT' ($huesped.Respuesta.Status -eq 200 -and $huesped.Token -match '^eyJ') "status=$($huesped.Respuesta.Status)"
    $cocina = Login 'cocina'
    Registrar 'Login cocina -> 200 OK + JWT' ($cocina.Respuesta.Status -eq 200 -and $cocina.Token -match '^eyJ') "status=$($cocina.Respuesta.Status)"
    $mala = Llamar 'POST' '/Auth/login' @{ usuarioOEmail = 'admin'; password = 'incorrecta' }
    Registrar 'Login con clave incorrecta -> 401 con envoltorio' ($mala.Status -eq 401 -and (Es-Envoltorio $mala)) "status=$($mala.Status)"
    if (-not $admin.Token -or -not $huesped.Token -or -not $cocina.Token) { throw 'Sin tokens: no se puede continuar.' }
    $tA = $admin.Token; $tH = $huesped.Token; $tC = $cocina.Token

    # Vigencia del token = 8 horas
    $payload = $tA.Split('.')[1].Replace('-', '+').Replace('_', '/'); while ($payload.Length % 4) { $payload += '=' }
    $claims = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($payload)) | ConvertFrom-Json
    $iat = $admin.Respuesta.Json.datos.expiracionAccessToken
    $horas = ([DateTimeOffset]::FromUnixTimeSeconds([int64]$claims.exp).UtcDateTime - [DateTime]::UtcNow).TotalHours
    Registrar 'JWT dura ~8 horas' ($horas -gt 7.8 -and $horas -le 8.01) ("restan {0:N2} h" -f $horas)

    # ================= 2. Seguridad / sin token =================
    $sinToken = Llamar 'GET' '/Habitaciones'
    Registrar 'GET /Habitaciones sin token -> 200 (catálogo público de habitaciones)' ($sinToken.Status -eq 200) "status=$($sinToken.Status)"
    $sinTokenPed = Llamar 'GET' '/Pedidos/mios'
    Registrar 'GET /Pedidos/mios sin token -> 401 con envoltorio' ($sinTokenPed.Status -eq 401 -and (Es-Envoltorio $sinTokenPed)) "status=$($sinTokenPed.Status)"
    $hAdmin = Llamar 'GET' '/Estadias/activas' $null $tH
    Registrar 'Huésped en /Estadias/activas -> 403 con envoltorio' ($hAdmin.Status -eq 403 -and (Es-Envoltorio $hAdmin)) "status=$($hAdmin.Status)"

    # ================= 3. Consultas con envoltorio Respuesta<T> =================
    $consultas = @(
        @('Habitaciones', '/Habitaciones', $tA), @('Habitaciones estados', '/Habitaciones/estados', $tA),
        @('Catálogo tipos-documento', '/Catalogos/tipos-documento', $tA), @('Catálogo tipos-cliente', '/Catalogos/tipos-cliente', $tA),
        @('Catálogo tipos-habitación', '/Catalogos/tipos-habitacion', $tA), @('Catálogo estados', '/Catalogos/estados', $tA),
        @('Catálogo temporadas', '/Catalogos/temporadas', $tA), @('Catálogo impuestos', '/Catalogos/impuestos', $tA),
        @('Catálogo descuentos', '/Catalogos/descuentos', $tA), @('Catálogo amenidades', '/Catalogos/amenidades', $tA),
        @('Catálogo tipos-cama', '/Catalogos/tipos-cama', $tA), @('Catálogo políticas-edad', '/Catalogos/politicas-edad', $tA),
        @('Clientes', '/Clientes', $tA), @('Reservaciones (admin)', '/Reservaciones', $tA),
        @('Estadías activas', '/Estadias/activas', $tA), @('Dashboard', '/Reportes/dashboard', $tA),
        @('Auditoría', '/Usuarios/auditoria', $tA), @('Menú público', '/Menu', $null),
        @('Pedidos (admin)', '/Pedidos', $tA), @('Cola de cocina', '/Pedidos/cocina', $tC),
        @('Perfil huésped', '/Perfil', $tH), @('Mis reservaciones', '/Reservaciones/mias', $tH),
        @('Mis estadías', '/Estadias/mias', $tH), @('Mis pedidos', '/Pedidos/mios', $tH),
        @('Token válido (Auth/perfil)', '/Auth/perfil', $tH)
    )
    foreach ($c in $consultas) {
        $r = Llamar 'GET' $c[1] $null $c[2]
        Registrar "GET $($c[1]) -> 200 + envoltorio" ($r.Status -eq 200 -and (Es-Envoltorio $r) -and $r.Json.exito) "$($c[0]) status=$($r.Status)"
    }

    # ================= 4. Flujo completo =================
    Write-Host "--- Flujo: Reservación -> Check-In -> Room Service -> Cocina -> Cuenta -> Pago -> Check-Out -> Auditoría ---" -ForegroundColor Cyan
    $hoy = (Get-Date).ToString('yyyy-MM-dd'); $manana = (Get-Date).AddDays(1).ToString('yyyy-MM-dd')

    $disp = Llamar 'GET' "/Habitaciones/disponibles?fechaInicio=$hoy&fechaFin=$manana&adultos=1&ninos=0" $null $tH
    $hab = $null
    if ($disp.Status -eq 200 -and $disp.Json.datos) { $hab = $disp.Json.datos | Where-Object { $_.estadoCodigo -eq 'Disponible' } | Select-Object -First 1 }
    Registrar 'Habitaciones disponibles para hoy (huésped)' ($null -ne $hab) $(if ($hab) { "usará hab. $($hab.numero) (id $($hab.id))" } else { $disp.Texto })
    if (-not $hab) { throw 'No hay habitación disponible para el flujo.' }

    $cot = Llamar 'POST' '/Reservaciones/cotizar' @{ fechaInicio = $hoy; fechaFin = $manana; titularSeHospeda = $true; habitaciones = @(@{ habitacionId = $hab.id; huespedes = @() }) } $tH
    Registrar 'Cotizar reservación (huésped) -> total > 0' ($cot.Status -eq 200 -and [decimal]$cot.Json.datos.total -gt 0) "total=$($cot.Json.datos.total)"

    $res = Llamar 'POST' '/Reservaciones' @{ fechaInicio = $hoy; fechaFin = $manana; titularSeHospeda = $true; observaciones = 'E2E-AUTOMATICO'; habitaciones = @(@{ habitacionId = $hab.id; huespedes = @() }) } $tH
    Registrar 'Crear reservación (huésped) -> 201 con código HOT-' ($res.Status -eq 201 -and $res.Json.datos.codigo -like 'HOT-*') "codigo=$($res.Json.datos.codigo)"
    $resId = [int]$res.Json.datos.id
    $anticipo = [decimal](Llamar 'GET' "/Reservaciones/$resId" $null $tH).Json.datos.anticipoRequerido

    $mias = Llamar 'GET' '/Reservaciones/mias' $null $tH
    Registrar 'Mis reservaciones incluye la nueva' (@($mias.Json.datos | Where-Object { $_.id -eq $resId }).Count -gt 0) "total=$(@($mias.Json.datos).Count)"

    $pagoAnt = Llamar 'POST' '/Pagos' @{ reservacionId = $resId; monto = $anticipo; metodoPago = 'Efectivo' } $tA
    Registrar 'Pago de anticipo (admin) -> 201 y reservación Confirmada' ($pagoAnt.Status -eq 201 -and $pagoAnt.Json.datos.reservacionConfirmada) "anticipo=$anticipo"

    $ci = Llamar 'POST' '/Estadias/checkin' @{ reservacionId = $resId; identidadVerificada = $true; observaciones = 'E2E' } $tA
    Registrar 'Check-In (admin) -> 201' ($ci.Status -eq 201 -and $ci.Json.exito) "estadia=$($ci.Json.datos.id)"
    $estadiaId = [int]$ci.Json.datos.id
    $hCI = Llamar 'GET' "/Habitaciones/$($hab.id)" $null $tA
    Registrar 'Habitación pasa a Ocupada tras el check-in' ($hCI.Json.datos.estadoCodigo -eq 'Ocupada') "estado=$($hCI.Json.datos.estadoCodigo)"

    $activas = Llamar 'GET' '/Estadias/activas' $null $tA
    $miActiva = $activas.Json.datos | Where-Object { $_.id -eq $estadiaId }
    Registrar 'Estadías activas: código, huésped, habitación, check-in y saldo' ($miActiva -and $miActiva.codigoReservacion -and $miActiva.cliente -and $miActiva.habitaciones.Count -gt 0 -and $miActiva.checkInRealUtc -and $null -ne $miActiva.saldoPendiente) "saldo=$($miActiva.saldoPendiente)"
    $miasEst = Llamar 'GET' '/Estadias/mias' $null $tH
    $miaEst = $miasEst.Json.datos | Where-Object { $_.id -eq $estadiaId }
    Registrar 'Huésped: /Estadias/mias devuelve su habitación con id' ($miaEst -and $miaEst.habitacionesDetalle[0].id -eq $hab.id) "hab=$($miaEst.habitacionesDetalle[0].numero)"

    # ---- Room service desde el huésped ----
    $menu = Llamar 'GET' '/Menu' $null $null
    $platillo = $menu.Json.datos[0].platillos[0]
    Registrar 'Menú público agrupado por categoría con precio' ($platillo.id -gt 0 -and [decimal]$platillo.precio -gt 0 -and $menu.Json.datos[0].nombre) "$($menu.Json.datos[0].nombre): $($platillo.nombre) $($platillo.precio)"

    $ped = Llamar 'POST' '/Pedidos' @{ modalidad = 'RoomService'; habitacionId = $hab.id; cargoAHabitacion = $true; instrucciones = 'E2E sin hielo'; items = @(@{ platilloId = $platillo.id; cantidad = 2 }) } $tH
    Registrar 'Crear pedido room service (huésped) -> 201 Pendiente' ($ped.Status -eq 201 -and $ped.Json.datos.estadoCodigo -eq 'Pendiente') "pedido=#$($ped.Json.datos.id) total=$($ped.Json.datos.total)"
    $pedId = [int]$ped.Json.datos.id; $pedTotal = [decimal]$ped.Json.datos.total

    $ped2 = Llamar 'POST' '/Pedidos' @{ modalidad = 'RoomService'; habitacionId = $hab.id; cargoAHabitacion = $true; items = @(@{ platilloId = $platillo.id; cantidad = 1 }) } $tH
    $ped2Id = [int]$ped2.Json.datos.id
    $cancel = Llamar 'PATCH' "/Pedidos/$ped2Id/estado" @{ codigoEstado = 'Cancelado'; motivo = 'E2E' } $tH
    Registrar 'Huésped cancela pedido Pendiente -> 200 Cancelado' ($cancel.Status -eq 200 -and $cancel.Json.datos.estadoCodigo -eq 'Cancelado') "pedido=#$ped2Id"

    $misPed = Llamar 'GET' '/Pedidos/mios' $null $tH
    $mio = $misPed.Json.datos | Where-Object { $_.id -eq $pedId }
    Registrar 'Mis Pedidos: id, fecha, detalle, total y estado' ($mio -and $mio.fechaPedidoUtc -and $mio.detalle.Count -eq 1 -and $mio.detalle[0].cantidad -eq 2 -and $mio.estadoCodigo) "estado=$($mio.estadoCodigo)"

    $cola = Llamar 'GET' '/Pedidos/cocina' $null $tC
    Registrar 'Cocina ve el pedido en su cola' (@($cola.Json.datos | Where-Object { $_.id -eq $pedId }).Count -gt 0) "activos=$(@($cola.Json.datos).Count)"

    $saltar = Llamar 'PATCH' "/Pedidos/$pedId/estado" @{ codigoEstado = 'Listo' } $tC
    Registrar 'Saltar estados (Pendiente -> Listo) -> 409 rechazado' ($saltar.Status -eq 409) "status=$($saltar.Status)"
    $noConfirma = Llamar 'PATCH' "/Pedidos/$pedId/estado" @{ codigoEstado = 'Confirmado' } $tH
    Registrar 'Huésped NO puede confirmar su pedido -> 403' ($noConfirma.Status -eq 403) "status=$($noConfirma.Status)"

    foreach ($paso in @(@('Confirmado', $tC), @('EnPreparacion', $tC), @('Listo', $tC), @('Entregado', $tA))) {
        $r = Llamar 'PATCH' "/Pedidos/$pedId/estado" @{ codigoEstado = $paso[0] } $paso[1]
        Registrar "Cocina: pedido -> $($paso[0])" ($r.Status -eq 200 -and $r.Json.datos.estadoCodigo -eq $paso[0]) "status=$($r.Status)"
    }
    $cancelEntregado = Llamar 'PATCH' "/Pedidos/$pedId/estado" @{ codigoEstado = 'Cancelado' } $tH
    Registrar 'Pedido Entregado ya no se puede cancelar' ($cancelEntregado.Status -in 403, 409) "status=$($cancelEntregado.Status)"

    # ---- Estado de cuenta, pago, check-out ----
    $cuenta = Llamar 'GET' "/Estadias/estado-cuenta/$resId" $null $tA
    $c = $cuenta.Json.datos
    Registrar 'Estado de cuenta incluye el consumo del restaurante (sin el cancelado)' ($cuenta.Status -eq 200 -and [decimal]$c.consumosRestaurante -eq $pedTotal) "restaurante=$($c.consumosRestaurante) (pedido $pedTotal)"
    Registrar 'Estado de cuenta: hospedaje + cargos + restaurante - pagado = saldo' ([Math]::Abs(([decimal]$c.hospedaje + [decimal]$c.cargosAdicionales + [decimal]$c.consumosRestaurante - [decimal]$c.totalPagado) - [decimal]$c.saldo) -lt 0.01) "saldo=$($c.saldo) saldoParaCheckOut=$($c.saldoParaCheckOut)"

    $coMal = Llamar 'POST' '/Estadias/checkout' @{ reservacionId = $resId; cobrarLateCheckOut = $true } $tA
    Registrar 'Check-Out con saldo pendiente -> 400 con desglose' ($coMal.Status -eq 400 -and $coMal.Json.errores.Count -gt 0) "status=$($coMal.Status)"

    $saldo = [decimal]$c.saldoParaCheckOut
    $pago = Llamar 'POST' '/Pagos' @{ reservacionId = $resId; monto = $saldo; metodoPago = 'Tarjeta'; ultimosCuatro = '4242'; referencia = "E2E-$([guid]::NewGuid().ToString('N').Substring(0,8))" } $tA
    Registrar 'Registrar pago del saldo exacto -> 201, saldo 0' ($pago.Status -eq 201 -and [decimal]$pago.Json.datos.cuenta.saldo -le 0) "pagado=$saldo"
    $pagos = Llamar 'GET' "/Pagos/reservacion/$resId" $null $tH
    Registrar 'Huésped consulta los pagos de su reservación' ($pagos.Status -eq 200 -and @($pagos.Json.datos.pagos).Count -ge 2) "pagos=$(@($pagos.Json.datos.pagos).Count)"

    $co = Llamar 'POST' '/Estadias/checkout' @{ reservacionId = $resId; cobrarLateCheckOut = $true; observaciones = 'E2E' } $tA
    Registrar 'Check-Out -> 200 con factura' ($co.Status -eq 200 -and $co.Json.datos.factura.numeroFactura) "factura=$($co.Json.datos.factura.numeroFactura) total=$($co.Json.datos.factura.total)"
    $hCO = Llamar 'GET' "/Habitaciones/$($hab.id)" $null $tA
    Registrar 'Habitación pasa a En Limpieza tras el check-out' ($hCO.Json.datos.estadoCodigo -eq 'EnLimpieza') "estado=$($hCO.Json.datos.estadoCodigo)"
    $resFin = Llamar 'GET' "/Reservaciones/$resId" $null $tA
    Registrar 'Reservación queda Completada' ($resFin.Json.datos.estadoCodigo -eq 'Completada') "estado=$($resFin.Json.datos.estadoCodigo)"
    $activasFin = Llamar 'GET' '/Estadias/activas' $null $tA
    Registrar 'La estadía ya no aparece en activas' (@($activasFin.Json.datos | Where-Object { $_.id -eq $estadiaId }).Count -eq 0) ''
    $hDisp = Llamar 'PATCH' "/Habitaciones/$($hab.id)/estado" @{ codigoEstado = 'Disponible'; motivo = 'E2E limpieza lista' } $tA
    Registrar 'Habitación vuelve a Disponible tras la limpieza' ($hDisp.Status -eq 200 -and $hDisp.Json.datos.estadoCodigo -eq 'Disponible') "estado=$($hDisp.Json.datos.estadoCodigo)"

    # ---- Auditoría ----
    $audi = Llamar 'GET' '/Usuarios/auditoria?tamanoPagina=100' $null $tA
    $items = @($audi.Json.datos.items)
    foreach ($a in 'CrearPedido', 'CambiarEstadoPedido', 'RegistrarPago', 'CheckIn', 'CheckOut') {
        Registrar "Auditoría registra '$a'" (@($items | Where-Object { $_.accion -eq $a -and $_.id -gt $linea['Auditoria'] }).Count -gt 0) ''
    }
    $audi2 = Llamar 'GET' '/Usuarios/auditoria?accion=CambiarEstadoPedido&tamanoPagina=50' $null $tA
    $transiciones = @($audi2.Json.datos.items | Where-Object { $_.id -gt $linea['Auditoria'] -and $_.entidadId -eq $pedId }).Count
    Registrar 'Auditoría: 4 transiciones de cocina del pedido' ($transiciones -ge 4) "transiciones=$transiciones"

} catch {
    Registrar 'EJECUCIÓN DE PRUEBAS' $false $_.Exception.Message
} finally {
    # ================= 5. Limpieza: solo se borra lo creado DESPUÉS de la línea base =================
    Write-Host '--- Limpieza de datos de prueba ---' -ForegroundColor Cyan
    try {
        $orden = 'DetalleFacturas', 'Facturas', 'DetallePedidos', 'PedidosRestaurante', 'Pagos', 'CargosAdicionales', 'Estadias',
                 'HuespedesReservacion', 'HistorialReservacion', 'ReservacionHabitaciones', 'Reservaciones', 'HistorialEstadoHabitacion',
                 'Auditoria', 'RefreshTokens'
        $borrados = @()
        foreach ($t in $orden) {
            $n = [int](Ejecutar-Sql "DELETE FROM $t WHERE Id > $($linea[$t]); SELECT @@ROWCOUNT")[-1]
            if ($n -gt 0) { $borrados += "$t=$n" }
        }
        foreach ($id in $estadosHab.Keys) { [void](Ejecutar-Sql "UPDATE Habitaciones SET EstadoId = $($estadosHab[$id]) WHERE Id = $id") }
        Write-Host ("Filas eliminadas: " + ($borrados -join ', ')) -ForegroundColor DarkGray

        $restantes = [int](Ejecutar-Sql "SELECT COUNT(*) FROM Reservaciones WHERE Observaciones = 'E2E-AUTOMATICO'")[-1]
        Registrar 'Limpieza: no quedan reservaciones de prueba' ($restantes -eq 0) ''
        $difEstados = [int](Ejecutar-Sql "SELECT COUNT(*) FROM Habitaciones WHERE Id IN (1) AND EstadoId <> $($estadosHab[1])")[-1]
        Registrar 'Limpieza: estados de habitación restaurados' ($difEstados -eq 0) ''
    } catch {
        Registrar 'LIMPIEZA' $false $_.Exception.Message
    }

    $fallos = @($script:resultados | Where-Object { $_.Resultado -eq 'FAIL' }).Count
    $total = $script:resultados.Count
    Write-Host ''
    Write-Host ("=== RESUMEN: {0} pruebas, {1} PASS, {2} FAIL ===" -f $total, ($total - $fallos), $fallos) -ForegroundColor $(if ($fallos -eq 0) { 'Green' } else { 'Red' })
    if ($fallos -gt 0) { $script:resultados | Where-Object { $_.Resultado -eq 'FAIL' } | Format-Table -AutoSize | Out-String -Width 200 | Write-Host }
    $script:resultados | Export-Csv -Path (Join-Path $PSScriptRoot 'resultados-e2e.csv') -NoTypeInformation -Encoding UTF8
    exit $(if ($fallos -eq 0) { 0 } else { 1 })
}
