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
  - Grupo **OPERACIÓN**: Vender, Encargos (con contador de pendientes), Productos, Inventario, Finanzas, Empleados.
  - Grupo **SISTEMA**: Ajustes, Ayuda.
  - Pie con el resumen real de ventas de hoy.
- Barra de herramientas de 44 px: nombre de la pantalla, nombre del negocio desde `ConfiguracionNegocio` y botón "Ventas de hoy".
- Barra de estado de 28 px: estado, resumen del ticket, atajos F2 (Buscar) y F8 (Cobrar) y fecha y hora.
- El contenido del módulo activo ocupa el resto; los módulos aún no implementados muestran una pantalla "Próximamente" con botón para volver a Vender.

## Pantalla de Vender (POS)

- Catálogo a la izquierda en dos columnas: tarjetas compactas con miniatura de foto (si el producto tiene `ImagenRuta`; si no, se muestra un respaldo sobrio), nombre, precio y disponibilidad.
- Producto agotado: se muestra como no disponible y no deja agregarlo; stock bajo se destaca en rojo.
- Buscador con tecla F2, pestañas de categoría y estados vacíos con acción para quitar filtros.
- Ticket fijo a la derecha de 384 px: líneas con control de cantidad, total único grande, métodos de pago desde la base (Efectivo preseleccionado), efectivo recibido, cambio, montos rápidos y botón verde "Cobrar".
- Atajos: F2 enfoca el buscador, Enter agrega el primer producto disponible, F8 cobra, Esc cierra diálogos/overlays o limpia la búsqueda.
- Ventana "Ventas de hoy" con las ventas reales del día y opción de anular (devuelve el stock automáticamente).
- Diálogos propios de éxito, error y confirmación; en confirmaciones el foco inicia en Cancelar.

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
