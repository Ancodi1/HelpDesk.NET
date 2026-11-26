# HelpDesk.Web

Frontend Angular standalone de HelpDesk.NET. Para requisitos, configuración de la API,
base de datos, roles y arranque completo consulta el [README en español](../README.es.md)
o el [README en inglés](../README.md).

## Desarrollo

Node 24.15.0 y npm 11.12.1 son las versiones usadas en CI. Desde este directorio:

```bash
npm ci
npm start
```

Abrir `http://localhost:4200` y arrancar también la API configurada externamente con
`dotnet run --project HelpDesk.Api --launch-profile http` desde la raíz. El proxy
`src/proxy.conf.json` dirige `/api/**` a `http://localhost:5085`; no se usa en el build
de producción. Reiniciar el servidor de desarrollo si cambia el proxy.

## Funcionalidades y estructura

- `core/auth`: sesión JWT en memoria, interceptor y guards. Recargar pierde la sesión.
- `core/demo` y `core/api`: estado demo y comprobación de disponibilidad de la API.
- `features/auth`, `home` y `admin`: acceso, registro, sesión, inicio y administración.
- `features/tickets`: listado con filtros y paginación, creación, detalle, comentarios,
  historial y gestión según rol. La interfaz no ofrece eliminación de tickets.
- `layout`, `shared` y `styles.scss`: navegación, componentes compartidos y estilos.

La API aplica los permisos; ocultar un control o restringir una ruta en Angular no es
una garantía de seguridad. El modo demo es opcional y está desactivado por defecto.

## Validación

```bash
npm test -- --watch=false
npm run build -- --configuration production
```

Las pruebas Vitest utilizan HTTP simulado; no necesitan una API ni PostgreSQL. La
última validación local pasó 431 pruebas. El recorrido real por roles y las condiciones
de aislamiento se documentan en [PROGRESS.md](../docs/PROGRESS.md).
