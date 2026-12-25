# Diseño de FitBite

## Dónde vive el diseño

- El diseño de la app se implementa directamente en **XAML/WPF** dentro del proyecto (`FitBite_DesktopApp/UI`), sin depender de una herramienta externa para avanzar.
- Figma y Penpot se usaron antes como referencia; el tablero aprobado del POS fue la guía visual para pasar la pantalla a XAML.
- Los estilos, colores, iconos y convertidores viven en `UI/Themes` y los textos de interfaz en español dentro de `UI/Views` y `UI/ViewModels`.

## Identidad visual (v2, escritorio sobrio)

- Base neutra de escritorio Windows: fondo `#F4F5F6`, superficies blancas `#FFFFFF`, texto principal `#1B1F23` y texto secundario `#4E575E`.
- Verde profundo `#1F6B5B` como único acento (acción principal, foco, selección). Nunca se usa como fondo general.
- El durazno queda solo para la marca: círculo `#F8DFC8` con borde y texto chocolate `#4A1D10`, wordmark "fitbite" y tagline "eat smart, enjoy every bite".
- Tipografía de interfaz: Segoe UI Variable / Segoe UI (la del sistema, legible en cualquier PC con Windows). El logo usa Baloo 2 ExtraBold embebida en el ejecutable (licencia OFL).
- Números tabulares para precios, cantidades y totales.
- Radios de 3 a 4 px, bordes de 1 px, sin sombras difusas, sin desenfoques, sin degradados y sin chips tipo píldora. La elevación se logra con borde y cambio de tono.
- Botones principales de 46 a 52 px de alto, cuerpo de texto de 13.5 a 15 px, alto contraste y foco de teclado visible.
- Iconos de línea Lucide con trazo redondeado uniforme, sin emojis como iconos.
- Prioridad de uso: persona mayor cobrando de pie, casi siempre en efectivo y a mano. Botones grandes, pocos pasos y textos claros.

## Estructura de la ventana

- Ventana WPF de escritorio con barra de título **nativa** de Windows (minimizar, maximizar y cerrar estándar). Tamaño mínimo 1280x720.
- Barra lateral izquierda de 216 px:
  - Logo circular de FitBite arriba.
  - Grupo **OPERACIÓN**: Vender, Encargos (con contador de pendientes), Productos, Inventario (con contador de alertas de stock), Finanzas, Empleados.
  - Grupo **SISTEMA**: Ajustes, Ayuda.
  - Pie con el resumen real de ventas de hoy.
- Barra de herramientas de 44 px: título del módulo activo ("Punto de venta" en Vender, el nombre del módulo en el resto), nombre del negocio desde `ConfiguracionNegocio` y botón "Ventas de hoy" (visible solo en Vender).
- Barra de estado de 28 px: estado del módulo, resumen contextual de cada módulo (ticket en Vender, pendientes en Encargos, alertas de stock en Inventario, balance en Finanzas, empleados activos en Empleados, negocio y moneda en Ajustes, y el resumen de Ayuda), atajos F2 (Buscar) y F8 (Cobrar) solo en Vender, y fecha y hora.
- El contenido del módulo activo ocupa el resto; los ocho módulos están implementados y no queda ninguna pantalla "Próximamente".

## Pantalla de Vender (POS)

- Catálogo a la izquierda en dos columnas: tarjetas compactas con miniatura de foto (si el producto tiene `ImagenRuta`; si no, se muestra un respaldo sobrio), nombre, precio y disponibilidad.
- Producto agotado: se muestra como no disponible y no deja agregarlo; stock bajo se destaca en rojo.
- Buscador con tecla F2, pestañas de categoría y estados vacíos con acción para quitar filtros.
- Ticket fijo a la derecha de 384 px: líneas con control de cantidad, total único grande, métodos de pago desde la base (Efectivo preseleccionado), efectivo recibido, cambio, montos rápidos y botón verde "Cobrar".
- Atajos: F2 enfoca el buscador, Enter agrega el primer producto disponible, F8 cobra, Esc cierra diálogos/overlays o limpia la búsqueda.
- Selector de localización junto al buscador: al cambiarlo se recarga el catálogo con los precios y la disponibilidad de esa región; si un producto del ticket deja de venderse allí, se retira avisando. El ticket muestra "Vendiendo en {localización}".
- Ventana "Ventas de hoy" con las ventas reales del día y opción de anular (devuelve el stock automáticamente).
- Diálogos propios de éxito, error y confirmación; en confirmaciones el foco inicia en Cancelar y Enter/Esc cancelan sin ejecutar la acción.

## Pantalla de Encargos

- Lista de pedidos especiales sobre `EncargoService`, con pestañas de filtro: Pendientes (inicial), Entregados, Cancelados y Todos.
- Encabezado con resumen real: pendientes y monto por cobrar (o entregados/cancelados cuando no hay pendientes), y botón "Nuevo encargo".
- Tarjetas con inicial del cliente, nombre, teléfono, descripción, cantidad, fecha del pedido, fecha de entrega, notas opcionales, precio total (o "Sin cobro") e insignia de estado.
- Acciones solo en pendientes: Editar, Cancelar (rojo suave) y Entregar (verde). Los entregados y cancelados quedan como historial sin acciones.
- Estados vacíos diferenciados: sin encargos, sin pendientes, sin entregados o sin cancelados, con botón para crear un encargo.
- Formulario emergente para crear o editar: cliente y descripción obligatorios, teléfono, fecha de entrega opcional (dd/mm/aaaa), cantidad mayor a cero, precio total opcional no negativo y notas. El error de validación se muestra en el pie fijo del formulario.
- Al entregar un encargo con precio se avisa que se registrará un ingreso en Finanzas; la confirmación de entrega usa botón verde y la de cancelar botón rojo, con foco inicial en Cancelar.
- El contador de pendientes de la barra lateral y el resumen de la barra de estado se actualizan al crear, entregar o cancelar.
- Esc cierra el diálogo o el formulario; Enter en formularios guarda (salvo en campos multilínea) y en diálogos activa el botón enfocado.

## Pantalla de Productos

- Catálogo en tabla con búsqueda por nombre o categoría, pestañas por categoría (Todos primero), selector de localización, casilla "Mostrar inactivos" y resumen real de productos activos, inactivos, agotados y con stock bajo.
- Columnas: producto (miniatura o respaldo con inicial, nombre y unidad si no es la genérica), categoría, precio de la localización elegida, costo de la localización elegida, stock con mínimo, estado (Activo, Inactivo, Agotado, No disponible en esta región) y acciones Editar / Desactivar o Reactivar según el caso.
- Botón "Actualizar precios" para la localización elegida: modal con modo (Margen sobre el costo o Ajuste al precio actual), porcentaje, casilla "Redondear los precios al entero más cercano", vista previa producto por producto (costo, precio actual, precio nuevo editable a mano y estado Cambia/Igual/Revisa) y confirmación antes de guardar. Solo incluye productos activos y disponibles en esa región.
- Formulario emergente para nuevo producto o edición con validaciones (nombre, categoría, precio, stock inicial, costo, foto opcional), la localización activa indicada y la casilla "Disponible para vender en {localización}"; pie fijo para el error.
- Al agregar una localización nueva en Ajustes, sus productos activos quedan disponibles con el costo y el precio de la localización principal para ajustarlos después con "Actualizar precios".
- Desactivar pide confirmación y avisa que no se borra el historial; reactivar devuelve el producto al catálogo de Vender.
- Panel "Categorías" para crear, renombrar en línea y desactivar o reactivar categorías, con confirmación al desactivar y aviso de que los cambios se guardan al instante.
- Estados vacíos diferenciados: sin productos registrados, sin resultados de búsqueda y categoría vacía, con acción directa para crear o quitar filtros.
- El resumen de la barra de estado y las pestañas de Vender se refrescan cuando cambian los productos o las categorías.

## Pantalla de Inventario

- Dos pestañas: Existencias (inicial) e Historial.
- Existencias muestra la tabla producto, categoría, stock actual, mínimo, estado y acción "Registrar movimiento", con búsqueda y filtros Todos / Stock bajo / Agotados.
- Formulario emergente "Registrar movimiento": producto (combo con los productos activos), tipo Entrada / Salida / Ajuste, cantidad o nuevo stock según el tipo y motivo; el motivo de Entrada viene con "Entrada de inventario" por defecto.
- Reglas reales de `InventarioService`: la salida sin stock suficiente muestra el error sin tocar nada y el Ajuste fija el conteo físico guardando solo la diferencia.
- Historial con fecha, producto, tipo (Entrada / Salida / Ajuste), cantidad, motivo y usuario del movimiento, del más reciente al más viejo.
- Insignia en la barra lateral con la cantidad de alertas de stock (agotados y stock bajo) y resumen en la barra de estado.

## Pantalla de Finanzas

- Cuatro tarjetas planas con Ventas, Ingresos extra, Gastos y Balance del periodo, calculadas con `FinanzaService.ObtenerResumenAsync`.
- Pestañas Diario, Semanal, Mensual y Anual con navegación Anterior / Siguiente / Hoy y el rango de fechas visible.
- Selector de localización en la cabecera: "Todas las localizaciones" (inicial) o una región activa. Al elegir una región solo se suman las ventas de esa localización; los gastos e ingresos manuales son del negocio completo y una nota lo aclara.
- Lista de movimientos del periodo con fecha, tipo (Venta, Ingreso, Gasto), categoría, descripción y monto con signo y color.
- Overlay "Nuevo movimiento" para registrar un Gasto o un Ingreso extra con validaciones de monto, categoría y fecha.
- Panel "Categorías" para crear categorías de gasto o ingreso, renombrar en línea y desactivar o reactivar, con confirmación al desactivar y aviso de las categorías que usan Empleados y Encargos.

## Pantalla de Empleados

- Diseño maestro-detalle: lista de empleados con inicial, nombre, puesto y teléfono, casilla "Mostrar inactivos" y botón "Nuevo empleado".
- Detalle con datos del empleado, acciones Editar y Desactivar / Reactivar, y pestañas Asistencia y Pagos.
- Asistencia: estado de la jornada de hoy con botones Registrar entrada y Registrar salida, e historial de asistencias con fecha, hora de entrada, hora de salida y duración.
- Pagos: lista de pagos con fecha, descripción y monto, y botón "Registrar pago"; cada pago se guarda también como gasto en Finanzas en la categoría "Salarios".
- Formulario de empleado (nombre obligatorio, puesto, teléfono) y formulario de pago (monto mayor a cero, fecha y descripción), ambos con validaciones y error en pie fijo.
- Confirmación al desactivar; un empleado inactivo conserva su historial y no puede recibir pagos nuevos.

## Pantalla de Ajustes

- Sub-pestañas Negocio, Métodos de pago, Localizaciones, Respaldos y Telegram.
- Negocio: nombre y moneda con validaciones; al guardar se refresca el nombre y la moneda en toda la app, incluido Vender.
- Métodos de pago: lista de métodos con Predeterminado o Inactivo, renombrado en línea, agregar método nuevo con detección de duplicados, hacer predeterminado y desactivar o reactivar con confirmación; el predeterminado no se puede desactivar.
- Localizaciones: alta con nombre único, lista con insignia Principal o Inactiva, renombrado en línea, hacer principal, desactivar o reactivar (la principal no se puede desactivar) y avisos inline del resultado. Al agregar una región se inicializan los precios de todos los productos desde la principal; las ventas y el stock no se duplican por región.
- Respaldos: muestra la carpeta de respaldos y el último respaldo, con botón para crear un respaldo manual usando `RespaldoService`.
- Telegram: configurar bot activo, token y chats permitidos, con validaciones de token y chat; se guarda en `%LocalAppData%\Fitbite\telegram.json` y avisa que el bot revisa los cambios en menos de un minuto.

## Pantalla de Ayuda

- Guía rápida de siete pasos para dejar el negocio listo y al día.
- Tabla de qué hace cada uno de los ocho módulos.
- Lista de atajos de teclado (F2, F8, Enter, Esc) y estado real del sistema: negocio, moneda, versión, último respaldo, estado de Telegram, carpeta de respaldos y ruta de la base de datos.
- Los datos se refrescan cada vez que se abre el módulo.

## Patrón de diálogos y overlays

- Los módulos nuevos usan `DialogoViewModel` + `UI/Views/DialogoModal.xaml` con un overlay a nivel raíz (velo modal y tarjeta centrada) para éxito, error y confirmación; Productos, Encargos y Vender conservan su overlay propio.
- Esc cierra diálogos, formularios, paneles y overlays; en Vender, Productos, Inventario y demás buscadores Esc limpia la búsqueda cuando no hay overlay abierto.
- Al cerrar un overlay, el foco vuelve al botón que lo abrió; al abrir un diálogo, el foco cae en el botón principal enfocado.
- En ventanas de 1280x720 los módulos mantienen sus tablas, tarjetas y formularios sin desbordes.

## Localizaciones y precios por región

- `Localizacion` tiene nombre único, `Activa` y `EsBase`; la semilla crea Jinotepe (principal) y Managua (activa). Se pueden agregar más regiones desde Ajustes > Localizaciones.
- `ProductoLocalizacion` guarda `Costo`, `Precio` y `Disponible` por producto y localización (clave única ProductoId + LocalizacionId). `Producto` expone `ObtenerPrecioLocalizacion(id)` y `ObtenerPrecioBase()`.
- El stock es compartido: vender en cualquier región descuenta del mismo `Producto.StockActual` y anular devuelve stock.
- Crear un producto guarda su costo, precio y disponibilidad en la región elegida y crea el mismo costo y precio (disponible) en las demás regiones activas. Editar un producto cambia datos generales y solo el costo, precio y disponibilidad de la región indicada.
- Crear una localización nueva copia el costo y el precio de la principal a todos los productos (disponibles si el producto está activo; no disponibles si está inactivo). Reactivar una localización o un producto crea las entradas faltantes con los valores de la principal.
- Actualización masiva: el margen sobre costo calcula `costo + porcentaje % del costo` (si el costo es 0 conserva el precio actual) y el ajuste porcentual calcula `precio actual ± porcentaje %`; se redondea a centavos (AwayFromZero) y, si se pide, al entero más cercano. Solo entran productos activos y disponibles en esa región; la vista previa permite corregir cualquier precio antes de aplicar.
- La migración `AgregarLocalizacionesYPreciosRegionales` asigna `Venta.LocalizacionId = 1` (principal) a las ventas históricas y copia costo y precio viejos de cada producto a todas las localizaciones activas sembradas.
- En bases nuevas, los 23 productos del resumen de `Costos a febrero 2025.xlsx` se cargan en la base real con el costo y el precio de Jinotepe y Managua; la moneda queda en C$.

## Reglas alineadas al backend real

- Sin "Mostrador / Para llevar" ni notas de pedido que el backend todavía no guarda.
- Sin "turno abierto" ni cierre de caja ficticios.
- Sin cajera ni usuario inventado: el pie lateral muestra datos reales de ventas de hoy.
- Sin número de ticket inventado.
- La moneda se toma de `ConfiguracionNegocio.Moneda`.
- Los métodos de pago se cargan de la base de datos, no se escriben fijos en la vista.
- Las fotos de productos son opcionales; si la ruta no existe o está vacía se usa el respaldo visual.

## Decisiones de producto

- Dinero: `decimal` en el dominio, guardado en SQLite como centavos (`long`) con un conversor de EF.
- Cantidades (stock, unidades): `decimal` en dominio, guardado como `double` en SQLite.
- Bot: Telegram (long polling, lista blanca de IDs, token fuera del repo).
- Fiado: no va. En su lugar, módulo de **Encargos** (pedidos especiales sin descontar stock).
- Fecha límite del regalo: 24 de diciembre.
- `FITBITE_DB_PATH` permite abrir la app contra una base temporal para pruebas o demostraciones sin tocar la base real.
