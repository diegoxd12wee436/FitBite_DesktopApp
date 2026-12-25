# Changelog de FitBite

Aquí se explica en español sencillo qué cambió en cada entrega. Todo el trabajo va en la rama `features`.

## [Fase 0] Preparación

- Se creó la rama `features`.
- Se renombraron nombres con errores o en plural: `Producto`, `DetalleVenta`, `Finanza`, `TipoMovimientoInventario`, `Carrito.cs`.
- Se corrigieron los métodos con typo en `FinanzaService`: `AgregarMovimientoFinanza` y `VerMovimientosFinanzas`.
- Se guardó el enlace de Figma y las decisiones de diseño en `docs/DESIGN.md`.
- Paquetes nuevos: ninguno todavía.

## [Fase 1] Arquitectura limpia, inyección de dependencias y pruebas

- Application ya no crea `FitBiteDBContext` ni conoce EF: los servicios usan interfaces (`IUnitOfWork`, `IUnitOfWorkFactory` y repositorios) definidas en `Application/Abstractions`.
- Infrastructure implementa esas interfaces con EF Core (`Infrastructure/Persistence`).
- `App.xaml.cs` usa Generic Host para inyectar dependencias y aplica las migraciones al arrancar (sin `StartupUri`).
- Excepciones de negocio con mensajes para el usuario: `ReglaNegocioException`, `NoEncontradoException`, `StockInsuficienteException`.
- Servicios pasan a async; `Carrito.Cantidad` ahora es `decimal`.
- Al modificar un producto ya no se pisa el stock ni se cambia `Activo` (el stock solo se mueve con movimientos).
- Se eliminó `Registro<T>` y el helper estático de stock; las entradas y ajustes de stock vuelven como servicio en la Fase 4.
- Relaciones de EF explícitas (sin columnas fantasma `ProductosId`), migración `LimpiezaRelaciones`.
- Proyecto de pruebas `FitBite_DesktopApp.Tests` (xUnit + SQLite temporal): 13 pruebas de productos y ventas.
- Paquetes nuevos: `Microsoft.Extensions.Hosting` 10.0.14 (app); `xunit` 2.9.3, `xunit.runner.visualstudio` 3.1.4, `Microsoft.NET.Test.Sdk` 17.14.1 y `coverlet.collector` 6.0.4 (pruebas).

## [Fase 2] Catálogos editables y dinero en centavos

- Nuevas entidades/tablas editables: `MetodoPago` (Efectivo predeterminado, Tarjeta, Transferencia), `CategoriaFinanza` (categorías de gasto e ingreso) y `ConfiguracionNegocio` (una sola fila con nombre, moneda, logo y carpeta de respaldo).
- Se quitaron los enums fijos: `Venta.MetodoPagoVenta` ahora es `Venta.MetodoPagoId` y `Finanza.CategoriaGasto` ahora es `Finanza.CategoriaFinanzaId`.
- `Categoria.NombreCategoria` se renombró a `Categoria.Nombre`.
- Dinero: en el dominio sigue siendo `decimal`; en SQLite se guarda como `long` en centavos con `DineroCentavosConverter` (producto, detalle de venta, venta y finanza). Las cantidades siguen como `double`.
- Migración `CatalogosYDineroEnCentavos`: crea las tablas nuevas con datos semilla y convierte los datos existentes sin perderlos (dinero x100, enums a llaves foráneas, nombres de categorías).
- Si la base no tenía categorías, la migración crea la categoría "General".
- `ResumenFinanzas` y `PeriodoResumen` pasaron de `Domain` a `Application/Models` porque son cálculos, no tablas.
- Nuevos servicios: `CategoriaService`, `MetodoPagoService` (siempre debe quedar uno activo y predeterminado), `CategoriaFinanzaService` y `ConfiguracionNegocioService`.
- `VentaService` y `FinanzaService` validan que el método/categoría existan, estén activos y correspondan al tipo.
- Pruebas: 31 en total (se agregaron catálogos, finanzas y una prueba que simula una base vieja y verifica la conversión de la migración).
- Paquetes nuevos: ninguno.

## [Fase 3] Reportes de finanzas por periodo

- `FinanzaService` ya filtra de verdad por periodo: diario, semanal (lunes a domingo), mensual y anual. Si no se indica fecha de referencia se usa hoy.
- Nuevo `ObtenerResumenAsync(periodo, fechaReferencia?)` que devuelve `ResumenFinanzas` con total de ventas no anuladas, ingresos extra, gastos, ingresos totales y balance. Las ventas se leen de `Ventas` y los demás movimientos de `Finanzas`, sin duplicar nada.
- `VerMovimientosFinanzasAsync` ahora devuelve solo los movimientos dentro del rango del periodo.
- `Periodos` (en `Application/Models`) calcula el rango de fechas de cada periodo.
- `Venta` ahora guarda también `FechaHora` (fecha y hora exacta) para ordenar las ventas del día; `Fecha` sigue siendo `DateOnly` para consultas y reportes.
- Migración `AgregarFechaHoraVenta`: agrega la columna y a las ventas viejas les pone su fecha a medianoche.
- Pruebas: 35 en total (rangos de periodos, resumen diario/semanal/mensual/anual, exclusión de ventas anuladas y venta real con anulación).
- Paquetes nuevos: ninguno.

## [Fase 4] Inventario: entradas, salidas y ajustes

- Nuevo `InventarioService` con `RegistrarEntradaAsync`, `RegistrarSalidaAsync`, `AjustarStockAsync` y `ObtenerHistorialAsync`.
- Cada cambio de stock actualiza el producto y deja su `MovimientoInventario` en la misma transacción, así el historial siempre cuadra.
- Salida sin stock suficiente lanza `StockInsuficienteException` y no toca nada. Cantidades menores o iguales a cero y ajustes negativos lanzan `ReglaNegocioException`.
- El ajuste a conteo físico guarda solo la diferencia: como entrada si sube el stock o como salida si baja.
- Historial filtrable por producto, tipo (Entrada/Salida), fecha inicial y fecha final, ordenado del más reciente al más viejo e incluyendo el producto.
- Productos: el stock solo cambia por entradas, salidas, ajustes o ventas (con su movimiento); modificar un producto no lo toca.
- Pruebas: 44 en total (entradas, salidas, ajustes, filtros del historial y venta + anulación reflejadas en el historial).
- Paquetes nuevos: ninguno.

## [Fase 5] Respaldos automáticos y logging a archivo

- `RespaldoService`: hace un respaldo diario de `fitbite.db` (`RespaldarSiCorrespondeAsync`) o uno manual (`CrearRespaldoAsync`). Conserva los últimos 30 respaldos y borra los más viejos.
- La carpeta de respaldos sale de `ConfiguracionNegocio.RutaRespaldo`; si está vacía se usa `%LocalAppData%\Fitbite\respaldos`.
- Los archivos se llaman `fitbite_yyyyMMdd_HHmmss_fff.db` y se copian con la API de respaldo en línea de SQLite (copia consistente aunque la app esté escribiendo, sin `File.Copy`).
- `RespaldoAutomaticoHostedService` (BackgroundService) revisa cada hora si falta el respaldo de hoy; al abrir la app hace el primer chequeo. Si falla, lo registra en el log y reintenta después sin cerrar la app.
- Logging propio a archivo de texto (sin paquetes nuevos): `ArchivoLoggerProvider` escribe un archivo por día `%LocalAppData%\Fitbite\logs\fitbite_yyyy-MM-dd.log` con fecha, nivel (`INF`, `WRN`, `ERR`...), categoría, mensaje y excepción si hay.
- `App.xaml.cs` registra el logger a archivo, migra la base antes de arrancar los servicios en segundo plano y registra el inicio y los errores de arranque.
- Pruebas: 49 en total (logger escribe mensajes/niveles/errores, respaldo diario sin duplicar, respaldo manual con datos que se puede abrir, retención de 30 y error sin base de datos).
- Paquetes nuevos: ninguno.

## [Fase 6] Empleados, asistencias y pagos

- Nuevas entidades/tablas: `Empleado` (nombre, puesto, teléfono, activo), `AsistenciaEmpleado` (fecha, hora de entrada, hora de salida, notas) y `PagoEmpleado` (fecha, monto, descripción y referencia al gasto de finanzas).
- `EmpleadoService`: agregar, modificar (sin tocar `Activo`), desactivar y reactivar; solo se desactiva, no se borra, para conservar asistencias y pagos.
- `AsistenciaService`: registra entrada, salida y consulta con filtros por empleado y rango de fechas. Reglas: una asistencia por empleado y día, empleado activo, la salida no puede ser anterior a la entrada y no se registra dos veces.
- `PagoEmpleadoService`: al registrar un pago (`monto > 0`) crea en la misma transacción un gasto en `Finanzas` con la categoría "Salarios" (busca la categoría por nombre, debe existir y estar activa) y guarda la relación `PagoEmpleado.FinanzaId`. Así el pago aparece solo en los reportes de finanzas sin duplicarse.
- Los pagos se pueden hacer también a empleados inactivos (por ejemplo, liquidaciones).
- Migración `AgregarEmpleadosAsistenciasPagos` con índice único `(EmpleadoId, Fecha)` en asistencias y `Monto` en centavos.
- Pruebas: 61 en total (empleados, asistencias, pagos que generan gasto "Salarios", validaciones y pago reflejado en el resumen de finanzas).
- Paquetes nuevos: ninguno.

## [Fase 7] Encargos

- Nueva entidad/tabla `Encargo` con cliente, teléfono, descripción, cantidad, precio total, fecha de pedido, fecha de entrega, notas y estado (`Pendiente`, `Entregado`, `Cancelado`).
- `EncargoService`: agregar (siempre nace pendiente), modificar (solo pendientes), cancelar (guardando el motivo en notas), entregar y consultar filtrando por estado.
- Al entregar un encargo con precio mayor a cero se crea en la misma transacción un ingreso en `Finanzas` con la categoría "Encargos" y se guarda la referencia `Encargo.FinanzaId`. Si el precio es 0 no se crea movimiento de dinero.
- Los encargos no descuentan stock ni crean movimientos de inventario (se elaboran o consiguen aparte).
- Reglas: cliente y descripción obligatorios, cantidad mayor a cero, precio no negativo, fecha de entrega no anterior al pedido, no se entrega dos veces ni se cancela uno entregado, y la categoría "Encargos" debe existir y estar activa.
- Migración `AgregarEncargos` (precio en centavos, índices por estado y fecha de entrega).
- Pruebas: 69 en total (alta/edición/cancelación, entrega con ingreso en finanzas, encargo sin cobro, categoría inactiva, filtros por estado y stock intacto).
- Paquetes nuevos: ninguno.

## [Fase 8] Bot de Telegram (backend)

- `TelegramBotService` atiende comandos por chat autorizado: `/ayuda` (y `/start`), `/productos` (activos con precio y stock), `/stockbajo`, `/resumen [dia|semana|mes|anio]`, `/encargos` (pendientes) y `/ayuda`. Usa los servicios existentes del negocio y la moneda de `ConfiguracionNegocio`.
- Lista blanca: solo responde a los `ChatsPermitidos`; ignora cualquier otro chat (solo lo anota en el log). Si `Activo` es falso o no hay token/lista, el bot no hace nada.
- `TelegramBotApi`: cliente HTTP mínimo a la API de Telegram (long polling con `getUpdates` y envío con `sendMessage`) usando `HttpClient` y `System.Text.Json`, sin paquetes externos. Recorta mensajes a 4096 caracteres y lanza `TelegramApiException` con la descripción cuando Telegram responde error.
- `ArchivoConfiguracionTelegramStore`: guarda la configuración en `%LocalAppData%\Fitbite\telegram.json` (fuera del repositorio, el token no va a git) con `Activo`, `Token` y `ChatsPermitidos`. JSON inválido o ilegible devuelve `null` sin tumbar la app.
- `BotTelegramHostedService`: `BackgroundService` con long polling (espera 30 s). Relee `telegram.json` en cada ciclo para detectar cambios; sin configuración espera un minuto sin consultar la red; ante errores anota en el log y reintenta a los 10 s. Si cambia el token reinicia el `offset`.
- `Application/Models`: `ConfiguracionTelegram` y `ActualizacionTelegram` (ya simplificada). Interfaces `ITelegramBotApi` y `IConfiguracionTelegramStore` en `Application/Abstractions`.
- Pruebas: 83 en total (guardar/leer JSON e inválido, parseo de `getUpdates` y URL, envío `sendMessage`, error de Telegram, lista blanca, bot inactivo, respuesta a comandos, moneda configurada, periodos del resumen, encargos pendientes, comandos desconocidos, producto nuevo visible sin reiniciar, stock agotado y búsqueda `/buscar`).
- `/productos` muestra `AGOTADO - no hay stock` cuando `StockActual <= 0`. Nuevo comando `/buscar <texto>` (acepta varias palabras, p. ej. `/buscar pudin de elote`) que lista coincidencias activas con precio y disponibilidad, o avisa que no hay coincidencias.
- El bot consulta la base en cada comando (sin caché): un producto nuevo, un cambio de stock o una venta se reflejan en el siguiente mensaje sin reiniciar la app. El bot no vende por sí mismo; cuando se agregue un comando de venta usará `VentaService`, que rechaza con `StockInsuficienteException` si no alcanza el stock.
- Paquetes nuevos: ninguno.

### Cómo activar el bot

Crear `%LocalAppData%\Fitbite\telegram.json`:

```json
{
  "Activo": true,
  "Token": "123456:ABC-DEF...",
  "ChatsPermitidos": [123456789]
}
```

El `Token` se obtiene con @BotFather y el chat id se puede ver en los logs al escribirle al bot (o usar un bot de IDs); sin `ChatsPermitidos` el bot no responde. Al reiniciar la app el bot empieza a escuchar automáticamente.

## [Fase 9] Comandos de venta, stock y entrada para el bot

- `/sell <producto> <cantidad>` (alias `/vender`): registra una venta con el método de pago predeterminado usando `VentaService` (descuenta stock, crea movimiento de salida y aparece en Finanzas). Acepta nombres con espacios y cantidades decimales con punto o coma (`/sell pudin de elote 1,5`).
- Si falta el prefijo `/`, falta la cantidad, la cantidad no es un número mayor a cero o sobra texto, responde una advertencia con el uso correcto y no registra nada.
- Si no hay stock suficiente responde `No hay suficiente stock de 'X'. Disponible: N, pediste: M` (o `No hay stock de 'X'` si está en cero) y no crea la venta.
- Si el nombre coincide con varios productos activos, pide el nombre más completo y lista las opciones; si no existe, avisa y sugiere `/productos`.
- `/stock <producto>`: devuelve el stock actual y el precio (`Muffin: stock 8 (precio $15.00)` o `AGOTADO - no hay stock`).
- `/entrada <producto> <cantidad>` (alias `/agregar` y `/reponer`): repone stock en bloque con `InventarioService.RegistrarEntradaAsync(..., "Entrada por Telegram")`, dejando el movimiento de entrada. Ejemplo: `/entrada muffin 20`.
- Las excepciones de negocio (`ReglaNegocioException`, `StockInsuficienteException`, `NoEncontradoException`) se responden como mensaje al chat; errores inesperados se registran en el log y se responde un aviso genérico.
- Ayuda actualizada con los comandos nuevos y aviso claro cuando el mensaje no empieza con `/`.
- Pruebas: 90 en total (venta con descuento de stock y reflejo en finanzas, nombre con espacios y decimal con coma, sin stock/excedido sin venta, formato incorrecto, producto inexistente/ambiguo, `/stock` disponible y agotado, `/entrada` en bloque con movimiento y alias).
- Paquetes nuevos: ninguno.

## [Herramientas] Editor de diseno local con Node.js

- Se descarto Figma (limite del plan Starter) y Penpot con Docker (pesado e inestable en esta PC); se desinstalo Docker de WSL y se borraron los accesos de Penpot.
- El diseno de pantallas se hace ahora en un editor local basado en Excalidraw (MIT) que corre con Node.js en `http://127.0.0.1:3000`, sin Docker ni internet.
- La instalacion vive fuera del repo en `C:\Users\pirat\fitbite-design` y se abre con el acceso directo **Abrir Diseno FitBite** del escritorio.
- Incluye plantilla con los colores de FitBite, fuente Nunito local, guardado automatico en el navegador, exportacion a `.excalidraw`/PNG/SVG y opcion para restaurar la plantilla.
- Guia de uso y reinstalacion en `docs/EDITOR_LOCAL.md`; `docs/DESIGN.md` actualizado.
- Paquetes nuevos en la solucion .NET: ninguno.

## [Fase 10] Foto opcional por producto y base alterna para pruebas

- `Producto` ahora tiene `ImagenRuta` (opcional). Si viene vacia o el archivo no existe, la interfaz usa un respaldo visual.
- `ProductoService.ModificarAsync` copia `ImagenRuta` al editar un producto; el stock y el estado activo siguen cambiando solo por sus propios flujos.
- Migracion `AgregarImagenProducto`: agrega la columna `ImagenRuta` con largo maximo 400 a `Productos`.
- `FITBITE_DB_PATH` permite abrir la app con otra base SQLite (util para pruebas y demostraciones) sin tocar la base real del negocio; si no se define, se sigue usando `%LocalAppData%\Fitbite\fitbite.db`.
- Pruebas: se actualizo la prueba de modificacion de producto para verificar que guarda la foto. Siguen siendo 90 pruebas en total.
- Paquetes nuevos: ninguno.

## [Fase 11] POS de Vender en XAML/WPF

- Se implemento la pantalla de Vender directamente en XAML sobre los servicios reales, con arquitectura MVVM: `UI/ViewModels` maneja el estado y `UI/Views/PosView.xaml` solo presenta.
- Ventana principal con barra de titulo nativa de Windows, barra lateral de 216 px (Operacion y Sistema, logo FitBite y resumen real de ventas de hoy), barra de herramientas con el nombre del negocio y boton "Ventas de hoy", y barra de estado con atajos F2/F8 y fecha.
- Catalogo en dos columnas con foto opcional y respaldo, precio, disponibilidad, stock bajo destacado, agotados sin boton de agregar, buscador con F2, pestañas de categoria y estados vacios con boton para quitar filtros.
- Ticket fijo a la derecha: cantidades con mas y menos, total unico grande, metodos de pago cargados de la base con Efectivo preseleccionado, efectivo recibido, cambio, montos rapidos y boton Cobrar (F8).
- Cobro real con `VentaService`: muestra dialogo de exito con el cambio, limpia el ticket, actualiza stock y refresca el resumen de ventas de hoy en la barra lateral.
- Ventana "Ventas de hoy": lista las ventas reales del dia, permite anular con confirmacion y avisa que el stock se devuelve automaticamente.
- Atajos de teclado: F2 enfoca el buscador (o vuelve a Vender), Enter agrega el primer producto disponible, Enter en efectivo cobra, F8 cobra, Esc cierra el dialogo o ventana activa y limpia la busqueda.
- Estilos y recursos nuevos: paleta neutra con verde profundo como acento, tipografia del sistema, fuente Baloo 2 ExtraBold embebida solo para el logo, 23 iconos Lucide en `UI/Themes/Icons.xaml` y convertidores de visibilidad, icono e imagen.
- Modulos aun no implementados (Encargos, Productos, Inventario, Finanzas, Empleados, Ajustes, Ayuda) muestran una pantalla "Proximamente" con boton para volver a Vender.
- Pruebas: 90 pruebas de backend en verde; la interfaz se verifico manualmente con una base demo temporal (productos con y sin foto, encargos pendientes, ventas del dia, cobro y anulacion).
- Paquetes nuevos: ninguno (se usa WPF y lo ya instalado).

## [Fase 12] Pantalla de Encargos en XAML/WPF

- Se implementó la pantalla Encargos directamente en XAML sobre `EncargoService`: `EncargosViewModel`, `EncargoItemViewModel`, `FiltroEncargoViewModel` y `UI/Views/EncargosView.xaml`.
- Lista filtrable (Pendientes inicial, Entregados, Cancelados, Todos) con resumen real de pendientes y monto por cobrar, tarjetas con datos del encargo, notas y precio o "Sin cobro", e insignias de estado.
- Acciones solo para pendientes: Editar, Cancelar (confirmación roja) y Entregar (confirmación verde que avisa del ingreso en Finanzas); los estados vacíos explican qué sigue y permiten crear un encargo.
- Formulario emergente para nuevo encargo o edición con validaciones (cliente, descripción, cantidad, precio, fecha de entrega no anterior al pedido); el error se muestra en un pie fijo siempre visible.
- El contador de pendientes de la barra lateral pasó de `PosViewModel` a `EncargosViewModel` y se actualiza al crear, entregar o cancelar; la barra de herramientas y la barra de estado cambian según el módulo activo (título, "Ventas de hoy" y atajos F2/F8 solo en Vender).
- Se agregaron estilos reutilizables de campo multilínea y botón primario chico, y utilidades de formato de fecha para encargos.
- Atajos: Esc cierra el diálogo o formulario de Encargos; Enter confirma el diálogo enfocado, guarda el formulario (salvo en campos multilínea) y en confirmaciones el foco inicia en Cancelar para evitar acciones accidentales.
- Se registra en el log cualquier excepción no controlada de la interfaz para facilitar el diagnóstico.
- Pruebas: 90 pruebas de backend en verde; la interfaz se verificó manualmente con la base demo (alta, edición con validación, entrega, cancelación, filtros, estados vacíos, Esc/Enter y tamaño mínimo 1280x720 lógico).
- Paquetes nuevos: ninguno.

## [Fase 13] Pantalla de Productos en XAML/WPF

- Se implementó la pantalla Productos en XAML sobre `ProductoService` y `CategoriaService`: `ProductosViewModel`, `ProductoItemViewModel`, `CategoriaGestionViewModel` y `UI/Views/ProductosView.xaml`.
- Tabla de productos con búsqueda por nombre o categoría, pestañas por categoría (Todos primero), casilla "Mostrar inactivos" y resumen real de activos, inactivos, agotados y con stock bajo.
- Columnas: producto con miniatura o respaldo de inicial y unidad cuando no es la genérica, categoría, precio, costo, stock con mínimo, estado y acciones Editar / Desactivar o Reactivar.
- Formulario emergente para nuevo producto o edición con validaciones (nombre, categoría, precio, stock inicial, costo y foto opcional); el error se muestra en el pie fijo del formulario.
- Desactivar pide confirmación, conserva historial y stock, y lo quita de Vender; reactivar lo devuelve al catálogo. Los cambios refrescan las pestañas de Vender y el resumen de la barra de estado.
- Panel "Categorías" para crear, renombrar en línea y desactivar o reactivar categorías (con confirmación al desactivar); impedir duplicados y mantener al menos una categoría activa.
- Estados vacíos diferenciados (sin productos, sin resultados de búsqueda y categoría vacía) con acción directa para crear un producto o quitar filtros.
- Ajuste de espaciado de columnas (STOCK / ESTADO) y la unidad "Unidad"/"Unidades" se omite en la tabla por ser el valor por defecto.
- Pruebas: 90 pruebas en verde; se verificó con la base demo (alta, edición, validaciones, búsqueda, filtros, desactivar/reactivar, categorías, base vacía y 1280x720).
- Paquetes nuevos: ninguno.

## [Fase 14] Pantalla de Inventario en XAML/WPF

- Se implementó la pantalla Inventario en XAML sobre `InventarioService`: `InventarioViewModel`, `InventarioStockItemViewModel`, `InventarioMovimientoItemViewModel`, `PestanaViewModel` y `UI/Views/InventarioView.xaml`.
- Pestañas Existencias (inicial) e Historial; Existencias con tabla producto, categoría, stock actual, mínimo, estado y acción "Registrar movimiento", además de búsqueda y filtros Todos / Stock bajo / Agotados.
- Formulario emergente "Registrar movimiento" con producto (combo de activos), tipo Entrada / Salida / Ajuste, cantidad o nuevo stock y motivo (por defecto "Entrada de inventario").
- Se respetan las reglas reales del servicio: la salida sin stock suficiente muestra el error sin tocar nada y el Ajuste fija el conteo físico guardando solo la diferencia.
- Historial con fecha, producto, tipo, cantidad, motivo y usuario del movimiento, del más reciente al más viejo.
- Insignia en la barra lateral con la cantidad de productos agotados o con stock bajo, y resumen en la barra de estado.
- Pruebas: 90 pruebas en verde; se verificó con UIAutomation sobre la base demo (entrada, salida con error de stock insuficiente, salida válida, ajuste a stock nuevo, historial, filtros, búsqueda sin resultados, Esc y diálogos de éxito/error).
- Paquetes nuevos: ninguno.

## [Fase 15] Pantalla de Finanzas en XAML/WPF

- Se implementó la pantalla Finanzas en XAML sobre `FinanzaService` y `CategoriaFinanzaService`: `FinanzasViewModel`, `FinanzasMovimientoItemViewModel` y `UI/Views/FinanzasView.xaml`.
- Cuatro tarjetas planas con Ventas, Ingresos extra, Gastos y Balance del periodo, calculadas con `ObtenerResumenAsync`.
- Pestañas Diario, Semanal, Mensual y Anual con navegación Anterior / Siguiente / Hoy y rango de fechas visible.
- Lista de movimientos del periodo con fecha, tipo, categoría, descripción y monto con signo y color; estado vacío con explicación.
- Overlay "Nuevo movimiento" para registrar Gasto o Ingreso extra con validaciones de monto, categoría y fecha, y guardado real en Finanzas.
- Panel "Categorías" para crear categorías de gasto o ingreso, renombrar en línea y desactivar o reactivar con confirmación; avisa que "Salarios" y "Encargos" las usan Empleados y Encargos.
- Pruebas: 90 pruebas en verde; se verificó con UIAutomation sobre la base demo (gasto e ingreso extra en centavos y categoría correctos, validaciones, periodos, navegación de fechas, categorías crear/renombrar/desactivar/reactivar y balance).
- Paquetes nuevos: ninguno.

## [Fase 16] Pantalla de Empleados en XAML/WPF

- Se implementó la pantalla Empleados en XAML sobre `EmpleadoService`, `AsistenciaService` y `PagoEmpleadoService`: `EmpleadosViewModel`, `EmpleadoItemViewModel`, `AsistenciaEmpleadoItemViewModel`, `PagoEmpleadoItemViewModel` y `UI/Views/EmpleadosView.xaml`.
- Diseño maestro-detalle: lista de empleados con inicial, nombre, puesto y teléfono, casilla "Mostrar inactivos" y botón "Nuevo empleado"; al seleccionar se ve su detalle con Editar y Desactivar o Reactivar.
- Pestañas Asistencia y Pagos: Asistencia con jornada de hoy (Registrar entrada / Registrar salida) e historial; Pagos con lista de pagos y botón "Registrar pago".
- Cada pago se guarda también como gasto en Finanzas en la categoría "Salarios" con la descripción "Pago a <empleado>: <descripción>".
- Formularios de empleado y de pago con validaciones y error en pie fijo; confirmación al desactivar; un empleado inactivo conserva historial y no puede recibir pagos nuevos.
- `EmpleadoItemViewModel.ToString()` devuelve el nombre accesible del empleado para que la lista tenga un nombre legible en accesibilidad.
- Pruebas: 90 pruebas en verde; se verificó con UIAutomation sobre la base demo (estado vacío, validaciones, alta, entrada y salida, pago reflejado en Finanzas, edición, desactivación con confirmación, mostrar inactivos y reactivación).
- Paquetes nuevos: ninguno.

## [Fase 17] Pantalla de Ajustes en XAML/WPF

- Se implementó la pantalla Ajustes en XAML sobre `ConfiguracionNegocioService`, `MetodoPagoService` y `RespaldoService`: `AjustesViewModel`, `MetodoPagoGestionViewModel` y `UI/Views/AjustesView.xaml`.
- Sub-pestañas Negocio, Métodos de pago, Respaldos y Telegram.
- Negocio: nombre y moneda con validaciones; al guardar se refrescan el nombre y la moneda en toda la app (incluido Vender y la barra de estado).
- Métodos de pago: agregar con detección de duplicados, renombrar en línea, hacer predeterminado, desactivar o reactivar con confirmación; el predeterminado no se puede desactivar y siempre debe quedar uno activo.
- Respaldos: muestra la carpeta de respaldos y el último respaldo, con botón para crear un respaldo manual real con `RespaldoService`.
- Telegram: activar bot, token y chats permitidos con validaciones de token y chat; se guarda en `%LocalAppData%\Fitbite\telegram.json` y avisa que los cambios se revisan en menos de un minuto.
- La configuración guardada dispara el refresco de Vender (`PosViewModel.RefrescarConfiguracionAsync`).
- Pruebas: 90 pruebas en verde; se verificó con UIAutomation sobre la base demo (validaciones, guardado de nombre y moneda, métodos de pago, respaldo creado en disco y configuración de Telegram).
- Paquetes nuevos: ninguno.

## [Fase 18] Pantalla de Ayuda y cierre de módulos

- Se implementó la pantalla Ayuda en XAML: `AyudaViewModel`, `ModuloAyudaItemViewModel` y `UI/Views/AyudaView.xaml`.
- Guía rápida de siete pasos, tabla de qué hace cada uno de los ocho módulos, atajos de teclado y estado real del sistema (negocio, moneda, versión, último respaldo, estado de Telegram, carpeta de respaldos y ruta de la base de datos).
- Los datos se refrescan cada vez que se abre el módulo y la barra de estado muestra el resumen de Ayuda.
- Se eliminó la pantalla "Próximamente": los ocho módulos de la barra lateral están funcionales.
- Se agregó el patrón `DialogoViewModel` + `DialogoModal` (overlay modal a nivel raíz) para éxito, error y confirmación en los módulos nuevos, con foco inicial en el botón principal y Esc para cerrar.
- Se documentó todo en `docs/DESIGN.md` (productos, inventario, finanzas, empleados, ajustes, ayuda y patrón de diálogos).
- Pruebas: 90 pruebas de backend en verde, compilación sin advertencias ni errores, revisión del log sin `[ERR]` y capturas a tamaño mínimo 1280x720 de los ocho módulos revisadas.
- Paquetes nuevos: ninguno.

## [Fase 19] Pulido UI/UX: fechas legibles y textos claros

- Formato único de fecha en la interfaz: `23 dic 2026` (sin día de semana y con año siempre); con hora, `23 dic 2026 · 15:07`. Se aplica en tablas, tarjetas, historiales, barra de estado y respaldos.
- Finanzas muestra el rango según el periodo: Diario `23 dic 2026`, Semanal `21 al 27 dic 2026` (o `28 dic 2026 al 3 ene 2027` si cambia el año), Mensual `Diciembre de 2026` y Anual `2026`.
- Etiquetas «Carpeta de respaldos» y «Último respaldo» en Ajustes pasan a sentence case (12 px) y la nota de categorías de Finanzas explica con claridad que «Salarios» la usa Empleados y «Encargos» la usa Encargos.
- Los formularios conservan el formato `dd/mm/aaaa` con la ayuda visible.
- Paquetes nuevos: ninguno.

## [Fase 20] Pulido UI/UX: tipografía y jerarquía

- Se centralizaron en `Controls.xaml` los estilos repetidos de las vistas: `Estilo.TituloVista` (24 px), `Estilo.SubtituloVista`, `Estilo.TituloPanel` (16 px), `Estilo.TituloSeccion` (15 px), `Estilo.TituloTarjeta`, `Estilo.EncabezadoColumna` (12.5 px), `Estilo.FilaTabla` (padding 12,10 con resalte al pasar el mouse), `Estilo.EtiquetaCampo`, `Estilo.AyudaCampo`, `Estilo.EtiquetaDato`, `Estilo.TituloVacio` y `Estilo.TextoVacio`.
- Todos los encabezados de tabla y títulos de tarjeta pasan a sentence case (Producto, Categoría, Stock actual, Mínimo, Acción, Ventas, Ingresos extra, Fecha, Monto, etc.); las mayúsculas quedan solo en los grupos del sidebar.
- Se unificó la escala de textos: títulos de vista 24 px, panel 16, sección 15, etiquetas 12.5, metadatos 12 y cuerpo 13.5-14.5; las insignias y ayudas suben a 12-12.5 px.
- Se actualizó `.tastemaker/style-lock.md` con la nueva jerarquía, el formato de fecha y el shell real.
- Paquetes nuevos: ninguno.

## [Fase 21] Pulido UI/UX: tablas y datos

- El stock de Productos ya no repite la unidad genérica: muestra `16` o `16 Libra`, nunca `16 Unidad`; se eliminó el conteo duplicado de productos (el resumen superior ya lo indica).
- Stock bajo se marca en rojo (`Peligro`) también en Productos, igual que en Vender e Inventario.
- Inventario unifica la acción de fila como "Registrar movimiento" (también en el nombre accesible) y amplía la columna para que el texto quepa.
- `Formato.Moneda` usa siempre dos decimales (`C$ 120.00`) para que las tarjetas de Finanzas y todos los montos mantengan el mismo formato.
- Los botones de acción de fila suben a 32 px de alto y 13 px de texto (Productos, Inventario, Encargos, Empleados, Ajustes y Finanzas).
- Paquetes nuevos: ninguno.

## [Fase 22] Pulido UI/UX: formularios, avisos y movimiento

- Errores por campo: ayuda `CampoError` con propiedad adjunta `Activo`; las plantillas de `CampoTexto`, `CampoTextoArea` y `ComboBox` pintan borde rojo de 1.5 px con anillo de foco rojo y al aparecer el error se enfoca el campo (seleccionando el texto si es una caja). Los mensajes se mantienen en el pie fijo del formulario.
- Se enlaza `CampoError.Activo` en Encargos, Productos, Inventario, Finanzas, Empleados y Ajustes (negocio, métodos de pago, categorías y Telegram).
- Avisos inline para guardados rápidos: categorías de Productos y Finanzas, y métodos de pago en Ajustes muestran una caja verde con el resultado (agregar, renombrar, desactivar o reactivar) en lugar de un diálogo modal. Se conservan los modales para cobrar, entregar, desactivar, respaldos, negocio y Telegram.
- Transiciones breves de 120-140 ms en `hover`/`pressed` de botones, ítems del menú lateral y pestañas; fundido de 130 ms al abrir cualquier capa superpuesta (`Estilo.Overlay`).
- Estados vacíos unificados: círculo de 56 px con icono Lucide de 26 px, título corto y una línea de ayuda; se ajustan Empleados (lista, asistencia, pagos), Ajustes (métodos de pago) y Finanzas (categorías) y se conservan los CTA contextuales.
- Se elimina el estilo local duplicado `CajaError` de Ajustes para usar el compartido de `Controls.xaml`.
- Pruebas: compilación sin advertencias ni errores, 90 pruebas en verde y revisión con UIAutomation de foco/error en Finanzas, Encargos, Empleados y Productos, y avisos inline en categorías y métodos de pago.
- Paquetes nuevos: ninguno.

## [Fase 23] Pulido UI/UX: composición de Ajustes, Encargos y Ayuda

- Ajustes pasa a dos columnas para aprovechar el ancho: a la izquierda el formulario y a la derecha un panel de contexto. Negocio muestra la vista previa del nombre en la barra superior y un monto de ejemplo; Métodos de pago muestra solo los métodos activos como se verán al cobrar; Respaldos resume el último respaldo y qué guarda; Telegram explica los pasos para activar el bot. Los paneles se adaptan al ancho disponible sin superar la ventana mínima de 1280x720.
- Encargos muestra la entrega en lenguaje relativo: `Entrega: hoy`, `Entrega: mañana` o `Entrega: vencida` (en rojo y semibold cuando está pendiente y ya pasó). Los encargos entregados, cancelados o sin fecha conservan su fecha o «sin fecha». Se agregan 5 pruebas de `EncargoItemViewModel`.
- Ayuda queda más compacta: columna derecha de 320 px, filas y pasos con menos aire para ver más contenido a 1280x720 sin cambiar las secciones (guía, módulos, atajos y estado del sistema).
- Vender se revisó a 1280x720 con el ticket vacío y con varios productos: el total, el efectivo recibido, los montos rápidos y el botón Cobrar permanecen visibles; el listado del ticket desplaza cuando hay más líneas.
- Pruebas: compilación sin advertencias ni errores, 95 pruebas en verde y capturas revisadas a 1600x900 y 1280x720 de Ajustes, Encargos, Ayuda y Vender.
- Paquetes nuevos: ninguno.

## [Fase 24] Localizaciones y precios por región

- Nuevas entidades `Localizacion` (Jinotepe como principal y Managua, ambas activas por semilla) y `ProductoLocalizacion` (costo, precio y disponibilidad por producto y región); el stock sigue siendo compartido entre localizaciones.
- Migración `AgregarLocalizacionesYPreciosRegionales`: crea las tablas, siembra las dos localizaciones, pasa el costo y el precio actuales de cada producto a todas las localizaciones activas y asigna las ventas anteriores a la localización principal antes de quitar las columnas viejas de `Productos`. La vuelta atrás (`Down`) recupera el costo y el precio desde la localización principal.
- `LocalizacionService`: agregar (inicializa el costo y el precio de todos los productos copiando los de la principal), renombrar, desactivar o reactivar (la principal no se desactiva) y cambiar cuál es la principal.
- `ProductoService`: alta y edición por localización; `ObtenerPropuestaPreciosAsync`, `AplicarActualizacionPreciosAsync` y `CalcularPrecioPropuesto` para actualizar precios en bloque (margen sobre el costo o ajuste porcentual, con redondeo a centavos y opcional al entero) solo en los productos activos y disponibles de esa región.
- `VentaService`: vende en la localización elegida con su precio, valida que esté activa y que el producto esté disponible allí, y el motivo del movimiento incluye la región. Anular devuelve el stock compartido.
- `FinanzaService` permite filtrar solo las ventas de una localización; los gastos e ingresos manuales siguen siendo del negocio completo. El bot de Telegram usa la localización principal.
- Pruebas: 105 en verde (localizaciones, actualización masiva, venta y anulación por región, filtro de finanzas y migración de una base anterior).
- Paquetes nuevos: ninguno.

## [Fase 25] Localizaciones en la interfaz y productos reales

- Vender pide la localización en la barra de búsqueda, recuerda la elegida al abrir y avisa si algún producto del ticket deja de estar disponible al cambiar de región.
- Productos agrega selector de localización (muestra precio, costo y estado de esa región) y el modal "Actualizar precios" con modo (margen sobre el costo o ajuste porcentual), porcentaje, redondeo al entero, vista previa editable por producto y confirmación antes de guardar.
- El formulario de producto indica la localización con la que se guarda y permite marcar "Disponible para vender en..." esa región.
- Finanzas agrega filtro "Todas las localizaciones" o una región para las ventas y una nota aclaratoria; Ajustes suma la pestaña "Localizaciones" para agregar, renombrar, elegir principal, desactivar y reactivar regiones.
- La ventana "Ventas de hoy" muestra la localización de cada venta.
- En la base real se cargaron los 23 productos del resumen de costos de `Costos a febrero 2025.xlsx` con su costo y precio en Jinotepe y Managua, y la moneda del negocio quedó en C$. El stock inicial de esos productos es 0 hasta registrar entradas en Inventario.
- Pruebas: compilación sin advertencias ni errores, 105 pruebas en verde y capturas revisadas a 1600x900 y 1280x720 de Vender, Productos (Jinotepe y Managua), actualización masiva, Finanzas y Ajustes/Localizaciones.
- Paquetes nuevos: ninguno.
