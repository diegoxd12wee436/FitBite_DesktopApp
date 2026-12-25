# Editor de diseño local (Node.js + Excalidraw)

El diseño de FitBite se hace en un editor propio basado en **Excalidraw** (software libre, licencia MIT). Corre con **Node.js** en esta misma PC, sin Docker, sin WSL y sin conexión a internet.

- Dirección local: `http://127.0.0.1:3000`
- Carpeta del programa (fuera del repo): `C:\Users\pirat\fitbite-design`
- Acceso directo en el escritorio: **Abrir Diseno FitBite**

## Cómo abrirlo

Doble clic en **Abrir Diseno FitBite** (escritorio). Se levanta el servidor local y se abre el navegador.

Si ya estaba abierto, el acceso directo solo abre otra pestaña y no duplica el servidor.

Para apagarlo, cierra la ventana negra del servidor (o pulsa `Ctrl+C` en ella).

También se puede abrir a mano desde PowerShell:

```powershell
cd C:\Users\pirat\fitbite-design
npm start
```

## Cómo está instalado

El programa es una app pequeña de React + Vite que incrusta Excalidraw:

- `package.json`: dependencias (`@excalidraw/excalidraw`, React y Vite).
- `src/App.jsx`: editor, plantilla de FitBite y guardado automático en el navegador.
- `scripts/copiar-assets.mjs`: copia fuentes (Nunito, etc.) y textos locales para que funcione sin internet.
- `server.mjs`: servidor estático mínimo de Node que sirve `dist/` en `127.0.0.1:3000` y abre el navegador.
- `dist/`: versión ya compilada que usa el acceso directo.

Para reinstalar desde cero:

```powershell
mkdir C:\Users\pirat\fitbite-design
cd C:\Users\pirat\fitbite-design
npm install react react-dom @excalidraw/excalidraw
npm install -D vite @vitejs/plugin-react
npm run build
```

(En la carpeta también tienen que estar `src/`, `scripts/`, `server.mjs`, `index.html` y `vite.config.mjs`.)

## Dónde se guarda el diseño

- **Automático:** cada cambio se guarda solo en el almacenamiento del navegador (`localStorage`) para `http://127.0.0.1:3000`. Al volver a abrir aparecen tus pantallas.
- **Respaldo manual:** menú de arriba a la izquierda → **Exportar** / **Guardar como...** para bajar un archivo `.excalidraw`. Conviene exportarlo de vez en cuando y guardarlo en el repo (por ejemplo en `docs/diseno/`).
- **No borres los datos del sitio** `127.0.0.1:3000` en el navegador, porque ahí vive el guardado automático.
- Si algo se desordena: menú → **Restaurar plantilla FitBite** vuelve a los colores y pantallas iniciales.

## Lo básico del editor

- **Marco (frame):** cada pantalla. Tecla `F` y arrastra. Para la app de escritorio usa `1440 × 900`.
- **Rectángulo:** `R`; **Elipse:** `O`; **Texto:** `T`; **Línea/flecha:** `L` / `A`; **Seleccionar:** `V`.
- **Mover el lienzo:** rueda del ratón para hacer zoom; `Espacio` + arrastrar (o botón central) para moverte.
- **Duplicar:** `Ctrl+D`; **Agrupar:** `Ctrl+G`; **Deshacer/rehacer:** `Ctrl+Z` / `Ctrl+Y`.
- **Panel derecho:** al seleccionar algo cambias colores, borde, opacidad, tipografía y tamaño.
- **Biblioteca** (arriba a la derecha): puedes guardar ahí tus propios elementos para reutilizarlos.
- **Exportar:** imagen PNG/SVG o archivo `.excalidraw` desde el menú.

## Flujo recomendado para FitBite

1. La plantilla inicial ya trae los colores base y tres marcos de ejemplo (`Splash`, `Inicio`, `POS`).
2. Duplica o crea marcos de `1440 × 900` para: `Inventario`, `Finanzas`, `Empleados`, `Encargos` y `Ajustes`.
3. Usa los colores de `docs/DESIGN.md` y la fuente **Nunito** (ya viene incluida en el editor).
4. Diseña primero lo importante de cada pantalla: barra lateral o navegación, título, botones grandes y tarjetas.
5. Cuando esté aprobado, exporta una imagen de cada pantalla para pasarla a XAML.

## Modo Maestro (verte la pantalla para explicarte)

- Skydive es una función de la app de escritorio de ChatGPT (requiere plan de pago) y no se puede instalar como herramienta aparte aquí. En su lugar hay un **Modo Maestro** local por capturas bajo pedido.
- Script: `C:\Users\pirat\fitbite-design\maestro\capturar-pantalla.ps1` (también hay un `LEEME.md` en esa carpeta).
- Uso: escribes algo como **"Maestro, mira mi pantalla y dime qué hago"**; el agente ejecuta el script, lee `pantalla-actual.png`, ve tu pantalla y te guía paso a paso. Después de cada paso pides otra captura ("listo", "siguiente", "mira otra vez").
- Es bajo pedido (no video continuo), todo queda en esta PC y solo se comparte la imagen dentro de la conversación. La foto se sobrescribe en cada captura y puedes borrarla cuando quieras.

## Notas

- No necesita internet: fuentes, idioma y librerías están locales.
- No usa Docker ni WSL; todo corre con el Node.js que ya tienes instalado.
- El texto del editor está en español (`es-ES`).
- Los archivos del editor no se suben al repositorio; solo los respaldos `.excalidraw` que tú decidas guardar.
