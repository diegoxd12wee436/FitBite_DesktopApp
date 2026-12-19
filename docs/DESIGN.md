# Diseño de FitBite

## Editor de diseño local (herramienta actual)

- Figma dejó de servir por el límite del plan Starter y Penpot con Docker se descartó porque era pesado e inestable en esta PC.
- El diseño se hace en un **editor local basado en Excalidraw** que corre con **Node.js**, sin Docker y sin internet: `http://127.0.0.1:3000`.
- Se abre con el acceso directo **Abrir Diseno FitBite** del escritorio. La instalación vive fuera del repo, en `C:\Users\pirat\fitbite-design`.
- Guía de uso y reinstalación: [`docs/EDITOR_LOCAL.md`](EDITOR_LOCAL.md).

## Figma (referencia anterior)

- Archivo: [Fitbite en Figma](https://www.figma.com/design/3S1Z7spLIvFDb4I8XPT15r/Fitbite?node-id=0-1&p=f&t=0z8erg4SVphn1IZ3-0)
- fileKey: `3S1Z7spLIvFDb4I8XPT15r`
- Estado (17 dic): splash screen listo y 2 módulos más avanzados por Diego.
- Nota: el MCP de Figma respondió con límite de llamadas del plan Starter, así que todavía no se pudo leer el archivo desde el agente. Cuando se pueda, se sacan tokens (colores, tipografía, espaciados) y capturas de cada pantalla para pasarlos a XAML.

## Identidad visual (preliminar, del logo)

- Logo: texto "FitBite" redondeado en marrón chocolate sobre círculo durazno claro, borde marrón oscuro, tagline "eat smart, enjoy every bite".
- Colores aproximados (se confirmarán con el archivo real del logo / Figma):
  - Marrón chocolate (texto, bordes, botones primarios): `#4A1D10`
  - Crema (fondo general): `#F7E8D8`
  - Durazno claro (superficies, tarjetas): `#F9DCC4`
  - Blanco cálido (texto sobre marrón): `#FFF7EF`
- Tipografía: familia redondeada y legible (ej. Nunito o Baloo 2, ambas OFL, se empaquetan con la app).
- Splash screen: logo + nombre + tagline sobre fondo crema, se desvanece al cargar la ventana principal.
- Prioridad: botones grandes, alto contraste, pocos pasos, pensado para una persona mayor.

## Decisiones de producto

- Dinero: `decimal` en el dominio, guardado en SQLite como centavos (`long`) con un conversor de EF.
- Cantidades (stock, unidades): `decimal` en dominio, guardado como `double` en SQLite (igual que antes).
- Bot: Telegram (long polling, lista blanca de IDs, token fuera del repo).
- Fiado: no va. En su lugar, módulo de **Encargos** (pedidos especiales que la abuela hace aparte, sin descontar stock).
- Fecha límite del regalo: 24 de diciembre.
