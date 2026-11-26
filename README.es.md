# HelpDesk.NET

[English](README.md) · [Arquitectura](docs/ARCHITECTURE.md) · [Seguridad](docs/SECURITY.md)

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![Angular 22](https://img.shields.io/badge/Angular-22-DD0031?logo=angular&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql&logoColor=white)

Aplicación full stack de help desk para gestionar incidencias desde su creación hasta
su resolución. Es un proyecto educativo y de portfolio que demuestra una API .NET,
un cliente Angular standalone, persistencia relacional, autorización y pruebas automatizadas.

Un equipo de soporte necesita una vista compartida del trabajo sin exponer todas las
solicitudes a todas las cuentas. HelpDesk.NET registra incidencias, asigna responsables
y conserva la conversación y determinados cambios, aplicando permisos en el servidor.

## Funcionalidades

- Creación y consulta de tickets con búsqueda, filtros y paginación.
- Gestión de detalles, prioridad, categoría, asignación y transiciones de estado permitidas.
- Lectura y publicación de comentarios paginados; consulta del historial de actividad.
- Directorio y gestión de roles, con protección del último administrador.
- Registro e inicio de sesión mediante JWT. La sesión del navegador reside en memoria
  y se pierde al recargar.
- Modo demo opcional y aislado con cuentas ficticias compartidas y datos restaurables.

El historial registra cambios de estado, prioridad, categoría y asignación desde la
introducción de la funcionalidad; no reconstruye cambios anteriores. La interfaz
Angular no ofrece eliminación de tickets.

## Roles y permisos

| Rol | Acceso |
| --- | --- |
| **User** | Crear tickets; consultar y comentar los propios. |
| **Technician** | Crear tickets; consultar y comentar los propios o asignados. Cambiar el estado solo de los asignados. |
| **Admin** | Consultar y gestionar todos los tickets, asignar usuarios elegibles y administrar directorio y roles. |

La API aplica los permisos en cada petición; los guards del cliente ayudan a la
navegación. El registro crea un User. El primer Admin se aprovisiona con una herramienta
interactiva independiente; después puede cambiar los roles de otros usuarios.

## Tecnologías

- **Backend:** C#, .NET 10 LTS, ASP.NET Core Minimal APIs, Entity Framework Core y Npgsql.
- **Frontend:** Angular 22, TypeScript, RxJS y SCSS; componentes standalone y formularios reactivos.
- **Base de datos:** PostgreSQL 16; las migraciones EF Core se aplican explícitamente.
- **Validación:** xUnit, ASP.NET Core TestServer, Vitest e integración con PostgreSQL aislado.
- **Preparación de entrega:** imagen Docker multi-stage y workflow de GitHub Actions. Ninguno despliega la aplicación.

## Arquitectura

```mermaid
flowchart LR
    Browser[Navegador / Angular] -->|HTTP y JWT| API[API ASP.NET Core]
    API -->|EF Core / Npgsql| DB[(PostgreSQL)]
    Admin[CLI de primer Admin] -->|operación explícita| DB
    Demo[CLI demo] -->|destino demo verificado| DB
```

Durante el desarrollo, Angular y la API pueden ejecutarse por separado. La imagen de
producción sirve el frontend compilado y la API desde un mismo origen. La demo utiliza
una base independiente y verificada; el diagrama no implica que comparta datos con el
modo normal. Los endpoints se agrupan por funcionalidad en `HelpDesk.Api/Endpoints`,
conservando la estructura sencilla de autorización y reglas de negocio.

## Repositorio

```text
HelpDesk.Api/             API, modelos, autorización, endpoints y migraciones
HelpDesk.Web/             Aplicación Angular
HelpDesk.Tests/           Pruebas .NET unitarias e integración PostgreSQL
HelpDesk.AdminBootstrap/  Herramienta interactiva para el primer Admin
HelpDesk.Demo/            Herramienta privada de inicialización y restauración demo
scripts/                  Validación aislada de PostgreSQL y recuperación
.github/workflows/        Workflow CI; sin despliegue
docs/                     Guías de arquitectura, operación y seguridad
Dockerfile                Imagen multi-stage del frontend y la API
```

## Ejecución local

### Requisitos

- SDK .NET **10.0.115** o un parche posterior de la banda **10.0.1xx**; ver `global.json`.
- Node.js **24.15.0** y npm **11.12.1** son las versiones usadas en CI. Otras versiones
  compatibles figuran en la [tabla de Angular](https://angular.dev/reference/versions).
- PostgreSQL 16 y una **base de desarrollo autorizada explícitamente**, propiedad de un
  rol sin privilegios de superusuario que pueda aplicar las migraciones. No apuntes la
  preparación ni las pruebas a una base que debas conservar sin revisar la operación.
- Python 3 para el ejemplo; Docker y herramientas cliente PostgreSQL para el flujo de
  integración aislado.

### 1. Restaurar y configurar

Desde la raíz del repositorio:

```bash
dotnet restore HelpDesk.NET.slnx --locked-mode
dotnet tool restore --tool-manifest dotnet-tools.json
npm --prefix HelpDesk.Web ci
```

Guarda `ConnectionStrings:DefaultConnection`, `Jwt:Issuer`, `Jwt:Audience` y
`Jwt:SigningKeyBase64` fuera del repositorio. En Development, este ejemplo lee la cadena
sin mostrarla y genera una clave de firma una sola vez:

```bash
python3 - <<'PY'
import base64, getpass, json, secrets, subprocess
connection = getpass.getpass('Cadena de conexión de desarrollo autorizada: ')
if not connection.strip():
    raise SystemExit('La cadena de conexión es obligatoria.')
settings = {
    'ConnectionStrings:DefaultConnection': connection,
    'Jwt:Issuer': 'HelpDesk.Local',
    'Jwt:Audience': 'HelpDesk.Local.Client',
    'Jwt:SigningKeyBase64': base64.b64encode(secrets.token_bytes(64)).decode(),
}
result = subprocess.run(['dotnet', 'user-secrets', 'set', '--project',
    'HelpDesk.Api/HelpDesk.Api.csproj'], input=json.dumps(settings), text=True,
    capture_output=True)
if result.returncode:
    raise SystemExit('No se pudo guardar la configuración de desarrollo.')
print('Configuración de desarrollo guardada fuera del repositorio.')
PY
```

Ejecuta este paso solo al preparar el entorno: generar otra clave invalida los tokens
anteriores. User Secrets no cifra los valores. Consulta [autenticación](docs/AUTHENTICATION.md)
para configurar y proteger los secretos; no los imprimas ni los subas al repositorio.

### 2. Preparar la base y arrancar

Tras verificar el destino y autorizar los cambios de esquema, aplica las migraciones
existentes explícitamente; la API no migra al arrancar:

```bash
dotnet ef database update --project HelpDesk.Api --startup-project HelpDesk.Api --context HelpDeskDbContext -- --environment Development
dotnet run --project HelpDesk.Api --launch-profile http
```

En otra terminal:

```bash
npm --prefix HelpDesk.Web start
```

Abre `http://localhost:4200`. El proxy de desarrollo Angular dirige `/api` a la API en
`http://localhost:5085`. Registra un User desde la interfaz. Para gestionar usuarios,
sigue las [instrucciones de creación del primer Admin](docs/AUTHENTICATION.md#etapa-94-inicialización-del-primer-admin-mediante-cli);
la herramienta exige destino explícito y confirmación interactiva.

## Docker

La imagen se ha construido localmente y se han comprobado su ejecución sin root y sus
sondas frente a una base aislada. Para construirla sin publicarla:

```bash
docker build -t helpdesk:local .
```

Ejecutar la imagen de producción requiere configuración externa de JWT y base de datos,
una base autorizada ya migrada, hosts explícitos y una configuración adecuada de
HTTPS/proxy. Sigue la [guía de producción](docs/DEPLOYMENT.md) antes de ejecutarla; la
imagen no inicializa la base. El despliegue en Render queda aplazado indefinidamente.

## Pruebas

La última validación local superó **759 pruebas .NET** (337 sin PostgreSQL y 422 con
PostgreSQL aislado), **431 pruebas Angular** y **7 pruebas Python** de guardas, sin
fallos ni omisiones en las suites .NET. Es evidencia local, no un badge de CI.

```bash
dotnet build HelpDesk.NET.slnx -c Release --no-restore
dotnet test HelpDesk.NET.slnx -c Release --no-build --no-restore --filter 'Category!=PostgreSQL'
npm --prefix HelpDesk.Web test -- --watch=false
npm --prefix HelpDesk.Web run build -- --configuration production
python3 -m unittest discover -s scripts -p 'test_*.py'
git diff --check
```

Para la integración PostgreSQL, utiliza el flujo aislado existente solo después de
revisar sus requisitos y efectos:

```bash
python3 scripts/ci_postgres.py
```

Crea contenedores, volúmenes, roles y credenciales desechables, aplica las migraciones
existentes y ejecuta los tests; después realiza un ensayo de backup/restauración en un
segundo clúster desechable. Necesita Docker, `psql`, `pg_dump` y `pg_restore`; consulta
[CI y recuperación](docs/CI_RECOVERY.md). Nunca sustituyas los destinos de prueba por
una conexión normal de desarrollo o producción.

## Seguridad y decisiones técnicas

Las contraseñas usan el hasher de ASP.NET Core Identity; la API comprueba firma JWT,
existencia de la cuenta y rol actual. Límites de peticiones y de entrada protegen
escrituras seleccionadas. La visibilidad de tickets se aplica en las consultas y los
cambios concurrentes sensibles usan transacciones y bloqueos PostgreSQL explícitos.
Un hash ficticio reduce diferencias evitables de tiempo en login, pero el registro
sigue revelando un correo existente mediante `409`. Es una limitación documentada, no
una garantía de protección completa frente a enumeración. Ver [seguridad](docs/SECURITY.md)
y [autenticación](docs/AUTHENTICATION.md).

## Documentación y estado

- [Arquitectura y registro de decisiones](docs/ARCHITECTURE.md)
- [Progreso y validación local](docs/PROGRESS.md)
- [Modo demo y limitaciones](docs/DEMO.md)
- [Configuración de producción y preparación Render](docs/DEPLOYMENT.md)
- [CI, integración aislada y recuperación](docs/CI_RECOVERY.md)
- [Desarrollo del frontend](HelpDesk.Web/README.md)

El proyecto está validado localmente y preparado para revisión como portfolio. **No
está desplegado públicamente**; el workflow de GitHub Actions aún necesita una ejecución
real sobre el commit final. El [directorio multimedia](docs/media/README.md) queda reservado para capturas y un
vídeo reales; todavía no se representan aquí.
