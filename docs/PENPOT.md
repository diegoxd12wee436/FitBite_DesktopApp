# Penpot local para FitBite

Penpot es la herramienta de diseño que vamos a usar en lugar de Figma. Es software libre, corre en el navegador y en nuestro caso vive en esta misma PC dentro de WSL + Docker.

## Cómo quedó instalado

- Se instaló **Docker Engine** dentro de la distribución **Ubuntu 26.04** de WSL2 (no se instaló Docker Desktop).
- El archivo de configuración está en `/opt/penpot/docker-compose.yaml` dentro de WSL.
- Penpot quedó en `http://127.0.0.1:9001` y el correo de pruebas (Mailpit) en `http://127.0.0.1:8025`.
- Se generó una clave secreta propia y se desactivó la telemetría.
- Los datos (usuarios, archivos, imágenes) se guardan en volúmenes de Docker, no en el repositorio de FitBite.

## Iniciar Penpot

Abrir PowerShell y ejecutar:

```powershell
wsl -d Ubuntu -u root -- service docker start
wsl -d Ubuntu -u root -- docker compose -f /opt/penpot/docker-compose.yaml up -d
start http://127.0.0.1:9001
```

La primera vez puede tardar un poco mientras arrancan los contenedores. También se puede usar el acceso directo **Iniciar Penpot** que está en el escritorio.

## Detener Penpot

```powershell
wsl -d Ubuntu -u root -- docker compose -f /opt/penpot/docker-compose.yaml stop
```

No se pierde nada: al volver a iniciarlo siguen los archivos y usuarios.

## Ver estado o errores

```powershell
wsl -d Ubuntu -u root -- docker compose -f /opt/penpot/docker-compose.yaml ps
wsl -d Ubuntu -u root -- docker compose -f /opt/penpot/docker-compose.yaml logs -f penpot-backend
```

## Primer uso

1. Abrir `http://127.0.0.1:9001`.
2. Crear una cuenta local con cualquier correo (por ejemplo `abuela@fitbite.local`) y una contraseña. Como la verificación por correo está desactivada, entra directo.
3. Crear un equipo y un proyecto, por ejemplo:
   - Equipo: **FitBite**
   - Proyecto: **App de escritorio**
4. Dentro del proyecto, crear un archivo (por ejemplo **FitBite - Pantallas**) y empezar a diseñar.

## Lo básico de la interfaz

- **Tablero (dashboard)**: lista de equipos, proyectos y archivos.
- **Archivo**: es el lienzo de diseño; dentro hay **páginas** (pages) para separar pantallas o secciones.
- **Capas (layers)**: panel izquierdo con todos los elementos; sirve para seleccionar, ordenar y agrupar.
- **Diseño/propiedades**: panel derecho con tamaño, posición, colores, bordes, tipografía, sombras y exportación.
- **Tablero/Board**: el equivalente al "frame" de Figma. Es la base de cada pantalla (por ejemplo 1440 x 900 para la app de escritorio).
- **Componentes**: elementos reutilizables (botones, tarjetas, campos). Si se cambia el componente principal, cambian sus copias.
- **Prototipo**: conecta pantallas y botones para simular la navegación.

## Atajos útiles

- `V`: seleccionar
- `B`: tablero (board)
- `R`: rectángulo
- `E`: elipse
- `T`: texto
- `P`: pluma (pen)
- `Ctrl + G`: agrupar
- `Ctrl + Z` / `Ctrl + Y`: deshacer / rehacer
- `Ctrl + D`: duplicar
- Rueda del ratón: zoom; `Espacio` + arrastrar: mover el lienzo

## Flujo recomendado para FitBite

1. Crear una página por módulo: `Splash`, `Inicio`, `POS`, `Inventario`, `Finanzas`, `Empleados`, `Encargos`, `Ajustes`.
2. En cada página crear un **board** de 1440 x 900 (o el tamaño de la ventana que definamos).
3. Usar los colores y tipografía de `docs/DESIGN.md`.
4. Crear primero los componentes base: botón primario, botón secundario, tarjeta, campo de texto, tabla y barra lateral.
5. Diseñar las pantallas usando copias de esos componentes.
6. Cuando estén aprobadas, exportar capturas o revisar medidas/colores para pasarlos a XAML.

## Respaldar los diseños

Los diseños viven en PostgreSQL dentro de Docker. Para un respaldo rápido:

```powershell
wsl -d Ubuntu -u root -- bash -c "docker compose -f /opt/penpot/docker-compose.yaml exec -T penpot-postgres pg_dump -U penpot penpot > /opt/penpot/respaldo_penpot.sql"
```

El archivo queda en `/opt/penpot/respaldo_penpot.sql` dentro de WSL. También se puede usar la exportación de cada archivo desde Penpot.

## Notas

- Penpot no es una app de escritorio: se usa en el navegador, pero es local y no depende de la nube.
- Usar siempre `127.0.0.1` y no `localhost`: en esta PC `localhost` intenta IPv6 y WSL no responde por ahí.
- Si se reinicia la PC, ejecutar **Iniciar Penpot** o los comandos de arriba.
- El token y los diseños no se suben al repositorio de FitBite.
