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
