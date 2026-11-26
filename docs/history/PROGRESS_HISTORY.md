> Archivo histórico: describe decisiones, resultados y planes en sus fechas originales.
> Para el estado vigente, consulta [PROGRESS.md](../PROGRESS.md).

# Progreso — HelpDesk.NET

Última actualización: 2026-11-12.

## Dependencias y reproducibilidad — fase 3

SDK mínimo 10.0.115 con latestPatch en la misma banda; CI usa esa versión. Paquetes
ASP.NET/EF y dotnet-ef 10.0.12 → 10.0.15; proveedor Npgsql 10.0.3 → 10.0.4.
Docker usa SDK 10.0.404 y ASP.NET 10.0.15 fijados por digest; npm 11.12.1 como CI.
Acciones oficiales actualizadas dentro de sus majors y fijadas por SHA. Angular y
su lockfile se mantienen: las auditorías npm y NuGet no notificaron vulnerabilidades.
NuGet señala xUnit 2 y sus componentes como Legacy; se conserva para evitar una
migración mayor de pruebas en esta fase. Gitleaks oficial 8.30.1, verificado por
SHA-256, no notificó hallazgos en las referencias Git ni en archivos actuales;
esto no garantiza ausencia de secretos.
Render continúa aplazado indefinidamente. No se ha accedido a PostgreSQL ni se han
ejecutado migraciones, inicializaciones o restauraciones de bases de datos.
Validación: restore NuGet bloqueado y dotnet-ef, npm ci, build .NET Release, 337
pruebas .NET sin PostgreSQL, 431 pruebas Angular, build Angular production y
construcción Docker local. La regresión PostgreSQL y la ejecución real de CI
permanecen pendientes.

## Seguridad y contratos de API — fase 2

Login verifica un hash ficticio generado una vez por instancia cuando falta una
credencial, sin cambiar 401 ni cuotas. Registro conserva el 409 de correo duplicado y
su riesgo de enumeración, pendiente de decisión de contrato. Las respuestas de tickets
usan DTO explícito con el JSON anterior; sin cambios de permisos ni transacciones.
Validación: build .NET sin restore con SDK 10.0.115, 337 pruebas sin PostgreSQL,
431 pruebas Angular y build de producción Angular. El SDK fijado 10.0.114 no está
instalado; pruebas HTTP con PostgreSQL y concurrencia pendientes por restricciones.
Render continúa aplazado indefinidamente.

## Refactorización del backend — fase 1

Los endpoints se organizan en `HelpDesk.Api/Endpoints` por sistema, tickets, usuarios
y autenticación. `Program.cs` mantiene configuración, middleware y arranque. Se han
trasladado los handlers y sus políticas sin cambiar rutas, contratos, validaciones ni
protocolos de bloqueo; los auxiliares compartidos de usuarios permanecen internos.
Render queda aplazado indefinidamente; se conserva la preparación existente.

Validación: build de la solución sin restore con SDK 10.0.115 desde `/tmp`, cero
advertencias y errores; 332 pruebas .NET sin PostgreSQL superadas. El SDK fijado
10.0.114 no está instalado y `global.json` no se ha modificado. Las pruebas PostgreSQL
no se ejecutaron por la restricción de acceso y de migraciones; queda pendiente
validar transacciones y concurrencia en un entorno aislado cuando se autorice.

## Preparación Render/Neon — 12 de noviembre de 2026

Revisados y completados los cambios locales de despliegue: confianza de proxy por IP
exacta, un salto y simetría, sin confianza global ni IPs de Render supuestas. Se registra
el peer antes de procesar forwarded headers. En Production login/registro devuelven 503
si no hay peer confiable, HTTPS o IP final distinta del proxy; no consumen una cuota
compartida por el proxy. Se conservan diez intentos/minuto por IP y el resto de políticas.
Las pruebas simulan transporte/cabeceras y JSON inválido, sin consultar PostgreSQL.

DemoStartup conserva todas las guardas y reintenta lecturas transitorias hasta tres
intentos, con esperas cancelables de 1/2 segundos y recursos nuevos. Credenciales,
permisos, esquema, marca/UUID y cuentas incorrectos no se reintentan. No hay migración,
inicialización, restauración o escritura automática añadida. Angular limita sus
reintentos a GET /api/demo, dos reintentos con pausas 500/1000 ms y timeout por intento.

Health Check Path documentado para Render: /api/health/live, independiente de Neon.
Readiness conserva tres segundos y sus comprobaciones existentes. Dockerfile,
arquitectura de contenedor único, JWT, permisos, usuarios y credenciales sin cambios.
Variables y comprobaciones privadas pendientes en DEPLOYMENT.md; decisión 056 en
ARCHITECTURE.md. Sin conexión a PostgreSQL local/Neon, commit, push ni despliegue.

Validación de esta preparación:

- Angular: 431 pruebas superadas en 38 archivos; build production correcto.
- .NET: build correcto, cero errores/advertencias con SDK 10.0.115 desde /tmp,
  DOTNET_CLI_HOME temporal y sin modificar global.json. SDK fijado 10.0.114 no instalado;
  pendiente reproducir con ese SDK/imagen de CI. Primer intento con SDK fijado falló;
  primer intento con SDK disponible falló por escritura restringida en CLI home.
- VSTest inicialmente abortó por socket de comunicación bloqueado por sandbox;
  repetición fuera del sandbox con Category!=PostgreSQL y conexión habitual vacía:
  332 superadas, cero fallidas/omitidas. El primer pase ejecutable tuvo ocho fallos
  por AllowedHosts configurado tarde en los nuevos hosts de prueba; corregido mediante
  UseSetting, sin relajar la validación de producción.
- No se construyó la imagen Docker completa ni se ejecutaron pruebas con DB real.

Bloqueo de publicación: verificar peer, estabilidad de IPs, número de saltos y semántica
de cabeceras de Render antes de habilitar login público. Confirmar con dos clientes
cuotas independientes, rechazo de cabeceras falsas, HSTS, despertar y sondas tras
redeploy. No se presenta la configuración del proxy como validada en infraestructura.

## Estado vigente — fase 10.7.5.4 refinamiento visual y UX

7 de noviembre de 2026. Refinamiento incremental tras inspección real en Brave, sin
rehacer la estructura de 10.7.5.3. Se conserva todo el trabajo local anterior; sin
commit, push, despliegue ni cambios de backend, autenticación, roles, contratos, datos,
Docker, CI o dependencias. No se crean cuentas ni se escriben datos reales.

Problemas observados antes de modificar código:

- Con las mismas cinco incidencias de prueba, filas de unos 105 px a 1024 px por columna
  de título estrecha; columna de responsable y controles mostraban textos partidos/cortados.
- Cabecera móvil de 117 px, repetición del producto/contexto e iconos ausentes en enlaces
  secundarios. Marca morada que no correspondía al azul del resto del producto.
- Selector Por página de 36 px en móvil y selector de rol de 39 px en tablet pese al
  objetivo táctil de 44 px; la cascada de estilos específicos anulaba parte del global.
- Propiedades repetía estado/prioridad/categoría ya visibles en el encabezado. En tablet
  el order:-1 del lateral cambiaba el orden visual respecto al DOM/teclado.
- Numeración y bloque contextual de acceso sin utilidad operativa; cabeceras y textos
  con peso excesivo, separación amplia y controles de interacción poco uniformes.

Cambios implementados:

- Navegación con iconos propios consistentes, marca azul, selección/foco afinados y menú
  móvil de icono con nombre accesible dinámico. Menú de sesión compacto en móvil.
  Sin alterar rutas, guards ni condiciones de rol.
- Tabla con ID/título alineados, anchos redistribuidos, filas más compactas, focus-within
  y descripción secundaria de una línea. Opciones vacías de filtros más breves bajo sus
  etiquetas; filtros en una fila en anchuras intermedias. Pestañas de vistas solo para
  Technician, donde existen dos vistas reales. Filtros, URL y paginación intactos.
- Tamaños táctiles de selectores, acciones y registro corregidos también en tablet.
- Detalle con propiedades sin duplicados, separación menor entre secciones y orden DOM
  conservado en todos los anchos. Conversación con autor/fecha próximos y compositor
  más breve. Error de comentario asociado mediante aria-describedby al campo inválido;
  límite UTF-16 y borradores/bloqueos conservados.
- Directorio con filas/cabeceras/acciones alineadas, filtros sin margen inferior sobrante
  y edición/confirmaciones existentes conservadas.
- Acceso/registro centrados, sin la columna artificial. Inicio sin monograma decorativo
  ni presentación repetida; accesos y comprobación real del servicio conservados.
- Transiciones breves solo de color/borde, hover útil y foco uniforme; transiciones
  desactivadas con prefers-reduced-motion. Sin animaciones de desplazamiento.
- Pruebas del menú adaptadas para exigir aria-label de apertura/cierre. Se conservan
  todas las comprobaciones anteriores de roles, navegación, formularios y contratos.

Archivos modificados específicamente en esta fase (el diff Git también contiene las
fases anteriores aún sin commit):

- HelpDesk.Web/src/app/features/admin/admin.scss
- HelpDesk.Web/src/app/features/auth/auth-form.scss
- HelpDesk.Web/src/app/features/auth/login/login.html
- HelpDesk.Web/src/app/features/auth/register/register.html
- HelpDesk.Web/src/app/features/home/home.html
- HelpDesk.Web/src/app/features/home/home.scss
- HelpDesk.Web/src/app/features/tickets/_ticket-badges.scss
- HelpDesk.Web/src/app/features/tickets/comments/ticket-comments.html
- HelpDesk.Web/src/app/features/tickets/comments/ticket-comments.scss
- HelpDesk.Web/src/app/features/tickets/create/ticket-create.scss
- HelpDesk.Web/src/app/features/tickets/detail/ticket-detail.html
- HelpDesk.Web/src/app/features/tickets/detail/ticket-detail.scss
- HelpDesk.Web/src/app/features/tickets/ticket-page.scss
- HelpDesk.Web/src/app/features/tickets/ticket-table.html
- HelpDesk.Web/src/app/features/tickets/ticket-table.scss
- HelpDesk.Web/src/app/features/tickets/tickets.html
- HelpDesk.Web/src/app/features/tickets/tickets.scss
- HelpDesk.Web/src/app/layout/app-layout.html
- HelpDesk.Web/src/app/layout/app-layout.scss
- HelpDesk.Web/src/app/layout/app-layout.spec.ts
- HelpDesk.Web/src/app/layout/session-menu.ts
- HelpDesk.Web/src/app/shared/page-header.ts
- HelpDesk.Web/src/app/shared/workspace-icon.ts
- HelpDesk.Web/src/styles.scss
- HelpDesk.Web/public/favicon.svg

Validación ejecutada:

| Comprobación | Resultado |
| --- | --- |
| npm test -- --watch=false | 427 superadas en 38 archivos |
| npm run build -- --configuration production | Correcto, sin advertencias |
| dotnet build --no-restore -m:1 -nr:false | 0 errores y advertencias |
| dotnet test --no-build --no-restore, Category!=PostgreSQL | 316 superadas, 0 fallidas/omitidas |
| git diff --check | Correcto |

Revisión visual: Brave con medidas y capturas a 320/390/768/1024/1440 px, usando build
anterior preservado y build refinado. Admin a las cinco anchuras y User/Technician a
390/1440 px, mediante fixtures HTTP exclusivamente en servidor temporal. Incluye
listado, creación, detalle con conversación/historial, directorio/editor, asignadas,
Inicio, sesión, acceso, registro y demo; vacío/error del listado a 390/1440 px.
No se introducen fixtures ni métricas en la aplicación ni se valida autorización de
backend con esos datos. Sin desbordamiento horizontal en la matriz final. Todos los
button/input/select visibles medidos a 320/390/768 px alcanzan 44 px; se corrigieron
excepciones adicionales del listado tablet y badges partidos en la última revisión.
Con Angular/API reales se verificaron Tab, Escape, cierre por ruta, foco y transiciones
desactivadas al emular prefers-reduced-motion. Comparativas reales y mediciones fuera de Git, disponibles
para revisión; los servidores/perfiles temporales se eliminan al terminar.

Medidas comparables: filas del ejemplo a 1024 px pasan de ~105 a ~67–81 px y cabecera móvil
de 117 a 101 px. Son medidas de esos ejemplos, no alturas fijas para contenido arbitrario.

Angular y API existentes en localhost:4200/5085: health 200 y demo desactivada. Se revisan
Inicio/acceso anónimos contra esos servicios, sin leer datos privados ni hacer escrituras.
No se dispone de cuentas autenticadas de prueba para ese entorno. No se crean cuentas,
se consultan secretos o se cambian datos para capturas. Revisiones de rol/demo con
fixtures se distinguen de la comprobación anónima con API real.

Limitaciones: pendiente revisión autenticada con API/base reales y cuentas autorizadas,
lector de pantalla y zoom real al 200 %. No se repiten pruebas PostgreSQL al no modificar
persistencia/backend. El resultado se entrega para aprobación visual; sin despliegue.

Incidencias de comprobación: un intento de Brave no produjo DevToolsActivePort dentro
del margen de arranque; se cerró el proceso propio y se repitió con margen mayor y perfil
nuevo. Builds simultáneos tardaron excepcionalmente 197 y 430 segundos; terminaron
correctamente y no se cambiaron budgets ni timeouts de tests. El formateador no infería
parser del SVG; el resto de archivos fuente se formateó y el SVG conserva sintaxis válida.
No se presenta ningún intento fallido como comprobación superada.

## Cierre anterior — fase 10.7.5.3 rediseño integral del workspace

7 de noviembre de 2026. Composición visual renovada en todas las vistas. Se conserva
el trabajo local de 10.7.5.2; sin commit, push, despliegue, biblioteca nueva ni cambios
en backend, contratos, autenticación, permisos, persistencia, Docker, CI o recuperación.

Implementado:

- Inicio operativo con accesos según sesión/rol y paneles reales de conexión/acerca de.
  Eliminado HomeIntro y sus tres archivos decorativos; retirados anuncios obsoletos.
- Login/registro con composición de contexto y formulario, cabecera compacta y selección
  demo diferenciada; las validaciones y el envío no se alteran. Aviso demo persistente
  conserva las condiciones de cuentas compartidas, datos ficticios y restauración.
- Listado/Mis incidencias con cabecera y acción, navegación de vistas, búsqueda/filtros
  integrados, tabla densa y resumen Technician compacto. Tabla adaptada a columnas
  disponibles y filas móviles con etiquetas; se conservan filtros, URL, paginación,
  estados vacíos, errores y recuperación de página fuera de rango.
- Creación con formulario principal y ayuda lateral; mismo contrato, validaciones,
  envío único y navegación al ID retornado.
- Detalle con encabezado ID/título/estado/prioridad, descripción/conversación/historial
  en zona principal y propiedades/gestión al lateral. Se conserva una sola instancia
  de cada componente, controles de pending/revisión, permisos y apertura explícita de
  comentarios/historial; no hay peticiones anticipadas ni pestañas que destruyan borradores.
- Comentarios e historial con cronología, cabeceras de sección y compositor identificado.
- Administración con resumen por estado, directorio tabular semántico, presentación
  móvil y editor contextual con todas las confirmaciones existentes.
- Mi sesión con identidad, caducidad y accesos según rol. Navegación con iconos SVG
  originales pequeños; se conserva el menú móvil accesible de 10.7.5.2.
- Componentes standalone nuevos PageHeader y WorkspaceIcon; reutilizados TicketTable,
  TicketManagement, AssignmentPicker, TicketComments, TicketActivities y SessionMenu.
- Pruebas adaptadas a títulos, navegación y directorio; aserciones de composición del
  detalle y semántica del directorio. Servicios y lógica de negocio sin cambios.

Archivos afectados por esta fase (además de los cambios locales previos): app.routes.ts
(solo título/etiqueta de creación), shared/page-header.ts y workspace-icon.ts, layout
AppLayout, features/home (incluida eliminación de home-intro.*), auth login/register y
session, estilos auth-form, tickets/listado/tabla/badges, create, detail/management,
comments, activities y admin. Suites app, auth-routing, home, tickets, create-detail-routing,
detail y admin adaptadas. Código fuente formateado con Prettier instalado, sin dependencias.

Validación final:

| Comprobación ejecutada | Resultado |
| --- | --- |
| npm test -- --watch=false | 427 superadas en 38 archivos |
| npm run build -- --configuration production | Correcto, sin advertencias |
| dotnet build --no-restore -m:1 -nr:false | 0 errores y advertencias |
| dotnet test --no-build --no-restore, Category!=PostgreSQL | 316 superadas, 0 fallidas/omitidas |
| git diff --check | Correcto |
| Brave real, 320/390/768/1024/1440 px, fixtures HTTP | Sin desbordamiento en vistas comprobadas |
| Brave real contra API local, acceso e Inicio anónimos a cinco anchuras | Correcto; Tab/Escape/cierre/foco del menú comprobados |

Matriz visual con fixtures: Admin a las cinco anchuras; User/Technician adicionales a
390 y 1440 px. Incluye listado, detalle con comentarios/historial abiertos, creación,
sesión, Inicio, directorio/editor Admin, asignaciones Technician y acceso demo.
Capturas reales del antes (build de 10.7.5.2 preservado) y después fuera del repositorio,
con el mismo conjunto de respuestas HTTP ficticias y sin conectar a bases reales.
No se incorporan fixtures ni métricas al código de aplicación. Servidores y perfiles
de navegador temporales se eliminan al terminar; capturas conservadas para revisión.

API local /api/health responde 200 y /api/demo enabled=false: se verifican solo vistas
anónimas contra esa API. El sandbox inicialmente bloqueó su detección; la comprobación
con permiso ampliado confirmó disponibilidad. No se dispone de cuentas autenticadas
para esa API: no se crean cuentas ni se realizan escrituras. Roles/demo visuales con
fixtures y pruebas HTTP aisladas no equivalen a validación integral con API/DB reales.

Incidencias resueltas: primer build advertía presupuesto CSS del listado por incluir
todos los estilos ticket-page; se eliminó la inclusión innecesaria conservando estilos
específicos. Primer pase Angular falló por router simulado incompleto tras añadir
RouterLinkActive y causó fallos en cascada; se usa router real con spy de navigate y se
conserva ActivatedRoute controlado (orden de providers corregido). Se corrigió además
el tipo del spy, sin relajar aserciones ni cambiar lógica de aplicación. Fixture visual
inicial tenía totalPages incoherente con pageSize=1 y capitalización de rol; corregida
exclusivamente en el servidor temporal y repetidas capturas comparables. Primer pase
.NET 315/316 por ObjectDisposedException del host en una prueba de configuración JWT;
repetición 316/316 sin cambios de backend/tests. Ningún fallo se cuenta como pase.

Pendiente: aceptación visual del usuario; flujos autenticados contra API real con cuentas
preexistentes autorizadas, revisión con lector de pantalla y zoom real al 200 %. No se
ha repetido suite PostgreSQL porque no se modifica backend/persistencia. La fase no
publica ni da por aprobado el resultado visual: se entrega para revisión en navegador.

## Cierre anterior — fase 10.7.5.2 sistema visual y navegación

7 de noviembre de 2026. Implementación local del sistema visual y AppLayout.
Sin commit, push, despliegue, dependencias nuevas ni cambios de backend, contratos,
autenticación, permisos, datos, Docker o CI. El rediseño específico de las pantallas
queda pendiente de revisión y autorización posterior.

Implementado:

- Tokens globales de paleta azul/pizarra, colores semánticos, tipografía Segoe UI/sistema,
  espacios 4/8/12/16/24/32 px, radios 4/6 px, controles nativos y movimiento reducido.
- AppLayout con lateral persistente de 224 px desde 960 px y cabecera de 56 px en
  escritorio; contenido con márgenes de 24 px, 16 px en móvil. Cabecera puede crecer
  por contenido/zoom. Enlaces operativos según sesión/rol; información secundaria separada.
- Menú móvil desplegable en flujo normal, botón nativo con aria-expanded/controls,
  recorrido Tab nativo, Escape y foco al botón, cierre por enlace/navegación y foco
  al contenido. Los clics modificados para abrir otra pestaña conservan el menú.
- Menú de sesión y aviso demo armonizados. Se conservan las advertencias completas.
  Incidencias permanece marcada en el detalle; Nueva incidencia tiene selección propia.
- Estilos compartidos auth-form, ticket-page, ticket-create y badges consumen los
  tokens. Solo cambios de presentación compartida, sin reorganizar pantallas o formularios.
- Ocho pruebas nuevas de navegación; expectativas de etiquetas/visibilidad actualizadas
  en las suites existentes, conservando comprobaciones de rutas y autorización.

Validación ejecutada:

| Comprobación | Resultado |
| --- | --- |
| npm test -- --watch=false | 427 superadas en 38 archivos |
| npm run build -- --configuration production | Correcto, sin advertencias; inicial 306,81 kB |
| dotnet build HelpDesk.NET.slnx --no-restore -m:1 -nr:false | Correcto, 0 errores/advertencias |
| dotnet test sin PostgreSQL, --no-build --no-restore | 316 superadas, 0 fallidas/omitidas |
| Brave headless, acceso anónimo a 320/390/768/1024/1440 px | Sin desbordamiento horizontal; lateral/cabecera escritorio 224/56 px |
| Brave, menú móvil abierto a 320/390/768 px | Sin desbordamiento; Tab, Escape y recuperación de foco correctos |
| git diff --check | Correcto |
| Contraste calculado de pares de tokens | Texto semántico >= 5,6:1 en pares revisados; borde de campo/blanco 3,16:1 |

La comprobación Brave sirve el build production con respuestas HTTP locales simuladas
para demo desactivada y health; no conecta a la API ni acredita flujos reales por rol.
Servidor y perfil temporales eliminados al terminar. Capturas temporales fuera del repo.
Las pruebas unitarias usan jsdom: el botón móvil se expone explícitamente en su montaje
porque jsdom no aplica media queries; las anchuras se comprueban con Brave.

Incidencias de validación: primer pase 418/419 por etiqueta anterior Tickets; actualizado
el texto esperado a Incidencias. Primer pase nuevo 424/426 por foco de botón oculto en
jsdom; corregido montaje móvil, no debilitadas las aserciones. Pase final 427/427.
VSTest no pudo abrir socket local en sandbox; repetido con permiso ampliado, 316/316.
Una escritura inicial de prueba usó ruta relativa incorrecta y dos invocaciones npm
se lanzaron desde la raíz sin script test; repetidas correctamente en HelpDesk.Web.
Ninguno de esos intentos fallidos se cuenta como validación superada.
Revisión de captura de Inicio a 320 px detectó que min-width:320px en body impedía
absorber el ancho de la barra vertical; cambiado a min-width:0. La comprobación final
compara scrollWidth con clientWidth, incluido Inicio tras seleccionar la ruta.

Pendiente: revisión visual completa autenticada User/Technician/Admin y demo, zoom
real al 200 %, lector de pantalla, y rediseño específico de listados/formularios/detalle.
No se repite PostgreSQL: esta fase no modifica backend ni persistencia. No se declara
accesibilidad completa solo por contraste de tokens y pruebas automáticas.

## Cierre anterior — fase 10.7.5 implementada y validada localmente

6 de noviembre de 2026. CI y ensayo seguro de recuperación preparados. **No se ha
probado GitHub Actions en GitHub**: no hay run remoto, commit, push ni publicación.
No se han conectado bases habituales, cambiado autenticación/roles de aplicación,
referencias csproj, package-lock o esquema. Las migraciones existentes se aplicaron
únicamente mediante fixtures en clústeres Docker nuevos y desechables.

Archivos creados:

- .github/workflows/ci.yml: PR hacia main, push main y workflow_dispatch; restore/build
  Release/tests .NET, PostgreSQL efímero con recuperación real, npm ci/tests/build
  Angular production e imagen Docker sin push. Solo contents:read, acciones oficiales
  por SHA, checkout sin credenciales persistentes y sin cachés/artifacts/secrets.
- global.json (SDK 10.0.114), Directory.Build.props y cuatro packages.lock.json:
  restore bloqueado con hashes transitivos. CI fija Node 24.15.0 y npm 11.12.1.
- scripts/isolated_postgres.py: biblioteca estándar Python, recursos UUID exclusivos,
  puerto dinámico loopback, verificación de ID/montajes/red y clúster Docker/TCP,
  roles y conexiones nuevas; sin destino existente ni configuración habitual.
- scripts/ci_postgres.py: suite con guardias existentes y backup demo seguido de
  restauración en un segundo clúster nuevo, comparando filas/hashes, migraciones,
  secuencias, metadatos de constraints e índices, sin imprimir datos.
- scripts/recovery.py: backup de solo lectura mediante servicio libpq explícito,
  confirmación de origen, archivo nuevo 0600 fuera del repositorio. Restore exige
  RESTORE-ISOLATED, rol no privilegiado, transacción y destino siempre nuevo; elimina
  el ensayo al terminar, sin DROP/clean ni acceso a una base habitual como destino.
- scripts/test_recovery.py: siete guardias sin conexión a bases ni Docker.
- docs/CI_RECOVERY.md: operación, seguridad de PR, fallos, recuperación y validación remota.

Modificados Dockerfile/.dockerignore para restaurar con lockfile y fijar bases por
digest, .gitignore para archivos de backup, README, ARCHITECTURE, DEPLOYMENT y
POSTGRESQL_TESTS. No hay dependencias nuevas de aplicación ni servicios contratados.
Conceptos .NET: SDK fijado, restore reproducible y separación entre build, pruebas y
operación. Las fixtures siguen siendo las únicas que aplican las migraciones de tests.

| Comprobación ejecutada | Resultado final |
| --- | --- |
| dotnet restore HelpDesk.NET.slnx --locked-mode | Correcto en los cuatro proyectos |
| dotnet build Release --no-restore | 0 errores/advertencias |
| dotnet test Category!=PostgreSQL, Release | 316 superadas, 0 fallidas/omitidas; 19 s |
| python3 scripts/ci_postgres.py | 421 PostgreSQL superadas; 36 s, backup y recuperación correctos |
| Recuperación PostgreSQL 16.15 | Origen/copia con iguales filas, migraciones, secuencias y metadatos; constraints validadas |
| Guardias Python (normal y -O) | 7 superadas en cada modo |
| Confirmación CLI equivocada | Rechazada antes de crear entorno |
| npm ci, Node 24.15.0/npm 11.12.1 | Correcto, package-lock conservado |
| npm test -- --watch=false | 419 superadas en 37 archivos |
| npm run build -- --configuration production | Correcto |
| docker build helpdesk:1075 | Correcto, bases por digest y NuGet locked |
| actionlint 1.7.7 | Workflow válido; binario/checksum oficial, sin ShellCheck/pyflakes disponibles |
| git diff --check | Correcto |

Incidencias resueltas: un permiso ampliado expiró en revisión automática; reintento
correcto. Primer lanzador usó red --internal; Docker no publicó el puerto, se rechazó
antes de migrar y se eliminaron sus recursos. Se usa bridge exclusivo con puerto
loopback y verificación de identidad (no se presenta como aislamiento contra código
hostil con acceso a Docker). Primer pase unitario durante builds simultáneos: 315/316,
la ventana de dos segundos del rate limiter transcurrió bajo carga; repetición
secuencial 316/316, sin modificar cuotas, aserciones ni tests de aplicación.

Primera recuperación pasó filas y secuencias. Al ampliar la huella a texto de CHECK,
la comparación falló: PostgreSQL reescribe casts equivalentes varchar→text de arrays
al restaurar. Se diagnosticó únicamente metadatos, sin imprimir filas, y se compara
inventario/tipo/columnas/validación de constraints, definiciones PK/FK/unique e índices,
no igualdad textual de CHECK. El pase final completo repite 421 tests y recuperación
satisfactoriamente. Las guardias son comprobaciones explícitas, activas con python -O.
No se cuenta ningún pase fallido como validación correcta.

Cada invocación creó instancias/roles/contraseñas/redes/volúmenes nuevos sin reutilizar
las instancias históricas de 10.7.4. Directorios privados temporales, dumps y recursos
Docker propios eliminados al terminar, incluidos fallos normales. Sin backups o
credenciales añadidos a Git. La imagen local helpdesk:1075 se conserva, sin publicarla.

Pendiente: autorizar incorporación remota, observar run real de PR, dispatch y push a
main y registrar enlaces/resultados; después configurar check obligatorio y permisos
Actions/forks en GitHub. No se modifica configuración remota desde esta fase. Siguen
manuales proveedor/HTTPS/proxy, secretos exclusivos, permisos de operación, política
de backups/cifrado/retención, objetivos y ensayo RPO/RTO, revisión visual y publicación.
El ensayo no conserva un servicio recuperado ni sustituye restauración operativa
aprobada. Reset de dataset demo es distinto de recuperar una base PostgreSQL completa.

## Cierre anterior — fase 10.7.4 preparada y validada localmente

6 de noviembre de 2026. Sin publicación, contratación, commit o push. Sin cambios
JWT/roles/esquema ni migraciones en bases habituales. Operación pública pendiente.

Archivos nuevos: Dockerfile, .dockerignore, appsettings.Production.json,
Deployment/ProductionHosting.cs, ProductionHostingTests.cs, deploy/runtime-grants.sql
y DEPLOYMENT.md. Program integra hosting; dos fixtures existentes se adaptan a hosts
Production explícitos y sondas nuevas. README y ARCHITECTURE actualizados.

Conceptos .NET: orden del pipeline, middleware de proxy con confianza explícita,
configuración KeyPerFile y separación de disponibilidad de proceso/dependencias.
Angular compilado vive en wwwroot; SDK y Node solo en etapas de construcción.
La imagen se ejecuta con UID 1654. Production exige hosts explícitos; secretos externos,
API con no-store, cabeceras compatibles con Angular y errores HTTP genéricos.
Migraciones separadas y permisos mínimos documentados, sin migración automática.

| Comprobación ejecutada | Resultado |
| --- | --- |
| dotnet build --no-restore -m:1 -nr:false | 0 errores y advertencias |
| dotnet test sin PostgreSQL | 316 superadas, 0 fallidas/omitidas |
| dotnet test Category=PostgreSQL | 421 superadas, 0 fallidas/omitidas |
| npm test -- --watch=false | 419 superadas en 37 archivos |
| docker build helpdesk:1074 | Correcto; Angular production y API Release |
| Imagen final 8ba5c02abe39 | UID 1654; sin Node ni SDK |
| Contenedor read-only, tmpfs /tmp, cap-drop ALL y no-new-privileges | Arranque correcto |
| HTTP mismo origen /, /login, /tickets/1 repetido | HTML SPA idéntico, 200; API desconocida 404 |
| Registro/login y autorización con rol runtime | 201/200, tickets 200 con JWT, anónimo 401, directorio 403 |
| Demo normal y rate limiting login | enabled=false y 429 tras agotar cuota |
| Sondas con PostgreSQL detenido | live 200, ready 503 genérico |
| Export filesystem y metadatos imagen | Sin secretos temporales usados, Node ni SDK; env sin claves/contraseñas |
| Privilegios runtime | Sin CREATE base/esquema, lectura historial EF ni privilegios elevados |
| git diff --check | Correcto |

PostgreSQL: instancias nuevas helpdesk-1074-01b6597a y helpdesk-1074b-04319f59,
redes/volúmenes exclusivos, puerto 127.0.0.1:15440. Identidad Docker/TCP verificada
antes de migrar con fixtures. Solo nueve migraciones existentes en bases aisladas
helpdesk_test_db y helpdesk_demo_db. Suite final: 0/0/0/0 filas ordinarias y
5/8/14/27 demo, nueve migraciones en ambas. Prueba de imagen sobre la primera base
con rol helpdesk_runtime separado; añade una cuenta ficticia exclusivamente allí.
Contenedores API/PostgreSQL detenidos; recursos conservados para inspección. Secretos
y lanzadores temporales bajo /tmp, fuera de Git; no reutilizar en un entorno real.

Incidencias resueltas: sandbox bloqueó Docker e IPC MSBuild; se ejecutaron con permisos
ampliados y compilación de un nodo. Una revisión automática de tests expiró, reintento
correcto. Primer pase sin base detectó fixtures Production sin hosts y orden esperado
de endpoints. Primer pase PostgreSQL: 420/421; catch-all genérico ocultaba 405, corregido
para GET/HEAD y repetido completo en otra instancia nueva. Primer intento de prueba de
imagen chocó con puerto ocupado por esa suite; un enlace de red perdido tras ese fallo
causó ready 503. Se verificaron permisos SELECT, se restauró únicamente la red exclusiva
y se completó la matriz. Auditoría SQL adicional se repitió tras esperar arranque de
PostgreSQL. Ningún intento fallido se cuenta como validación superada. Docker advierte
builder legacy; npm de imagen advierte scripts no aprobados, build Angular correcto.

Pendiente: prueba visual de refresco/navegación en navegador, HTTPS y proxy de proveedor
real (IPs y cabeceras efectivas), digests de imágenes para release, backups/restauración
y revisión de CSP más estricta con nonces/hashes. La validación HTTP repetida de rutas
no equivale a ejecutar Angular en navegador. Demo activada se cubre por sus tests
PostgreSQL/Angular existentes; la imagen se valida con demo desactivada. Cuotas locales
por instancia; gateway requerido para cuota común. No se considera listo un proveedor
concreto ni se ha hecho despliegue público. Guía: DEPLOYMENT.md.

## Cierre anterior — fase 10.7.3 implementada y validada

6 de noviembre de 2026. Preparación de demo de portfolio **desactivada por defecto**.
Solo se inicializaron datos ficticios en Docker de tests; no se han creado credenciales
permanentes para un entorno público, publicado, conectado a datos habituales, hecho
commit o push. No hay migración nueva ni modificación de esquema EF, JWT o políticas
de roles. La operación pública y su infraestructura siguen pendientes.

Implementado:

- DemoSettings/DemoTarget/DemoStartup validan una conexión separada, base/rol exclusivos,
  UUID marcado en metadatos PostgreSQL, privilegios limitados y cuentas al arrancar.
  Sin fallback a DefaultConnection y sin migrar/seed/reset al iniciar la API. El modo
  normal rechaza la base/rol demo por su conexión habitual.
- Backend demo protege IDs 1 User, 2 Technician y 3 Admin privado contra escrituras
  de identidad, incluso administrativas (409). No existen rutas de contraseña o
  eliminación de usuarios. Registro/creación administrativa cerrados solo en demo
  (403). Cuentas no protegidas conservan PUT y fuera de demo no se interceptan cambios.
- Máximos globales demo: 100 tickets, 500 comentarios y 1.000 actividades; candado
  PostgreSQL entre escritores/restauración para evitar carreras. Capacidad agotada
  responde 409 y conserva lecturas/login; se mantienen todos los 429 de 10.7.2.
- Consola HelpDesk.Demo: --check, --initialize y --restore con confirmación UUID.
  Lista cerrada de conexión, sin secretos por argumentos, User Secrets o migraciones.
  Inicializa solo vacío. Restauración transaccional de contenido, sin borrar cuentas,
  cambiar hashes/roles o reciclar IDs de tickets. No hay endpoint ni tarea de reset.
- Dataset: cinco identidades ficticias, ocho tickets (todos los estados, categorías
  y prioridades), asignados/sin asignar, catorce comentarios y veintisiete actividades.
- GET anónimo /api/demo ofrece solo las dos credenciales públicas externas, no-store;
  modo normal devuelve enabled=false. Angular consulta una vez al arrancar, muestra
  aviso persistente/datos ficticios, rellena login por rol sin envío automático, cierra
  visualmente registro y usa mensajes locales para cupos/esperas. Nunca recibe Admin.
- README, ARCHITECTURE, SECURITY, POSTGRESQL_TESTS y nueva DEMO.md actualizados con
  decisiones, preparación separada, operación y matriz manual.

Conceptos trabajados: configuración validada mediante DI y servicio de arranque,
middleware condicionado por modo, coordinación transaccional PostgreSQL entre procesos
y restauración EF Core atómica reutilizando los modelos. Una consola pequeña sigue
el precedente de AdminBootstrap; no se introduce una arquitectura nueva.

| Comprobación ejecutada | Resultado final |
| --- | --- |
| `dotnet build HelpDesk.NET.slnx --no-restore` (cuatro proyectos) | Correcto, 0 errores/advertencias |
| `dotnet test ... --no-build --filter 'Category!=PostgreSQL'` | 313 superadas, 0 fallidas/omitidas |
| Suite Docker `Category=PostgreSQL` | 421 superadas, 0 fallidas/omitidas; 34 segundos |
| Consola compilada real --check / rechazo de confirmación / --restore | Correcto, hashes e identidades conservados y tickets con IDs nuevos |
| `npm run build` en HelpDesk.Web | Correcto, sin advertencias |
| `npm test -- --watch=false` | 419 superadas en 37 archivos, 0 fallidas/omitidas |
| `git diff --check` | Correcto |

18 pruebas nuevas sin PostgreSQL cubren lista de destinos/opciones, confirmación antes
de conectar, configuración optativa, mutaciones protegidas, cierre de creación y
usuarios ficticios. 17 nuevas PostgreSQL cubren credenciales expuestas/exclusión Admin,
los tres accesos después de rechazos, permisos User/Technician, edición de una identidad
normal, cierre de registro, repetición de restore/hashes/URLs antiguas, coherencia de
los datos, los tres topes con recuperación, carrera por la última plaza y rollback de
restore cancelado después de borrar dependencias dentro de la transacción. La espera
real se observa con pg_blocking_pids, sin sleeps como sincronización. También se prueba
rechazo de marca equivocada, inicialización repetida, credenciales publicadas que no
verifican y reutilización del destino demo al desactivar el modo. Las 404 regresiones
PostgreSQL anteriores pasan completas. 15 nuevos casos Angular cubren contratos,
selección de cuenta, registro, banner y errores seguros.

Incidencias de validación resueltas: se actualiza el test que enumeraba las rutas
anónimas para admitir únicamente /api/demo adicional (20 endpoints), conservando sus
aserciones de políticas. Se detectó una ventana de test de 10.7.2 agotada durante
construcción fría de EF bajo carga; se prepara el modelo fuera de la ventana y se
ejecuta la colección temporal sin otras colecciones en paralelo, manteniendo cupos,
duración y aserciones. Un build intermedio falló por Span conservado a través de await
en una aserción nueva, corregida separando la lectura. Primer pase Docker: 404 pasan y
15 casos demo no arrancan porque la fixture suministró una conexión normalizada con
opciones internas rechazadas por la lista cerrada. Se corrige la fixture para usar
la conexión externa original, sin relajar el guardia. El pase final de 421 es el válido.
Dos invocaciones npm desde la raíz sin package.json se repitieron desde HelpDesk.Web;
no se consideran builds superados. No hay nuevas dependencias o lockfiles modificados.

Entorno final nuevo: contenedor helpdesk-1073-d7f0f511, volumen
helpdesk-1073-data-d7f0f511, red exclusiva helpdesk-1073-net-d7f0f511 y puerto
127.0.0.1:15439. ID Docker, montajes, miembros de red, clúster interno/TCP, arranque,
base/rol/marca/privilegios verificados antes de migrar y tras la suite. Se aplican solo
las nueve migraciones existentes a helpdesk_test_db y helpdesk_demo_db de esa instancia
nueva. Final: tests ordinarios 0 usuarios/tickets/comentarios/actividades; demo 5/8/14/27;
ambas con 9 migraciones. La consola real vuelve a verificar identidad y confirma
preservación de hashes al restaurar. Contenedor detenido; volumen/red conservados.
El intento anterior también queda detenido. Estado/credenciales temporales fuera de
Git, en /tmp; instrucciones y límites en POSTGRESQL_TESTS.md.

Pendiente: aprovisionar un entorno público separado con secretos JWT propios, revisar
proxy/HTTPS y validar visualmente en escritorio/móvil. La consola no prepara esquema
ni configura horarios; aplicar migraciones existentes y planificar restauración son
operación privada posterior. Los visitantes comparten cuentas, contenido y cuotas;
pueden agotar escritura hasta restaurar. Los máximos de filas no limitan bloat, logs o
bytes físicos: mantener autovacuum y supervisión/cuotas de disco. Garantías exactas,
alternativas y pasos manuales en [DEMO.md](../DEMO.md). No hay nuevas funcionalidades de
cuentas ni despliegue implícito. Los apartados siguientes son registro histórico.

## Cierre anterior — fase 10.7.2 implementada y validada

6 de noviembre de 2026. Refuerzo previo al despliegue público, sin despliegue,
cambios JWT/roles, arquitectura, migraciones nuevas, datos reales, commit o push.
La auditoría 10.7.1 no aparece versionada; se parte de los hallazgos comunicados
por el usuario y de la auditoría npm reproducida en esta fase.

- Rate limiter integrado: login 10/minuto e IP, registro 5/10 minutos e IP,
  tickets 10/minuto y comentarios 30/minuto por cuenta autorizada. Ventanas fijas,
  sin cola, 429 con error seguro/Retry-After; lecturas sin cuota. Solo IP de conexión,
  sin confiar en encabezados del cliente. Contadores locales por instancia.
- Descripciones hasta 10.000 UTF-16, búsquedas hasta 200, login hasta 128; NUL
  rechazado en título, descripción, nombre, correo, login y búsqueda. Se conserva
  la validación de registro/comentarios y el esquema existente. Formularios/URL
  Angular alineados, mensajes locales para 429 y sin reintentos de escrituras.
- Builder 22.2.4 → 22.2.5, Vite transitivo 8.3.2 → 8.3.5 (deduplicado con la copia
  ya existente del runner). Framework/compiler 22.2.3 → 22.2.5 para resolver los
  pares, CLI 22.2.4 intacta. Sin cambio mayor, force, legacy-peer-deps u overrides.
  Árbol completo y auditoría incluyen dependencias de desarrollo.
- README, AUTHENTICATION, ARCHITECTURE, POSTGRESQL_TESTS y nueva SECURITY.md
  documentan valores, motivos, pruebas, operación con proxy y validación manual.

Conceptos .NET: orden del middleware, políticas y particiones del rate limiter,
DI para probar recuperación con ventanas breves, validación UTF-16 antes de SQL/hash.
RequestLimits configura políticas; Program las aplica solo a los cuatro POST;
UserValidation evita NUL antes de persistencia/snapshots. No se añade una capa.

| Comprobación ejecutada | Resultado final |
| --- | --- |
| `dotnet build HelpDesk.NET.slnx --no-restore` | Correcto; 0 errores/advertencias |
| `dotnet test HelpDesk.NET.slnx --no-build --filter 'Category!=PostgreSQL'` | 295 superadas, 0 fallidas/omitidas |
| Suite `Category=PostgreSQL` mediante lanzador exclusivo | 404 superadas, 0 fallidas/omitidas; 33 segundos |
| `npm run build` en HelpDesk.Web | Correcto, sin advertencias |
| `npm test -- --watch=false` en HelpDesk.Web | 404 superadas en 35 archivos |
| `npm ls --all` | Correcto, sin pares inválidos |
| `npm audit --json` completo | 0 vulnerabilidades conocidas |
| `git diff --check` | Correcto |

Diez casos .NET nuevos sin base: límites/rechazo/recuperación de las cuatro políticas,
cabeceras falsificadas, presupuestos independientes, cuenta compartida entre clientes,
lecturas disponibles, rechazo de textos/login/búsqueda antes de SQL. Dos casos nuevos
PostgreSQL: descripción de 10.000 UTF-16 (emojis), rechazo de PUT inválido conservando
contenido, búsqueda de 200 aceptada y nombre NUL rechazado sin insertar usuario. Se amplían
además los casos existentes de registro para comprobar login con correo normalizado
de 254 caracteres y contraseñas de 15/128, conservando los espacios permitidos.
Ocho casos Angular nuevos: descripción inválida/frontera, NUL, login y búsqueda URL.

Incidencias resueltas durante la validación: build inicial del sandbox falló sin
diagnóstico; compilación con acceso normal detectó un using equivocado en el archivo
nuevo, corregido. Los builds finales pasan. Instalaciones npm solo de builder dieron
ERESOLVE por pares; se resolvió con parches Angular coherentes, sin forzar. Primer pase
PostgreSQL: 379 correctas y 23 rechazos por compartir IP de TestServer. La fábrica
simula ahora una IP por HttpClient exclusivamente en tests; se conservan cuotas reales
y aserciones. La suite final completa de 404 pasa. Auditoría npm inicial sin red falló;
se repitió con acceso al registro. Ninguno de esos intentos se considera validación
superada. Un comando build Angular se lanzó desde la raíz sin package.json y se repitió
correctamente desde HelpDesk.Web.

PostgreSQL: nuevo Docker `helpdesk-1072-5af3583c`, volumen/red exclusivos y puerto
127.0.0.1:15438. Identidad exacta del contenedor, red, volumen, clúster TCP/interno,
hora de arranque, base y rol limitado verificados antes de migrar y después de cada
suite. Se aplicaron solo las nueve migraciones existentes en esta instancia nueva;
ninguna en la base habitual. Auditoría final: cero usuarios/tickets/comentarios/
actividades y nueve migraciones. Contenedor detenido; recursos conservados.
Lanzador/estado/credenciales efímeros en /tmp, fuera de Git; detalles en POSTGRESQL_TESTS.

Pendiente: revisión visual/manual y topología del despliegue. Tras proxy se comparte
cupo anónimo hasta configurar una lista explícita de proxies confiables. Múltiples
instancias necesitan cuota común en gateway si se requiere un límite compartido;
los límites locales no resuelven DDoS ni ataques distribuidos. La diferencia temporal
del login sigue existente. Matriz manual y garantías exactas en [SECURITY.md](../SECURITY.md).
Los apartados siguientes conservan el registro histórico.

## Cierre anterior — fase 10.6.2.2 historial implementado y validado

Historial automático de cambios efectivos de estado, prioridad, categoría y responsable. TicketActivity conserva actor y nombres históricos de responsables, valores anterior/nuevo y fecha UTC. GET autenticado con TicketAccess, 404 indistinguible y cursor ID descendente (20 por defecto, 100 máximo). Sin rutas públicas para crear/editar/eliminar actividades. El historial comienza con esta implementación, sin reconstrucción de cambios anteriores.

Cambio y actividad se guardan juntos con EF Core dentro de una transacción ReadCommitted y FOR UPDATE del ticket. Assignment bloquea usuarios anterior/nuevo por ID antes del ticket, también al desasignar; revalida la asignación observada y reintenta solo antes de escribir (máximo tres intentos). No genera actividad ante repetición, validación fallida, rechazo de permisos o rollback. DELETE conserva comentarios y actividades con 409/códigos ticket_has_comments y ticket_has_activities; sin ambos mantiene 204. Sin cambios JWT, permisos, dependencias ni protección del último Admin.

Angular incorpora Historial de actividad bajo demanda, carga/vacío/error/reintento, Cargar anteriores, fechas locales y valores traducidos con texto seguro. Lee independientemente del ticket/comentarios, cancela respuestas obsoletas y refresca el historial abierto después de una modificación confirmada. Sin directorio para nombres históricos, sondeo o WebSockets.

### Validación de 10.6.2.2 — 4 de noviembre de 2026

Se encontraron cambios pendientes de esta fase al comprobar Git; se conservaron y completaron, sin commit ni push. No hubo migraciones destructivas ni cambios importantes de arquitectura. Concepto trabajado: transacciones explícitas de EF Core, atomicidad entre dos entidades y bloqueos PostgreSQL coherentes para leer el valor anterior sin carreras.

| Comprobación ejecutada | Resultado final |
| --- | --- |
| dotnet build HelpDesk.NET.slnx --no-restore | Correcto, 0 errores/advertencias |
| dotnet test ... --no-build --filter 'Category!=PostgreSQL' | 285 superadas, 0 fallidas/omitidas |
| Lanzador Docker exclusivo con filtro Category=PostgreSQL | 402 superadas, 0 fallidas/omitidas; 38 segundos |
| npm run build | Correcto, sin advertencias |
| npm test -- --watch=false | 396 superadas en 35 archivos, 0 fallidas/omitidas |
| Auditoría Docker tras las suites | 0 usuarios/tickets/comentarios/actividades, 9 migraciones; 0 deadlocks, esperas o transacciones pendientes |
| git diff --check | Correcto |

Las primeras ejecuciones parciales pasaron: 34 PostgreSQL de actividades y 25 Angular del servicio/componente. La suite PostgreSQL intermedia pasó 389 casos antes de ampliar integridad y orden de bloqueo; la suite final de 402 es la vigente. Incluye 64 casos nuevos de actividad y las regresiones anteriores de comentarios, estados, asignaciones, roles, bootstrap y los doce casos de último Admin. Concurrencia nueva: 19 casos coordinados por interceptores y pg_blocking_pids, sin sleeps como sincronización. Comprueba cambios iguales/diferentes, borrado en ambos órdenes, visibilidad tras reasignar y bloqueo del usuario anterior antes del ticket. Se adaptan dos probes anteriores al FOR UPDATE explícito de assignment, sin eliminar sus aserciones.

El primer build dentro del sandbox terminó con código 1 sin diagnóstico (0 errores/advertencias); repetido con acceso normal a las herramientas pasó. No se presenta ese primer intento como correcto. Docker también requirió ejecución fuera del sandbox por permisos del socket. Todas las comprobaciones finales anteriores se ejecutaron realmente.

Migración **20261104211800_AddTicketActivities** revisada como aditiva y aplicada únicamente al nuevo Docker exclusivo `helpdesk-activities-pg-20261104`, publicado solo en 127.0.0.1:15437, con volumen/red propios y credenciales efímeras externas. Identidad Docker/TCP, montajes y rol limitado verificados antes de cualquier migración/suite y después de cada suite. El Docker previo con preparación manual de comentarios quedó intacto; no se reutilizaron sus datos. Detalles operativos en POSTGRESQL_TESTS.md.

Archivos creados/modificados en esta fase (incluyen los cambios pendientes conservados):

- API: HelpDesk.Api/Program.cs, Data/HelpDeskDbContext.cs, Models/TicketActivity.cs y DTOs/TicketActivityDto.cs.
- Migraciones: HelpDesk.Api/Migrations/20261104211800_AddTicketActivities.cs, su Designer.cs y HelpDeskDbContextModelSnapshot.cs.
- .NET: HelpDesk.Tests/AuthorizationEndpointTests.cs, TicketActivityTests.cs e Integration/TicketEndpointsTests.cs, TicketEndpointsTests.Activities.cs, TicketEndpointsTests.ActivitiesConcurrency.cs, TicketEndpointsTests.CommentsConcurrency.cs y TicketEndpointsTests.RoleConcurrency.cs.
- Angular: HelpDesk.Web/src/app/features/tickets/detail/ticket-detail.ts y ticket-detail.html; activities/activity.service.ts, activity.service.spec.ts, activity.testing.ts, ticket-activities.ts, ticket-activities.html, ticket-activities.spec.ts y activities-routing.spec.ts.
- Documentación: README.md, docs/PROGRESS.md, docs/ARCHITECTURE.md y docs/POSTGRESQL_TESTS.md.

Limitaciones y siguiente paso: revisión visual autenticada pendiente en un destino manual aislado; procedimiento detallado en README, sección Historial de actividad. La base habitual no se ha migrado ni utilizado y necesitará un despliegue separado autorizado. El historial no audita SQL externo ni modificaciones anteriores. El entorno temporal depende de /tmp; no usarlo si faltan sus archivos ni sustituirlo por desarrollo. No hay commit/push. Los apartados siguientes conservan el registro histórico.

## Preparación de validación manual del historial — 4 de noviembre de 2026

Reutilizado el Docker manual `helpdesk-1061-pg-33937133`, volumen/red exclusivos,
127.0.0.1:15436 y clúster 7704264910117584940. Se arrancó únicamente ese
PostgreSQL y se verificaron identidad interna/TCP, montajes, red, bases y
rol limitado antes de migrar/preparar. AddTicketComments estaba aplicada;
AddTicketActivities se aplicó únicamente aquí: nueve migraciones confirmadas.
No se utilizó la base habitual ni se ejecutaron suites automáticas sobre
los datos manuales.

Faltaban /tmp/helpdesk-manual.py y los secretos temporales. Se recuperó el
lanzador usando credenciales de conexión y clave JWT solo en memoria,
sin nuevos secretos persistidos; el archivo requerido por el montaje
existente se recreó vacío. Las tres cuentas previas 899–901 se conservan,
todavía sin credencial: el usuario debe establecerlas con passwords sin eco.
Se conservaron los seis tickets 1160–1165 y los 25 comentarios de 1160.

Nuevos tickets: 1166 cambios, 1167 paginación, 1168 vacío y 1169 solo Admin.
1167 tiene 25 actividades generadas mediante PATCH autenticados reales,
sin insertar historial por SQL. La API temporal se detuvo después de
verificar HTTP 20+5, cursor final y autoría; JWT y credenciales solo en
memoria. PostgreSQL queda arrancado para la sesión manual. API/Angular
se inician con los comandos exactos de MANUAL_ACTIVITIES.md.

Comprobaciones operativas: sintaxis Python, compilación del auxiliar .NET,
identidad/roles/migraciones, conservación de datos anteriores y paginación
HTTP real. No se cambiaron fuentes de aplicación ni arquitectura; las suites
automatizadas anteriores no se repitieron contra esta base manual. Login
con las contraseñas elegidas y revisión visual quedan pendientes del usuario.
Documentación de comentarios actualizada al lanzador recuperado, nueva guía
[MANUAL_ACTIVITIES.md](../MANUAL_ACTIVITIES.md) y referencia en POSTGRESQL_TESTS.md.
Sin commit ni push.

## Preparación de validación manual de comentarios — 4 de noviembre de 2026

Reutilizado el contenedor aislado `helpdesk-1061-pg-33937133`, con volumen/red
exclusivos y puerto loopback 15436. Identidad interna/TCP verificada; ocho
migraciones, incluida AddTicketComments, ya aplicadas. Sin nuevas migraciones.
Se recuperaron las credenciales temporales desaparecidas sin recrear el volumen.
Preparadas tres cuentas (Admin/Technician/User) sin contraseña, seis tickets
1160–1165 y 25 comentarios en 1160. Contraseñas pendientes de entrada local
oculta; lanzador temporal fuera de Git para establecerlas y arrancar la API
exclusivamente contra pruebas. Contenedor arrancado, revisión visual pendiente.

Procedimiento, comandos absolutos y matriz de validación en
[MANUAL_COMMENTS.md](../MANUAL_COMMENTS.md). No se modificó código/configuración
habitual ni arquitectura; sin tests/migraciones sobre la base habitual, commit
o push. Verificación operativa real de aislamiento/esquema/datos y sintaxis
del lanzador; builds y suites anteriores no repetidos en esta preparación.

## Etapa 9.4 — completada (base del backend)

Cierre funcional confirmado por el usuario el 27 de octubre de 2026: primer administrador creado con `HelpDesk.AdminBootstrap`, ID 3 y rol Admin. Acceso recuperado mediante una herramienta temporal externa al repositorio; esa intervención no incorpora una funcionalidad permanente de recuperación. Se conservan tres usuarios y seis tickets. API arrancada en Development, login HTTP 200, directorio administrativo sin token HTTP 401 y con JWT del administrador HTTP 200; cuenta ID 3 identificada correctamente en la respuesta.

La consola y la API comparten `PasswordHasher<User>` V3 y 210.000 iteraciones. La contraseña debe tener entre 15 y 128 unidades UTF-16; se introduce dos veces sin eco. Procedimiento operativo en [AUTHENTICATION.md](../AUTHENTICATION.md#etapa-94-inicialización-del-primer-admin-mediante-cli).

El usuario confirma la suite completa superada: **257 pruebas sin PostgreSQL y 281 con PostgreSQL; total 538 superadas y 0 fallidas**. Build anterior: 0 errores y 0 advertencias. Auditoría de aislamiento PostgreSQL superada. Las referencias a pruebas pendientes en los apartados históricos siguientes describen el estado de aquellas sesiones y quedan resueltas por esta confirmación final.

## Funcionalidades completadas

- Contexto educativo, reglas de trabajo y decisiones iniciales documentados.
- Solución `HelpDesk.NET.slnx` creada.
- Proyecto ASP.NET Core Web API `HelpDesk.Api` creado para `net10.0` y añadido a la solución.
- Arranque mínimo en `Program.cs`, sin el ejemplo WeatherForecast.
- Primer endpoint Minimal API: `GET /api/health`, que devuelve HTTP 200 y JSON `{"status":"ok"}` mediante `app.MapGet()`.
- Configuración de aplicación y perfil HTTP local conservados. Dependencias de EF Core y PostgreSQL añadidas en la etapa de preparación.

- Primer modelo de dominio `Ticket` creado en `HelpDesk.Api/Models/Ticket.cs`, con únicamente `Id` (`int`), `Title` (`string`), `Description` (`string`) y `CreatedAt` (`DateTime`).

- Endpoint `GET /api/tickets`: listado paginado con filtros combinables y búsqueda literal sin distinguir mayúsculas; devuelve `items`, `totalCount`, `page`, `pageSize` y `totalPages` (etapa del 21 de octubre).

- Endpoint `GET /api/tickets/{id}`: recibe `int id` y `HelpDeskDbContext`, y consulta PostgreSQL con `await dbContext.Tickets.FirstOrDefaultAsync(ticket => ticket.Id == id)`. Devuelve HTTP 200 con el ticket o HTTP 404 sin cuerpo si no existe.

- Endpoint `POST /api/tickets`: recibe `CreateTicketDto` y `HelpDeskDbContext` mediante DI, conserva `ValidateTicket` y construye un `Ticket` con los textos y `CreatedAt = DateTime.UtcNow`, sin asignar ID. Usa `dbContext.Tickets.Add(ticket)` y `await dbContext.SaveChangesAsync()`; PostgreSQL genera el ID y EF Core lo incorpora al objeto antes de devolver HTTP 201 con JSON y cabecera `Location` mediante `Results.Created`.

- Validación compartida de POST y PUT mediante la función local `ValidateTicket` en `Program.cs`: título obligatorio con máximo de 100 caracteres y descripción obligatoria. Se rechazan campos ausentes, `null`, vacíos o compuestos solamente por espacios con HTTP 400 y JSON `{"error":"mensaje explicativo"}`. Se devuelve el primer error sin añadir ni modificar tickets.

- Primer DTO `CreateTicketDto` creado en `HelpDesk.Api/DTOs/CreateTicketDto.cs`, con únicamente `Title` y `Description`. Separa la entrada del POST del modelo de dominio.

- Endpoint `PUT /api/tickets/{id}` con `UpdateTicketDto` (`Title` y `Description`): inyecta `HelpDeskDbContext`, busca con `FirstOrDefaultAsync`, devuelve 404 si no existe y conserva `ValidateTicket` con respuesta 400. Actualiza únicamente los textos de la entidad seguida por EF Core y guarda con `SaveChangesAsync`. Conserva ID y fecha de creación y devuelve HTTP 200 con el ticket actualizado.

- Endpoint `DELETE /api/tickets/{id}`: consulta PostgreSQL con `FirstOrDefaultAsync`, devuelve 404 si no existe o elimina mediante `Remove` y `SaveChangesAsync`, devolviendo 204 sin cuerpo.

- Preparación de PostgreSQL y EF Core: paquetes EF Core/Design `10.0.12` y Npgsql EF Core `10.0.3`; `Data/HelpDeskDbContext.cs`, `DbSet<Ticket>` y mapeo del modelo; contexto registrado mediante DI y cadena de conexión externa `ConnectionStrings:DefaultConnection` con User Secrets o variable de entorno. Guía Linux Mint 22.3 en `docs/POSTGRESQL.md`. Migración `InitialCreate` aplicada por el desarrollador; los dos GET ya consultan PostgreSQL.

`Ticket` se utiliza para la colección y las respuestas; POST y PUT reciben sus respectivos DTOs. Todo el CRUD utiliza PostgreSQL; la lista temporal ya no existe.

## Cierre de sesión — 8 de octubre de 2026

Integración local de EF Core con PostgreSQL confirmada. El proyecto sigue en `net10.0`, con EF Core/Design 10.0.12, Npgsql EF Core 10.0.3 y herramienta local `dotnet-ef` 10.0.12. `HelpDeskDbContext` se registra con `AddDbContext`/`UseNpgsql`, recibe opciones por constructor y expone `DbSet<Ticket>`. Configura clave identity, título obligatorio/máximo 100, descripción obligatoria y fecha UTC (`timestamp with time zone`). La conexión se obtiene de `ConnectionStrings:DefaultConnection`, sin credenciales en archivos del repositorio.

PostgreSQL 16.15 y la base `helpdesk_db` se verificaron mediante SELECT. El historial `__EFMigrationsHistory` contiene `20261008093411_InitialCreate`: la migración está aplicada. Los archivos de migración y snapshot están presentes localmente. Esta revisión no aplicó migraciones ni escribió datos.

Los dos GET están implementados con EF Core: contexto inyectado, `ToListAsync` para el listado y `FirstOrDefaultAsync` por ID. POST, PUT y DELETE siguen utilizando `List<Ticket>` con los tres ejemplos iniciales, DTOs y validación manual compartida. No se utiliza `SaveChanges` todavía. Los cambios de esos endpoints no se reflejan en GET; la persistencia de escrituras no está implementada.

Comprobaciones de cierre:

- `dotnet build HelpDesk.NET.slnx`: correcto, 0 errores y 0 advertencias.
- `dotnet ef migrations list --no-build --project HelpDesk.Api --startup-project HelpDesk.Api --context HelpDeskDbContext -- --environment Development`: consulta del historial correcta; `InitialCreate` aparece aplicada, sin marca Pending.
- SELECT de solo lectura confirmó `helpdesk_db` y PostgreSQL `16.15`.
- Arranque en Development con User Secrets. GET `/api/tickets`: HTTP 200, `application/json` y `[]`. GET `/api/tickets/2147483647`: HTTP 404 sin cuerpo. Health: HTTP 200 y JSON esperado. Verificados mediante aserciones y consultas SQL registradas por EF Core.
- Tabla vacía: no se comprobó la rama 200 del GET por ID existente. No se añadieron datos de prueba.
- Se revisaron los 20 archivos versionados o no ignorados, configuración y migraciones buscando contraseñas, cadenas con credenciales, claves privadas y nombres de archivos sensibles. No se detectaron secretos; el único ejemplo de contraseña usa un marcador. No se mostró ni modificó User Secrets.
- Staging vacío: ningún archivo preparado para commit. Hay cambios locales y archivos nuevos de la integración pendientes de versionar; no se hizo commit ni push.
- No se ejecutó `dotnet test`: no hay proyectos de tests automatizados. Las comprobaciones HTTP/SQL se ejecutaron con autorización fuera del sandbox por el bloqueo de sockets. Servidor detenido.
- Solo se actualizó documentación en este cierre; código, arquitectura y funcionalidades no se modificaron.

## Avance — 13 de octubre de 2026

POST migrado a EF Core, conservando DTO, validación y contrato HTTP. Solo cambió este endpoint en `Program.cs`; PUT, DELETE y su lista temporal permanecen intactos. No se modificó el modelo ni se generaron o aplicaron migraciones. El cierre del 8 de octubre anterior es un registro histórico.

Comprobaciones realizadas:

- `dotnet build HelpDesk.NET.slnx`: correcto, 0 errores y 0 advertencias.
- `dotnet test HelpDesk.NET.slnx --no-restore`: terminó con código 0; no hay proyectos de tests ni casos automatizados ejecutados.
- Nueve POST inválidos (campos ausentes, null, vacíos, espacios y título de 101 caracteres): HTTP 400 con mensaje `error`; listado idéntico antes y después.
- Un POST válido: HTTP 201, textos esperados, fecha UTC, ID 1 generado y `Location: /api/tickets/1`.
- Ambos GET: HTTP 200 y ticket creado recuperado. Tras detener y arrancar nuevamente la API, ambos GET conservan el ticket.
- La comparación de fechas tiene en cuenta que PostgreSQL conserva microsegundos (seis decimales), mientras el objeto recién creado puede devolver siete decimales de .NET.
- La tabla estaba vacía antes de las pruebas. Se dejó un único ticket de prueba persistido; no se eliminaron datos ni se llamó a PUT o DELETE.
- El sandbox bloqueó sockets al arrancar la API y realizar peticiones. Las comprobaciones HTTP se completaron fuera del sandbox con autorización. API detenida al terminar.
- No se hizo commit ni push.

## Avance de PUT — 13 de octubre de 2026

PUT migrado a PostgreSQL con seguimiento de entidades de EF Core y guardado asíncrono. Conserva DTO, validación y respuestas 200/400/404; solo actualiza Title y Description. GET, POST, DELETE y la lista temporal no se modificaron en esta etapa. Sin cambios de modelo, migraciones ni capas adicionales.

Comprobaciones realizadas:

- `dotnet build HelpDesk.NET.slnx`: correcto, 0 errores y 0 advertencias.
- `dotnet test HelpDesk.NET.slnx --no-restore`: código 0; no existen proyectos de tests automatizados ni casos ejecutados.
- Ticket exclusivo de prueba creado mediante POST (ID 5). PUT válido: 200 con textos actualizados, conservando ID y CreatedAt incluso al enviar esos campos adicionales en JSON. Repetir PUT mantiene el mismo resultado.
- Nueve PUT inválidos (campos ausentes, null, vacíos, espacios y título de 101 caracteres): 400 con mensaje de error. Un GET después de cada petición confirmó que el ticket no cambió.
- PUT por ID comprobado como inexistente: 404 sin cuerpo, tanto con textos válidos como con entrada inválida; se conserva la búsqueda antes de validar.
- GET por ID y listado confirmaron los cambios persistidos mediante nuevas peticiones. Los cuatro tickets previos permanecieron intactos; se dejó el ticket de prueba actualizado, sin borrar datos.
- El sandbox bloqueó el arranque y las peticiones por restricciones de sockets; las pruebas HTTP se completaron con autorización fuera del sandbox. API detenida al terminar.
- No se hizo commit ni push.

## Problemas conocidos

- `AddTicketStatus` aplicada por el desarrollador; seis tickets existentes verificados con `Open` antes de esta etapa. PATCH validado contra PostgreSQL en esta tarea.
- POST ya no depende de `Max + 1`: los anteriores problemas con lista vacía, reutilización del máximo eliminado y cálculo concurrente de IDs quedan resueltos al delegar la generación en PostgreSQL.
- SDK comprobado: .NET 10.0.112; runtime ASP.NET Core 10.0.12.
- `HelpDesk.Tests`: 16 pruebas unitarias de transiciones y una prueba de integración HTTP de health con WebApplicationFactory. Registro histórico de etapa 8.3: 120 casos sin PostgreSQL superados y 245 casos PostgreSQL descubiertos; la suite actual figura al final en etapa 9.1. Los de base no se ejecutaron en la etapa 8.3 por configuración ausente; guía en POSTGRESQL_TESTS.md.
- Conflicto MSB3277 resuelto: referencia explícita a Microsoft.EntityFrameworkCore.Relational 10.0.12 en la API, propagada a Tests. Restore, build y 16 tests sin advertencias.
- Las rutas sin un endpoint registrado devolverán 404.

## Próximos pasos

Estos pasos son orientativos y requieren una tarea solicitada:

1. Ampliar las funcionalidades del dominio únicamente mediante tareas solicitadas; las transiciones de estado ya están implementadas.
2. Incorporar comentarios e historial por tareas concretas. Relaciones y asignación de técnicos, endpoints GET/POST/PUT de usuarios, categorías, prioridades y transiciones ya están implementados.
3. Continuar el frontend Angular por fases solicitadas (la base 10.1 ya está implementada), ampliar las pruebas automatizadas e incorporar Docker cuando aporte valor. Autenticación, autorización y primer administrador ya están implementados.

Cada cambio importante debe actualizar este documento y, si afecta al diseño, `ARCHITECTURE.md`.

## Avance — 20 de octubre de 2026

La revisión local confirma CRUD completo con EF Core y PostgreSQL, incluido DELETE, sin lista temporal. Las cinco pruebas HTTP principales superadas son un resultado comunicado por el desarrollador; no se han repetido en esta tarea. Los apartados fechados anteriores conservan el estado histórico.

Añadidos `Models/TicketStatus.cs` (`Open`, `InProgress`, `Resolved`, `Closed`) y `Ticket.Status`, inicializado explícitamente en `Open`. El contexto convierte el enum a cadena y configura `Open` como valor predeterminado de la columna. Generada `20261020092721_AddTicketStatus`, con Designer y snapshot actualizados. No se han modificado endpoints, DTOs ni implementado reglas de transición.

Verificaciones:

- `dotnet build HelpDesk.NET.slnx`: correcto, 0 errores y 0 advertencias.
- `dotnet test HelpDesk.NET.slnx --no-restore`: código 0; no hay proyectos de tests ni casos automatizados ejecutados.
- Revisados Up, Down, Designer, snapshot y SQL generado. Up solo añade `Status` (`text NOT NULL DEFAULT 'Open'`): conserva filas y columnas existentes y asignará `Open` a los tickets previos al aplicarse. Down solo elimina esa columna y perdería sus valores de estado al revertir.
- La primera generación de SQL con `--no-build` no encontró la migración porque el ensamblado aún era el anterior; repetida correctamente tras el build.
- No se ha ejecutado `dotnet ef database update`, aplicado SQL ni comprobado el cambio sobre datos reales. No se ejecutaron pruebas HTTP contra el esquema anterior.
- La conversión a texto es de persistencia; JSON mantiene la serialización numérica predeterminada del enum. Las respuestas basadas en `Ticket` incorporarán `status` al utilizar el modelo actualizado.
- Sin commit ni push.

## Avance de PATCH de estado — 20 de octubre de 2026

El desarrollador confirmó `AddTicketStatus` aplicada y seis tickets existentes con `Open`. Añadidos `DTOs/UpdateTicketStatusDto.cs` con `string? Status` y `PATCH /api/tickets/{id}/status` en `Program.cs`. Consulta mediante `FirstOrDefaultAsync`, devuelve 404 si no existe y valida los nombres exactos con `Enum.IsDefined` antes de convertir con `Enum.Parse<TicketStatus>`. Solo asigna Status y guarda mediante `SaveChangesAsync`; responde 200 con Ticket. No hay reglas de transición.

Los valores desconocidos, cadenas numéricas, null, ausentes, vacíos, grafías distintas y combinaciones de nombres devuelven 400; un número JSON devuelve 400 durante la deserialización, antes del handler. La búsqueda precede a la validación de texto. Las respuestas mantienen el enum numérico en JSON. Los campos adicionales de entrada se ignoran y no modifican otras propiedades.

Verificaciones realizadas:

- `dotnet build HelpDesk.NET.slnx`: correcto, 0 errores y 0 advertencias.
- `dotnet test HelpDesk.NET.slnx --no-restore`: código 0, sin proyectos de tests ni casos automatizados ejecutados.
- PATCH con cada estado (`Open`, `InProgress`, `Resolved`, `Closed`): 200; GET independiente confirmó cada valor persistido.
- Ocho entradas inválidas: `Unknown`, número JSON 1, cadena `"1"`, null, campo ausente, vacío, `open` y `Open, Closed`: 400; GET después de cada petición confirmó que no había cambios.
- ID comprobado como inexistente mediante GET: PATCH con estado válido devolvió 404.
- Id, Title, Description y CreatedAt intactos en todas las respuestas y GET, incluso enviando otros valores para esas propiedades en PATCH.
- Estado original restaurado mediante PATCH; comparación final del listado completo confirmó los seis tickets idénticos al inicio, sin crear ni borrar registros.
- El sandbox bloqueó los sockets del servidor y del cliente; pruebas HTTP completadas fuera del sandbox con autorización. API de pruebas detenida.
- GET, POST, PUT y DELETE conservan sus handlers; se comprobó GET, sin repetir escrituras POST/PUT/DELETE en esta tarea. Sin nuevas migraciones, cambios de esquema, servicios ni repositorios. Sin commit ni push.

## Serialización JSON de enums — 20 de octubre de 2026

Configuración centralizada en `Program.cs` mediante `ConfigureHttpJsonOptions` y `JsonStringEnumConverter`. Las respuestas de las Minimal APIs representan TicketStatus con sus nombres, por ejemplo `"status":"Resolved"`. Las referencias anteriores a JSON numérico describen el comportamiento histórico. El enum C# y su conversión a texto en PostgreSQL permanecen intactos. El DTO de PATCH sigue siendo string nullable y conserva toda su validación explícita; no se modifican handlers, esquema, migraciones ni dependencias.

Verificación: `dotnet build HelpDesk.NET.slnx` correcto, 0 errores y 0 advertencias. `dotnet test HelpDesk.NET.slnx --no-restore` con código 0, sin proyectos de tests ni casos ejecutados. Pruebas HTTP: los cuatro estados devolvieron 200 con status como texto, incluido Resolved, y GET posterior confirmó cada valor y las demás propiedades intactas. Inventado, número JSON 1, cadena numérica, null, campo ausente, vacío, capitalización distinta y combinación de nombres devolvieron 400 sin cambios. ID inexistente: 404. Estado original restaurado y los seis tickets idénticos al inicio. No se repitieron POST, PUT ni DELETE; sus handlers permanecen intactos. Pruebas fuera del sandbox con autorización por la restricción de sockets ya comprobada; API detenida al terminar. Sin commit ni push.

## Errores del cuerpo JSON — 20 de octubre de 2026

Configuración centralizada en Program.cs: RouteHandlerOptions.ThrowOnBadRequest=false evita lanzar excepciones por fallos de enlace de las Minimal APIs; UseStatusCodePages completa únicamente respuestas 400 sin cuerpo con `{"error":"El cuerpo JSON de la petición no es válido."}`. Las respuestas de validación que ya contienen JSON permanecen intactas. No se capturan excepciones de negocio o PostgreSQL ni se convierten en 400. Development sigue activo. El mensaje genérico también cubre otros fallos de enlace que produzcan un 400 vacío; no cambia 404 ni 415.

Verificaciones:

- Build correcto: 0 errores, 0 advertencias. dotnet test con código 0, sin proyectos de tests ni casos ejecutados.
- En Development, PATCH con número JSON, JSON incompleto, array, null como cuerpo y cuerpo vacío: 400 con el JSON genérico exacto, sin trazas ni nombres de clases, incluso solicitando text/plain.
- POST y PUT con título numérico: mismo 400 genérico, sin escrituras.
- PATCH con Inventado, cadena numérica, estado null y campo ausente: 400 con el mensaje personalizado de estados existente.
- PATCH Resolved: 200; GET confirma Resolved como texto y otras propiedades intactas. Estado original restaurado; seis tickets idénticos al inicio, comparados por ID. La primera comparación falló por asumir orden del listado; corregida la prueba, sin modificar la consulta.
- GET inexistente: 404; health intacto. API detenida tras pruebas HTTP fuera del sandbox con autorización por restricción de sockets.
- Sin cambios de lógica de negocio, esquema, migraciones ni dependencias. Sin commit ni push.

## Reglas de transición de estados — 20 de octubre de 2026

Añadida `Models/TicketStatusTransitions.cs`, clase estática con una función pura IsAllowed que expresa las transiciones mediante switch. PATCH conserva DTO, consulta y validación; después de convertir el estado devuelve 200 inmediatamente si coincide con el actual, sin asignar ni llamar a SaveChangesAsync. Para cambios distintos consulta la regla y devuelve 409 con error, currentStatus y requestedStatus cuando no están permitidos. Solo los cambios permitidos asignan Status y guardan con EF Core.

Transiciones: Open → InProgress; InProgress → Resolved u Open; Resolved → Closed, InProgress u Open; Closed → Open. Cualquier otro cambio distinto se rechaza. Esto sustituye la libertad de transición descrita en etapas históricas anteriores.

Verificaciones:

- `dotnet build HelpDesk.NET.slnx`: correcto, 0 errores y 0 advertencias.
- `dotnet test HelpDesk.NET.slnx --no-restore`: código 0; sin proyectos de tests ni casos automatizados ejecutados.
- HTTP sobre PostgreSQL: ciclo Open → InProgress → Resolved → Closed → Open completo con 200 y GET independiente tras cada cambio.
- Comprobadas las 16 combinaciones: siete transiciones con 200, cinco prohibidas con 409 (incluida Open → Closed) y cuatro repeticiones con 200. Los 409 incluyen ambos estados y no modifican el ticket. La rama idempotente retorna antes del guardado, comprobado en el código.
- Estado Inventado, número JSON, cadena numérica, null, campo ausente y JSON incompleto: 400 con error, sin cambios. Ticket comprobado como inexistente: 404.
- Id, Title, Description y CreatedAt intactos; PATCH ignora valores adicionales para título e ID. Restaurado el estado original siguiendo transiciones permitidas. Comparación final por ID: los seis tickets idénticos al inicio, sin crear ni borrar datos.
- Pruebas HTTP fuera del sandbox con autorización por restricción de sockets. API de pruebas detenida. Sin repetir POST, PUT ni DELETE; sus handlers no se modifican.
- Sin cambios de esquema, migraciones, dependencias ni capas. Sin commit ni push.

## Primeras pruebas unitarias con xUnit — 20 de octubre de 2026

Creado `HelpDesk.Tests` para net10.0, añadido a `HelpDesk.NET.slnx` y referenciado a HelpDesk.Api mediante ProjectReference. Usa xUnit 2.9.3, Microsoft.NET.Test.Sdk 17.14.1 y xunit.runner.visualstudio 3.1.4 de la plantilla local; retirados el test vacío y coverlet.collector por no necesitar cobertura en esta etapa. Sin mocking ni infraestructura adicional.

`TicketStatusTransitionsTests.cs` contiene tres Theory con InlineData: siete transiciones permitidas (Assert.True), cinco prohibidas (Assert.False) y cuatro estados iguales (Assert.False). Cubren las 16 combinaciones de los estados definidos. La igualdad no es una transición permitida para IsAllowed; el endpoint gestiona por separado la respuesta idempotente 200. No se modifica código de producción: enum, clase y método ya son públicos.

Verificaciones:

- `dotnet build HelpDesk.NET.slnx`: código 0, 0 errores, 1 advertencia MSB3277 por versiones transitivas de EF Core Relational 10.0.4 y 10.0.12. No se han cambiado dependencias de persistencia para corregirla fuera de este alcance.
- `dotnet test HelpDesk.NET.slnx`: código 0; 16 pruebas descubiertas y ejecutadas, 16 superadas, 0 fallidas y 0 omitidas. La misma advertencia aparece durante la compilación previa.
- SDK usado: 10.0.113; pruebas para net10.0 ejecutadas por VSTest 18.0.2.
- La plantilla requirió permiso para su caché de usuario. Build falló inicialmente en sandbox sin diagnóstico; test mostró bloqueo de sockets de los canales internos de MSBuild. Ambos comandos completados fuera del sandbox con autorización.
- No se arrancó la API, no se usó PostgreSQL ni se realizaron peticiones HTTP.
- `git diff --check`: correcto. Sin commit ni push.

## Alineación de EF Core Relational — 20 de octubre de 2026

Identificada la causa mediante `dotnet nuget why` y project.assets.json: Design 10.0.12 introducía Relational 10.0.12 en la API, pero PrivateAssets=all impedía propagar Design a Tests. Npgsql.EntityFrameworkCore.PostgreSQL 10.0.3 admite EF Core/Relational en el rango [10.0.4, 11.0.0), por lo que Tests resolvía Relational 10.0.4. La API compilada contra 10.0.12 entraba en conflicto con esa referencia durante la compilación de Tests.

Cambio mínimo: añadir PackageReference a Microsoft.EntityFrameworkCore.Relational 10.0.12 en HelpDesk.Api.csproj. Ahora ambos grafos resuelven 10.0.12 y la dependencia de ejecución ya no depende de Design para su alineación. Se mantienen net10.0, Npgsql 10.0.3, xUnit y demás versiones. No se suprime MSB3277.

Verificaciones completadas fuera del sandbox con autorización por las restricciones de MSBuild ya comprobadas:

- `dotnet restore HelpDesk.NET.slnx`: código 0, sin advertencias.
- `dotnet build HelpDesk.NET.slnx`: código 0, 0 errores y 0 advertencias.
- `dotnet test HelpDesk.NET.slnx`: código 0, 16 superadas, 0 fallidas, 0 omitidas y sin advertencias.
- `dotnet nuget why HelpDesk.NET.slnx Microsoft.EntityFrameworkCore.Relational`: confirma 10.0.12 en API y Tests.
- `git diff --check`: correcto. Sin cambios en tests, endpoints, reglas o migraciones; sin API arrancada ni acceso a PostgreSQL. Sin commit ni push.

Las advertencias consignadas en la etapa anterior son resultados históricos, resueltos por este cambio.

## Primera prueba de integración HTTP — 20 de octubre de 2026

Añadido Microsoft.AspNetCore.Mvc.Testing 10.0.12 a HelpDesk.Tests. Program.cs expone `public partial class Program` como punto de entrada accesible para WebApplicationFactory; los handlers y su contrato no cambian.

`HealthEndpointTests.cs` incluye un Fact asíncrono que crea WebApplicationFactory<Program> en el entorno Testing y un HttpClient de TestServer. Solicita GET /api/health y comprueba HTTP 200, Content-Type application/json y un objeto JSON con una única propiedad status cuyo valor es ok. La comprobación estructural no depende de espacios ni formato del JSON. Client, respuesta, documento JSON y fábrica se liberan al terminar.

Health no solicita HelpDeskDbContext y su registro es diferido: no se ejecuta la configuración Npgsql ni se abre conexión. No ha sido necesario sustituir el contexto ni proporcionar credenciales. No se arranca Kestrel, no se abre un puerto HTTP ni se realizan operaciones contra PostgreSQL. Las 16 pruebas unitarias permanecen intactas. Sin pruebas CRUD, contenedores, cambios de migraciones o reglas de negocio.

Verificaciones realizadas fuera del sandbox con autorización por las restricciones de NuGet/MSBuild ya comprobadas:

- `dotnet restore HelpDesk.NET.slnx`: correcto, sin advertencias.
- `dotnet build HelpDesk.NET.slnx`: 0 errores, 0 advertencias.
- `dotnet test HelpDesk.NET.slnx`: 17 superadas (16 unitarias y una HTTP), 0 fallidas, 0 omitidas, sin advertencias.
- `git diff --check`: correcto. Sin commit ni push.

## Infraestructura PostgreSQL de pruebas — 20 de octubre de 2026

Implementada exclusivamente en HelpDesk.Tests/Integration: PostgreSqlTestSettings valida la conexión explícita de entorno sin fallback; TicketApiFactory reemplaza contexto, opciones y configurador EF original solo en Testing; PostgreSqlFixture verifica existencia, base/usuario efectivos y ausencia de privilegios elevados antes de aplicar las migraciones existentes. Destino admitido: PostgreSQL local, helpdesk_test_db, rol dedicado helpdesk_test_user con contraseña. Lista cerrada de claves; mensajes sin cadena completa ni contraseñas. El rol y la base deben prepararse manualmente. No se crean ni borran bases ni se usa la configuración de desarrollo.

Tres pruebas Category=PostgreSQL preparadas: POST 201 con verificación de persistencia y Location; GET 200 de un ticket insertado en la base; GET 404 de ID comprobado como ausente. Datos con título GUID por prueba y limpieza asíncrona limitada a ese título, con comprobación posterior. No se vacían tablas ni se alteran otros registros. La limpieza no puede ejecutarse si el proceso se interrumpe o la base deja de estar accesible; límites y preparación manual en POSTGRESQL_TESTS.md.

Verificaciones reales:

- HELPDESK_TEST_CONNECTION_STRING no configurada: no se abrió ninguna conexión PostgreSQL, no se verificó la existencia de la base ni se aplicaron migraciones. Las tres pruebas PostgreSQL NO se ejecutaron; no se declaran superadas.
- dotnet restore HelpDesk.NET.slnx y dotnet build HelpDesk.NET.slnx: correctos, 0 errores y 0 advertencias.
- dotnet test HelpDesk.NET.slnx --filter 'Category!=PostgreSQL': 25 superadas, 0 fallidas y 0 omitidas. Incluye las 17 anteriores y ocho validaciones de configuración sin red. Las tres PostgreSQL se excluyen por filtro, no se omiten silenciosamente.
- Los tests PostgreSQL se solicitan con --filter 'Category=PostgreSQL'. Sin configuración válida, la fixture detiene esos tests con error antes de conectar. Ejecutar sin filtro también los incluye y exige configuración segura.
- git diff --check correcto. Comandos de restore/build/test fuera del sandbox con autorización por restricciones de MSBuild. Sin cambios de producción, paquetes, migraciones ni reglas; sin commit ni push.

## Depuración del validador PostgreSQL — 20 de octubre de 2026

Causa reproducida con prueba de regresión, inicialmente fallida en Validate línea 38: la fixture pasaba la salida normalizada a TicketApiFactory, que volvía a validarla. Validate añadía Include Error Detail=false, Persist Security Info=false y Enlist=false, pero su propia lista de claves rechazaba esas opciones. Corregido el validador para aceptar exclusivamente false en esas tres claves; la salida puede validarse repetidamente sin relajar base, usuario, host ni las opciones restantes. Fixture y fábrica revisadas, sin cambios.

Separados mensajes seguros para sintaxis, opción no permitida, valor inválido y configuración de seguridad incorrecta. Sin claves desconocidas, valores, contraseñas o inner exceptions en el diagnóstico. Añadidas pruebas de regresión, rechazo de las tres opciones con true, diagnósticos y conservación de contraseñas ficticias con punto y coma, comillas simples/dobles, signo igual y combinaciones usando NpgsqlConnectionStringBuilder. Guía actualizada para composición y quoting ADO.NET.

Resultados: restore y build correctos (0 errores, 0 advertencias); dotnet test HelpDesk.NET.slnx --filter 'Category!=PostgreSQL': 39 superadas, 0 fallidas, 0 omitidas. La primera ejecución aislada de la regresión falló antes de corregir; después pasó con toda la suite sin base. Comandos fuera del sandbox con autorización. git diff --check correcto.

HELPDESK_TEST_CONNECTION_STRING no está disponible en este proceso: no se pudo comprobar la contraseña real ni atribuirle un error de escapado. No se conectó a PostgreSQL ni se ejecutaron los tres tests PostgreSQL. Pendiente ejecutar con la variable real tras validarla. Sin cambios en producción, migraciones o dependencias; sin commit ni push.

## Ampliación de integración PUT/PATCH/DELETE — 20 de octubre de 2026

TicketEndpointsTests añade 17 casos PostgreSQL a los tres existentes: PUT válido, título vacío, título de 101 caracteres y 404; PATCH Open → InProgress, InProgress → Resolved, Resolved → Closed, Closed → Open, Open → Closed con conflicto explicativo, repetición de cada uno de los cuatro estados, estado inválido y 404; DELETE válido con ticket de control y DELETE inexistente. Verifican respuestas, GET posterior y lectura AsNoTracking independiente. PUT conserva Id/CreatedAt/Status; PATCH conserva las otras propiedades; errores y repeticiones dejan el ticket completo intacto. DELETE comprueba ausencia real y conservación del ticket de control.

Reutilizados PostgreSqlFixture, TicketApiFactory y PostgreSqlTestSettings sin cambios. La limpieza registra títulos GUID antes de guardar y los IDs propios después, de modo que soporta cambios de título por PUT y fallos de aserciones. Solo borra por IDs propios o títulos exactos; no hay snapshots globales, borrados masivos ni dependencias del orden de otros tests. Los nuevos casos siguen en la clase existente, con instancias y scopes separados. La limpieza no está garantizada si se aborta el proceso o se pierde el acceso a la base.

Resultados reales:

- dotnet restore HelpDesk.NET.slnx: correcto.
- dotnet build HelpDesk.NET.slnx: 0 errores y 0 advertencias.
- dotnet test HelpDesk.NET.slnx --filter 'Category!=PostgreSQL': 39 ejecutadas, 39 superadas, 0 fallidas y 0 omitidas.
- Descubrimiento mediante --list-tests --filter 'Category=PostgreSQL': 20 casos (tres anteriores y 17 nuevos), sin ejecutar fixture ni conexiones.
- HELPDESK_TEST_CONNECTION_STRING ausente: 0 pruebas PostgreSQL ejecutadas; no se declaran superadas. Pendientes de ejecución con configuración validada.
- git diff --check correcto. Verificaciones fuera del sandbox con autorización por restricciones de MSBuild. Sin cambios de producción, reglas, migraciones, paquetes ni seguridad; sin commit ni push.

## Prioridades de tickets — 20 de octubre de 2026

El desarrollador comunica las 59 pruebas anteriores superadas y cambios guardados en GitHub. La revisión local parte de un repositorio limpio; este registro distingue ese resultado de las comprobaciones ejecutadas en esta sesión.

Implementado TicketPriority (Low, Medium, High, Critical), Ticket.Priority inicializado en Medium y conversión EF a texto con default Medium. HasSentinel(Medium) hace explícito el valor que permite usar el default al insertar y evita tratar Low (cero en C#) como ausencia de valor. Nueva función pura TicketPriorityValidation.TryParse compartida por POST y PATCH, con nombres exactos y rechazo de null, números escritos como texto, vacíos y desconocidos. JSON sigue usando el conversor central de enums.

CreateTicketDto recibe Priority opcional como string nullable inicializado en Medium: omitirla conserva compatibilidad; null explícito es inválido. POST conserva validación de textos y añade validación de prioridad antes de registrar o guardar. Nuevo UpdateTicketPriorityDto y PATCH /api/tickets/{id}/priority: consulta y 404 si no existe, validación 400, retorno 200 sin SaveChangesAsync si coincide, o asignación exclusiva de Priority y guardado asíncrono. PUT sigue limitado a textos y las transiciones de Status no cambian.

Generada 20261020105220_AddTicketPriority, Designer y snapshot. Up añade exclusivamente Priority como text NOT NULL DEFAULT 'Medium': al aplicarse los tickets anteriores reciben Medium conservando sus otras columnas y filas. Down elimina solo Priority y perdería esos valores al revertir. Revisados código y SQL; no hay recreación de Tickets, borrado de registros ni aplicación de migraciones en esta sesión. Generación y script con configuración temporal de diseño Testing sin credenciales y sin conectar; no se usó helpdesk_db. Desarrollo necesita revisión y aplicación manual de la migración antes de usar el modelo actualizado.

Pruebas añadidas: 15 sin PostgreSQL (cuatro prioridades válidas, nueve entradas inválidas, defaults y metadatos EF/sentinel/conversión) y 29 HTTP PostgreSQL en TicketEndpointsTests.Priority.cs, parte de la misma clase, fixture y limpieza existentes. Cubren POST con las cuatro prioridades y errores; PATCH con las cuatro, repetición, prioridades inválidas/ausentes/null/numéricas, JSON incorrecto y 404, preservando otras propiedades. El POST existente comprueba Medium al omitir prioridad. Las comparaciones comunes incluyen Priority y PUT se prueba con prioridad High para detectar reinicializaciones.

Verificaciones reales:

- dotnet restore HelpDesk.NET.slnx: correcto.
- dotnet build HelpDesk.NET.slnx: 0 errores y 0 advertencias.
- dotnet test HelpDesk.NET.slnx --filter 'Category!=PostgreSQL': 54 ejecutadas, 54 superadas, 0 fallidas y 0 omitidas.
- Listado con --list-tests --filter 'Category=PostgreSQL': 49 casos descubiertos, sin ejecución (20 anteriores y 29 nuevos). Total definido: 103 casos.
- HELPDESK_TEST_CONNECTION_STRING ausente en el proceso: no se ejecutaron las pruebas PostgreSQL ni se aplicó AddTicketPriority en ninguna base. Persistencia real pendiente en esta sesión. Al ejecutar los tests con configuración segura, la fixture aplicará la migración solo a helpdesk_test_db.
- SQL de AddTicketStatus a AddTicketPriority revisado: ALTER TABLE Tickets ADD Priority text NOT NULL DEFAULT Medium y registro de historial; no ejecutado. git diff --check correcto.
- Verificaciones de build/tests fuera del sandbox con autorización por restricciones de MSBuild. Sin cambios de dependencias o seguridad de pruebas; sin commit ni push.

## Categorías de tickets — 20 de octubre de 2026

Implementados TicketCategory (Hardware, Software, Network, Access, Other), Ticket.Category=Other y TicketCategoryValidation.TryParse para nombres exactos. EF convierte a texto y configura Other como default y sentinel, conservando Hardware (cero del enum) como valor explícito de inserción. El conversor JSON central sigue devolviendo enums como texto.

POST permite Category opcional mediante CreateTicketDto: omitida asigna Other; null explícito, números, vacíos y nombres desconocidos son inválidos. UpdateTicketCategoryDto y PATCH /api/tickets/{id}/category permiten cambiar solo Category: 404 si no existe, 400 si la entrada es inválida, 200 sin asignar ni guardar si coincide, o guardado exclusivo de Category para un cambio válido. No cambian PUT, las reglas de estados ni la lógica de prioridades.

Generada 20261020110201_AddTicketCategory con Designer y snapshot. Up contiene únicamente ADD Category text NOT NULL DEFAULT 'Other'. Al aplicarse, todos los tickets previos recibirán Other sin recrear Tickets ni borrar filas. Down solo elimina Category y perdería sus valores. Migraciones anteriores intactas. Generación y SQL de revisión con configuración temporal Testing sin credenciales ni conexiones. No se aplicó la migración a desarrollo ni a ninguna otra base en esta sesión. Antes de usar el modelo actualizado sobre el esquema anterior se debe revisar y aplicar manualmente la migración.

Pruebas: 16 casos sin PostgreSQL añadidos para cinco nombres válidos, nueve inválidos, defaults y mapeo/sentinel; 32 casos PostgreSQL nuevos para creación con cada categoría, errores, PATCH válido, repetición de cada categoría y 404. El POST previo verifica Other al omitir categoría. GET y consulta independiente comprueban persistencia; PATCH envía también propiedades ajenas y verifica que se ignoran. Comparaciones comunes incluyen Category, y PUT prepara una categoría Network para verificar su conservación. Todos los casos reutilizan la clase parcial, fixture, fábrica, validación y limpieza por GUID/ID existentes. Sin nuevas dependencias ni cambios de seguridad.

Resultados reales:

- dotnet restore HelpDesk.NET.slnx: correcto.
- dotnet build HelpDesk.NET.slnx: 0 errores y 0 advertencias.
- dotnet test HelpDesk.NET.slnx --filter 'Category!=PostgreSQL': 70 ejecutadas y superadas, 0 fallidas, 0 omitidas.
- --list-tests --filter 'Category=PostgreSQL': 81 casos descubiertos, sin ejecución (49 anteriores y 32 nuevos). Total definido: 151.
- HELPDESK_TEST_CONNECTION_STRING no disponible en este proceso: no se abrieron conexiones ni se ejecutaron los tests PostgreSQL. No se declaran superados. La ejecución segura pendiente aplicará las migraciones solo a helpdesk_test_db mediante la fixture.
- SQL AddTicketPriority → AddTicketCategory revisado: ALTER TABLE Tickets ADD Category text NOT NULL DEFAULT Other y registro de historial, sin ejecutar. git diff --check correcto.
- Restore/build/test y listado fuera del sandbox con autorización por restricciones de MSBuild. Sin commit ni push.

## Filtros, búsqueda y paginación — 21 de octubre de 2026

GET /api/tickets admite status, priority, category, search, page y pageSize. Composición IQueryable con AsNoTracking, filtros combinables e ILIKE literal parametrizado sobre Title/Description. CountAsync se ejecuta antes de ordenar por CreatedAt e Id descendentes y aplicar Skip/Take. page=1 y pageSize=10 por defecto; máximo 100. Validación JSON 400 de enums, enteros, valores repetidos y desplazamiento fuera de int, calculado previamente en long. TotalPages usa aritmética long y vale 0 sin resultados. TicketPageDto devuelve items y metadatos; cada ticket conserva sus propiedades.

Cambio de contrato documentado: el listado deja de devolver un array. Los otros endpoints, reglas, modelos, contexto, esquema y migraciones permanecen intactos. No se añaden paquetes ni capas. Conteo y página son dos consultas y pueden observar escrituras concurrentes.

Añadidos 46 casos HTTP PostgreSQL en TicketEndpointsTests.List.cs: valores de filtros y combinación, búsqueda por ambos textos sin distinguir mayúsculas, texto literal con comodines/SQL, resultados vacíos, valores predeterminados, orden con empates, páginas consecutivas sin duplicados, totales, límite 100 y parámetros inválidos/desbordamientos. Reutilizan fixture/fábrica y limpieza limitada a títulos GUID e IDs propios. Los 81 casos anteriores conservan las regresiones de los demás endpoints.

Verificaciones reales: dotnet restore correcto; dotnet build --no-restore sin errores ni advertencias; dotnet test --no-build --filter 'Category!=PostgreSQL': 70 superadas, 0 fallidas, 0 omitidas. Listado de 127 casos PostgreSQL sin ejecución. Los primeros restore/build fallaron dentro del sandbox sin diagnóstico útil; se completaron fuera con autorización. HELPDESK_TEST_CONNECTION_STRING ausente en el proceso: no se ejecutó PostgreSQL, no se abrieron conexiones ni se aplicaron migraciones. Pendiente ejecutar los 127 casos con configuración segura para verificar comportamiento y limpieza real. git diff --check correcto. Sin commit ni push.

## Etapa 8: modelo de usuarios y roles — 21 de octubre de 2026

Implementados User (Id, Name, Email, Role y CreatedAt) y UserRole (User, Technician, Admin). DbSet Users y Fluent API con identity, NOT NULL y longitudes 100/254, índice único de Email, conversión de Role a texto con default User, y timestamp with time zone. CreatedAt inicial UTC; Npgsql exige UTC al persistir. Email se recorta y pasa a minúsculas invariantes al asignarlo; CHECK en PostgreSQL exige correo canónico. SQL directo debe normalizar previamente. No hay validación de sintaxis ni equivalencias Unicode/proveedor; revisar política regional para direcciones internacionalizadas. NOT NULL no sustituye la futura validación de cadenas vacías.

Generada 20261021113150_AddUsers, Designer y snapshot con EF 10.0.12 y configuración temporal Testing sin credenciales ni conexión. Revisados Up, Down y SQL incremental AddTicketCategory → AddUsers: únicamente CREATE TABLE Users con PK/CHECK, CREATE UNIQUE INDEX y registro de historial. Down solo elimina Users. No se toca Tickets ni se insertan usuarios ficticios. No se aplica la migración a ninguna base en esta sesión; desarrollo queda para revisión/aplicación manual.

Nueve casos nuevos sin base: roles/default UTC, normalización repetible, metadatos y conversión de roles, ausencia de relaciones y operaciones acotadas de la migración. Catorce nuevos PostgreSQL: persistencia de los tres roles con representación SQL y fecha UTC, límites exactos 100/254, default SQL User, duplicados exactos y por capitalización, actualización duplicada, null y longitudes excesivas, SQL no canónico y fecha no UTC. Los casos de persistencia conservan un ticket propio como control. Reutilizan la clase parcial, fixture/fábrica y validación existentes. Limpieza limitada a correos GUID exactos e IDs propios; tickets se limpian en finally.

Sin endpoints de usuarios, autenticación, contraseñas, relaciones, paquetes, cambios del contrato HTTP de tickets, commit ni push.

Verificaciones reales de cierre:

- dotnet restore HelpDesk.NET.slnx correcto; primer intento en sandbox terminó con código 1 sin diagnóstico, repetido fuera con autorización.
- dotnet build HelpDesk.NET.slnx --no-restore: 0 errores, 0 advertencias.
- dotnet test HelpDesk.NET.slnx --no-build --filter 'Category!=PostgreSQL': 79 superadas, 0 fallidas y 0 omitidas (nueve nuevas).
- --list-tests --filter 'Category=PostgreSQL': 141 casos descubiertos (14 nuevos), sin ejecución ni conexiones.
- dotnet ef migrations has-pending-model-changes: no hay diferencias entre modelo y snapshot. SQL incremental generado y revisado, sin ejecutarlo.
- HELPDESK_TEST_CONNECTION_STRING ausente: no se verificó persistencia, restricciones ni limpieza contra PostgreSQL. Quedan pendientes los 141 casos con conexión segura; no se accedió a helpdesk_db ni se aplicaron migraciones.
- git diff --check correcto. Program.cs, Ticket y archivos de seguridad de pruebas sin cambios. Sin commit ni push.

Antes de aplicar manualmente: revisar el SQL y migraciones previas pendientes, confirmar que Users no existe por una creación ajena a EF, y aceptar la política de correo canónico. Si se requieren direcciones internacionalizadas, revisar capitalización regional de PostgreSQL frente a ToLowerInvariant. Revertir AddUsers eliminaría los usuarios almacenados.

## Etapa 8.2: endpoints REST de usuarios — 21 de octubre de 2026

Punto de partida comunicado por el desarrollador: etapa 8.1 guardada en GitHub, AddUsers aplicada a desarrollo y 220 pruebas superadas. Se distingue de las ejecuciones del agente documentadas anteriormente; esta sesión no verifica ni modifica desarrollo.

Implementados GET /api/users (array ordenado por Id ascendente), GET /api/users/{id}, POST /api/users (201 con Location) y PUT /api/users/{id}. DTOs separados de entidad y proyecciones AsNoTracking en GET. PUT conserva Id y CreatedAt; no existe DELETE de usuarios. Name obligatorio, máximo 100; Email normalizado Trim/ToLowerInvariant, máximo 254 y formato razonable mediante MailAddress más dominio ASCII con punto y etiquetas válidas. Role exacto: User/Technician/Admin; POST usa User si se omite, PUT exige explícitamente Role. Errores JSON/validación 400, inexistentes 404, duplicados 409. Se consulta la existencia del correo y se captura además 23505 exclusivamente del índice IX_Users_Email para carreras concurrentes.

Añadidas 32 pruebas sin base y 66 HTTP PostgreSQL: roles/default, validación, DTOs, consulta/orden, creación/actualización, límites exactos y excesivos, persistencia, protección de Id/CreatedAt, correos duplicados por capitalización, 404/400/409 y carreras POST/POST y PUT/PUT forzadas después de la consulta previa. Reutilizada la clase parcial, fixture y limpieza propia. Los tests previos permanecen como regresiones de tickets y persistencia; un nuevo caso también verifica un ticket propio como control.

Sin cambios en modelos, contexto, esquema, migraciones o dependencias; tampoco en handlers/contrato de tickets ni seguridad de pruebas. README incluye contrato y comandos curl manuales. Sin autenticación, JWT, contraseñas, relaciones, acceso a desarrollo, commit ni push.

Verificaciones reales de esta etapa:

- dotnet restore HelpDesk.NET.slnx: correcto. Primer intento en sandbox terminó con código 1 sin diagnóstico; se repitió fuera con autorización.
- dotnet build HelpDesk.NET.slnx --no-restore: correcto, 0 errores y 0 advertencias.
- dotnet test HelpDesk.NET.slnx --no-build --filter 'Category!=PostgreSQL': 111 superadas, 0 fallidas y 0 omitidas (32 nuevas).
- --list-tests --filter 'Category=PostgreSQL': 207 casos descubiertos, 66 nuevos, sin ejecutar. Total definido: 318 casos.
- HELPDESK_TEST_CONNECTION_STRING ausente: ninguna conexión PostgreSQL ni prueba HTTP contra base ejecutada. Pendiente validar los 207 casos, especialmente carreras de unicidad y limpieza real, con conexión segura a helpdesk_test_db.
- Comparación automática con HEAD: handlers de tickets idénticos. Modelos, contexto, migraciones y archivos de seguridad de pruebas sin cambios.
- git diff --check correcto. Sin commit ni push; cambios pendientes de revisión del usuario.

Limitaciones actuales: listado de usuarios completo sin paginar; endpoints sin autenticación por el alcance de esta etapa. Validación de correo sintáctica, no comprueba entrega ni todas las equivalencias Unicode. No se generan ni aplican migraciones; no se ejecutan los curl del README porque escriben datos de la base elegida.

## Etapa 8.3: relaciones y asignación — 21 de octubre de 2026

El desarrollador comunica migraciones hasta AddUsers aplicadas y las 318 pruebas anteriores superadas; código 8.2 guardado en GitHub. Esta sesión parte de repositorio limpio y no consulta ni modifica desarrollo.

Ticket incorpora CreatedByUserId y AssignedToUserId anulables, con navegaciones excluidas de JSON y dos relaciones explícitas uno a muchos, índices y RESTRICT. POST admite creador opcional de cualquier rol, valida su existencia con 400 y conserva las creaciones anteriores sin creador. Las respuestas de tickets añaden los dos IDs; el listado sigue paginado con el mismo sobre. PUT continúa modificando solo los textos y los PATCH de clasificación conservan ambas relaciones.

PATCH /api/tickets/{id}/assignment asigna/reasigna a Technician o Admin, acepta null explícito para desasignar, devuelve 400 por ID/rol inválido y cuerpo incompleto, 404 por ticket inexistente y 200 con ticket actualizado. Repetir un destino válido no guarda. POST/PATCH convierten violaciones de las dos nuevas FK en 409 si desaparece el usuario tras validarlo. PUT de usuarios impide cambiar a User mientras existan asignaciones (409). No hay autenticación ni nuevos DELETE.

AddTicketUserRelations (20261021120235) generada con configuración temporal de diseño Testing, sin credenciales/conexión. Revisados Up, Down y SQL incremental: dos columnas int NULL, dos índices y dos FK RESTRICT; no hay operaciones destructivas en Up ni cambios de datos previos. No se aplica en ninguna base. Down pierde los dos IDs al retirar las columnas; el resto del ticket permanece. La API necesita el esquema migrado antes de utilizarse.

Nueve casos nuevos sin PostgreSQL (modelo, JSON/DTO y seguridad de operaciones de migración) y 38 nuevos de integración: creadores por rol y compatibilidad sin creador, errores, persistencia/navegaciones, asignación/reasignación/desasignación, campos protegidos, listado filtrado/paginado con tickets sin relaciones, FK y borrado restringido, degradación de rol y carreras controladas. Helpers compartidos comparan los nuevos IDs; limpieza ahora tickets propios antes que usuarios propios. Seguridad de fixture/fábrica/validador intacta.

Límite identificado al cerrar la implementación inicial (resuelto por la revisión siguiente): validaciones previas sin bloqueo común no garantizan rol técnico ante asignación y cambio de rol simultáneos. Un test reproduce conceptualmente esa carrera con pausa después de validar (compilado, pendiente de PostgreSQL). No se promete atomicidad ni se añade un trigger. PostgreSQL solo garantiza existencia y restricciones de borrado. Asignaciones simultáneas al mismo ticket usan última escritura.

Verificaciones reales: restore correcto tras fallo inicial del sandbox sin diagnóstico; build sin errores ni advertencias; 120 pruebas sin PostgreSQL superadas, 0 fallidas/omitidas. Descubiertos 245 casos PostgreSQL sin ejecutarlos; total definido 365. HELPDESK_TEST_CONNECTION_STRING ausente, ninguna conexión PostgreSQL ni aplicación de migraciones. Comprobación EF de snapshot sin cambios pendientes. git diff --check correcto. Pendiente ejecutar los 245 casos con conexión segura y comprobar limpieza real, después revisar/aplicar manualmente AddTicketUserRelations. Sin commit ni push.


## Etapa 8.3: concurrencia entre asignación y rol — 21 de octubre de 2026

El usuario comunica 245 pruebas PostgreSQL y 120 sin PostgreSQL superadas antes de esta revisión. Al iniciar esta sesión ya había cambios locales con transacciones, bloqueos y pruebas concurrentes; se conservaron y revisaron, sin atribuirlos a una ejecución de esta sesión.

La solución mantiene una transacción ReadCommitted hasta confirmar cada escritura: PATCH bloquea la fila del destino con FOR SHARE y valida su rol bajo ese bloqueo; PUT lee y bloquea el usuario con FOR NO KEY UPDATE antes de consultar sus asignaciones. Si PATCH confirma primero, PUT ve la asignación y devuelve 409. Si PUT confirma primero la degradación, PATCH lee User y devuelve 400. El orden de bloqueos de filas es usuario y después escritura del ticket; PUT no bloquea filas de tickets al consultar su existencia. Los bloqueos compartidos permiten asignaciones a tickets distintos del mismo técnico. Desasignar no abre una transacción explícita ni bloquea usuarios. Los retornos tempranos y errores liberan el bloqueo al disponer la transacción. Contratos y mensajes se conservan.

La suite concurrente contiene doce casos: ocho combinaciones de ambos órdenes, Technician/Admin y asignación/reasignación; dos casos de independencia entre usuarios; uno de asignaciones simultáneas a tickets distintos del mismo técnico; y uno de borrado bloqueado hasta commit y rechazado después por FK. Usa peticiones HTTP solapadas, interceptores y TaskCompletionSource; pg_blocking_pids confirma la espera real antes de liberar la primera operación. No usa Task.Delay; los límites temporales solo detectan fallos. Se verifica la persistencia mediante contextos independientes y se reutiliza la limpieza de datos propios.

Validación ejecutada en esta sesión: restore correcto; build correcto, cero errores y advertencias; 120 pruebas sin PostgreSQL superadas, cero fallidas u omitidas. Restore y build fallaron inicialmente en sandbox sin diagnóstico útil y se repitieron fuera con autorización. Descubrimiento de pruebas PostgreSQL completado sin ejecutar la fixture. HELPDESK_TEST_CONNECTION_STRING ausente: no se ejecutó ninguna prueba PostgreSQL ni se abrió conexión. La ejecución real de la nueva concurrencia queda pendiente; no se declara superada. git diff --check correcto.

Sin nuevas dependencias, capas, cambios de esquema o migraciones adicionales. No se aplicaron migraciones ni se accedió a desarrollo; sin commit ni push. La garantía corresponde a estas operaciones HTTP; no impone una restricción de rol a escrituras SQL externas. Asignaciones simultáneas sobre el mismo ticket siguen usando última escritura, fuera del alcance solicitado.


## Etapa 9.1: contraseñas y registro — 21 de octubre de 2026

Punto de partida: repositorio limpio. El usuario comunica 375 pruebas superadas previamente; ese resultado no se atribuye a esta sesión.

Implementados PasswordHash nullable/JsonIgnore en User, mapeo text NULL y POST /api/auth/register con RegisterUserDto. Reutiliza validación/normalización de nombre y correo, crea exclusivamente User, usa PasswordHasher<User> V3 con salt aleatorio y 210.000 iteraciones, y devuelve 201 con Location y DTO público. Política: 15–128 unidades UTF-16, no solo espacios ni controles, sin recortar/truncar/normalizar. Duplicados 409 incluidos registros concurrentes por índice único. Sin nuevos paquetes, tablas de Identity ni criptografía propia.

POST/PUT /api/users ahora devuelven siempre 403 en todos los entornos antes de acceder al contexto/cuerpo. Se retiran sus handlers públicos y pruebas de escritura anteriores, sustituyéndolos por comprobaciones de prohibición y conservación de datos; no hay skips ni bypass de Testing. GET y tickets permanecen, incluidos los bloqueos de assignment. Cuando vuelva la edición autorizada de roles deberá conservarse el protocolo 034.

Migración 20261021123515_AddUserPasswordHash generada con EF y configuración de diseño Testing sin credenciales/conexión; Designer y snapshot actualizados. Up añade solo Users.PasswordHash text nullable, sin default ni backfill, sin cambios de tickets/relaciones/datos. SQL incremental revisado: ALTER TABLE ADD y registro de historial dentro de transacción. Down pierde hashes al retirar la columna. No se aplicó ninguna migración en esta sesión ni se consultó/modificó desarrollo. Cuentas anteriores conservan NULL; no pueden reclamarse por registro y el futuro login deberá rechazarlas hasta activación segura. Procedimiento futuro y revisión previa documentados en AUTHENTICATION.md, sin implementarlos.

Añadidos 17 casos sin PostgreSQL y 39 PostgreSQL: registro válido/normalización, límites, errores de nombre/correo/contraseña/JSON, rol User pese a campos extra, hash distinto y verificable, salt, ausencia de hash/contraseña en DTOs y logs, 403 en todos los entornos, duplicados de cuentas anteriores y concurrentes, preservación de usuarios/tickets/relaciones. La prueba de migración aplica DDL real generado a tablas temporales con filas y FK anteriores, sin revertir el esquema compartido; pendiente de ejecución. Mantiene la barrera de concurrencia sin Task.Delay, fixture/fábrica base/validador y limpieza por filas propias.

Verificaciones finales de esta sesión:

- dotnet restore: correcto tras fallo en sandbox sin diagnóstico; repetido fuera con autorización.
- dotnet build --no-restore: correcto, cero errores y advertencias. El primer intento restringido falló sin diagnóstico; una compilación intermedia detectó un using ausente en una prueba y se corrigió antes de la validación final.
- dotnet test --no-build --filter 'Category!=PostgreSQL': 137 superadas, cero fallidas y omitidas.
- Descubrimiento PostgreSQL: 217 casos (34 de registro, cuatro de gestión prohibida, uno de migración, más regresiones conservadas), sin ejecutar fixture ni conexiones. Total actual 354; la variación respecto a 375 se debe a sustituir los antiguos contratos de escritura pública, no a omitir pruebas.
- HELPDESK_TEST_CONNECTION_STRING ausente: cero pruebas PostgreSQL ejecutadas; no se declaran superadas ni se acredita aún persistencia real del registro o la migración.
- SQL generado/revisado y has-pending-model-changes: modelo/snapshot coinciden, sin conectar.
- git diff --check correcto. README, ARCHITECTURE y guías actualizados. Sin commit ni push; pendiente de revisión del usuario y ejecución segura PostgreSQL antes de aplicar manualmente a desarrollo.


## Etapa 9.2: login y JWT — 23 de octubre de 2026

Al iniciar ya existían cambios locales de login, configuración JWT y pruebas. Se conservaron y revisaron; se corrigieron comprobaciones de fechas con una propiedad obsoleta y tipos incompatibles, y se aisló el rechazo de algoritmo usando la misma clave de confianza.

Implementado POST /api/auth/login: campos obligatorios, correo normalizado como en registro, consulta PostgreSQL AsNoTracking, verificación por PasswordHasher<User> y 401 genérico para cuenta ausente, contraseña incorrecta o hash NULL/vacío/corrupto. No escribe datos. Responde únicamente accessToken, tokenType Bearer y expiresIn 1800 con no-store. Emite HS256 y claims sub/email/role/iss/aud/iat/exp/nbf; rol tomado del usuario almacenado.

JwtSettings valida configuración al inicio; clave Base64 externa de al menos 32 bytes generados criptográficamente, sin defaults ni regeneración automática. JwtTokenIssuer usa TimeProvider. Dependencia nueva: Microsoft.AspNetCore.Authentication.JwtBearer 10.0.12. Handler estándar con validación de firma HS256, issuer, audience, caducidad y margen de 30 segundos; middleware de autenticación sin autorización nueva. Manejador de excepciones con respuesta genérica también en Development. Registro, política de contraseñas, gestión de usuarios bloqueada y permisos de tickets conservados.

Archivos nuevos: Authentication/JwtSettings.cs, Authentication/JwtTokenIssuer.cs, DTOs/LoginDto.cs y DTOs/LoginResponseDto.cs en HelpDesk.Api; JwtTestSettings.cs, JwtSecurityTests.cs e Integration/TicketEndpointsTests.Login.cs en HelpDesk.Tests. Modificados Program.cs y csproj de API; HealthEndpointTests, RegistrationSecurityTests y TicketApiFactory para opciones efímeras de tests. Actualizados README, AUTHENTICATION, ARCHITECTURE y este registro.

Verificaciones ejecutadas:

- dotnet restore HelpDesk.NET.slnx: correcto. Primer intento restringido terminó con código 1 sin diagnóstico; repetido fuera del sandbox con autorización.
- dotnet build HelpDesk.NET.slnx --no-restore: correcto, cero errores y advertencias. El intento restringido falló sin diagnóstico; primera compilación fuera detectó dos errores de tipos y dos avisos de Iat obsoleto en pruebas; corregidos antes del resultado final.
- dotnet test HelpDesk.NET.slnx --no-build --filter 'Category!=PostgreSQL': 155 superadas, cero fallidas u omitidas. El intento restringido falló por SocketException/Permission denied de MSBuild; repetido fuera con autorización.
- Descubrimiento mediante --list-tests --filter 'Category=PostgreSQL': 231 casos, sin ejecución de fixture ni conexiones. Total 386 (18 casos nuevos sin base y 14 con PostgreSQL).
- HELPDESK_TEST_CONNECTION_STRING ausente: ninguna prueba PostgreSQL ejecutada ni conexión a desarrollo. La integración HTTP de login y sus regresiones de persistencia/privacidad quedan pendientes; no se declaran superadas.
- git diff --check correcto al cierre. Sin cambios en modelos, configuración versionada de secretos, migraciones ni datos de desarrollo; sin commit ni push.

La guía Linux Mint genera una clave una sola vez y la guarda por stdin en User Secrets sin mostrarla; el cliente manual solicita contraseña oculta y no imprime el token. No se ejecutaron esos ejemplos ni se cambió la configuración local del usuario. JWT no cifra claims ni se revoca automáticamente por cambios posteriores de rol/estado. No hay refresh tokens ni limitación de intentos; persiste una diferencia temporal entre cuenta ausente y contraseña errónea. Autorización y revocación se diseñarán tras revisión del usuario; no se continúa con 9.3.


## Etapa 9.3: autorización por roles y recursos — 23 de octubre de 2026

Punto de partida limpio. El usuario comunica etapa 9.2 probada y subida a GitHub; ese resultado no se atribuye a esta sesión. Revisados instrucciones, endpoints, DTOs, modelos, JWT, documentación e infraestructura de pruebas antes de implementar.

AddAuthorization y UseAuthorization incorporados. Solo health, registro y login son públicos. DefaultPolicy/FallbackPolicy y políticas Admin/ChangeStatus exigen cuenta actual mediante CurrentAccountRequirement; su handler scoped consulta existencia/rol en PostgreSQL por el sub del JWT autenticado y exige coincidencia con el claim. No se confía en cuerpos ni cabeceras alternativas. JWT ausente/inválido/caducado produce 401; cuenta ausente/rol cambiado, 403 genérico. No hay caché de roles entre peticiones ni fallback de privilegios si falla PostgreSQL.

TicketAccess compone el filtro SQL antes de count/filtros/paginación: User propios, Technician propios o asignados, Admin todos. Detalle invisible 404. Históricos sin creador quedan solo para Admin o técnico asignado. POST siempre asigna creador autenticado e ignora cualquier CreatedByUserId del cliente. Gestión de textos, clasificación, asignación y borrado solo Admin. Estado permite además Technician asignado, leyendo con FOR UPDATE dentro de ReadCommitted antes de comprobar el recurso y conservando el bloqueo hasta finalizar.

GET de usuarios reservado a Admin y perfil propio seguro en GET por ID, con 404 ajeno. POST/PUT administrativos reactivados tras revisión: validación de correo/rol, unicidad y DTO sin hash; POST crea sin credencial, PUT conserva hash/ID/fecha. PUT mantiene FOR NO KEY UPDATE antes de comprobar asignaciones y assignment FOR SHARE hasta commit; conversión a User con asignaciones devuelve 409. No se crea ni activa un Admin, ni se modifica una cuenta existente para obtenerlo. Si no existe un Admin con contraseña válida, administración inaccesible deliberadamente; aprovisionamiento inicial seguro propuesto para otra etapa, sin bypass implementado.

Archivos creados:

- HelpDesk.Api/Authorization/AccessPolicies.cs: políticas, requisito/handler de cuenta actual y estado scoped.
- HelpDesk.Api/Authorization/TicketAccess.cs: filtro de visibilidad y permiso de estado centralizados.
- HelpDesk.Tests/AuthorizationEndpointTests.cs: autenticación obligatoria, metadatos y claims inválidos sin base.
- HelpDesk.Tests/Integration/TicketEndpointsTests.Authentication.cs: clientes con cuentas propias y JWT reales.
- HelpDesk.Tests/Integration/TicketEndpointsTests.Authorization.cs: permisos por rol/recurso, históricos, creador, perfil, identidad obsoleta, administración y unicidad concurrente.
- HelpDesk.Tests/Integration/TicketEndpointsTests.RoleConcurrency.cs: ocho combinaciones de cambio de rol/asignación y carrera de reasignación/estado.

Archivos modificados: HelpDesk.Api/Program.cs; HelpDesk.Tests/RegistrationSecurityTests.cs; Integration/TicketEndpointsTests.cs y sus parciales AssignmentConcurrency, Category, List, Login, Priority, Registration, Relations y UserHttp; README y guías AUTHENTICATION, ARCHITECTURE, POSTGRESQL_TESTS y este registro. Sin cambios en csproj, modelos, DTOs, migraciones, fixture ni validador de conexión. No hay dependencias nuevas.

Las regresiones HTTP de reglas y persistencia se autentican como Admin con una cuenta propia, sin sustituir el esquema Bearer ni omitir políticas. Se mantienen registro/login anónimos, validación, integridad, filtros, limpieza y bloqueos. Se adaptan expectativas de creador y gestión anónima al nuevo contrato. Añadidos 61 casos sin PostgreSQL y 42 PostgreSQL. Los casos nuevos de permisos recorren User/Technician/Admin y negaciones; las carreras observan pg_blocking_pids, no usan retrasos como sincronización.

Verificaciones reales finales:

- dotnet restore HelpDesk.NET.slnx: correcto. Primer intento restringido terminó con código 1 sin diagnóstico; completado fuera con autorización.
- dotnet build HelpDesk.NET.slnx --no-restore: correcto, cero errores/advertencias. El intento restringido falló sin diagnóstico; compilación realizada fuera con autorización.
- dotnet test HelpDesk.NET.slnx --no-build --filter 'Category!=PostgreSQL': 216 superadas, cero fallidas/omitidas. El intento restringido falló por SocketException/Permission denied de MSBuild; completado fuera con autorización. Una ejecución intermedia detectó que el lector JWT rechaza sub duplicado con 401 antes de la política; se corrigió la expectativa de esa prueba y se repitió la suite completa satisfactoriamente.
- Descubrimiento con --list-tests --filter 'Category=PostgreSQL': 273 casos, sin ejecutar fixture ni abrir conexiones. Total definido: 489. Descubrir no valida permisos, persistencia ni bloqueos en PostgreSQL.
- HELPDESK_TEST_CONNECTION_STRING ausente: cero pruebas PostgreSQL ejecutadas; no se consultó ni modificó desarrollo ni se aplicaron migraciones. La ejecución segura de los 273 casos queda pendiente.
- Documentación revisada y snippets Python de AUTHENTICATION.md comprobados sintácticamente sin ejecutarlos. git diff --check correcto al cierre; archivos nuevos revisados para espacios finales. Sin commit ni push.

Límites: el rol se comprueba al inicio de cada petición protegida; no se cancelan peticiones ya autorizadas. Cambiar el rol invalida la autorización del token mientras no coincida, pero no revoca permanentemente una sesión si el rol vuelve al anterior. No hay revocación por contraseña, deshabilitación, limitación de intentos, activación o protección ante auto degradar al último Admin. JWT no cifra sus claims. Se conserva la limitación de última escritura para gestión administrativa concurrente y las reglas de rol no protegen SQL externo. Detalle y cliente manual por cada rol de solo lectura en AUTHENTICATION.md. No se continúa con etapas adicionales sin aprobación.


## Etapa 9.4: inicialización segura del primer Admin — 23 de octubre de 2026

Punto de partida limpio. El usuario comunica etapas anteriores probadas y subidas a GitHub, ausencia de Admin operativo y seis tickets/dos usuarios de desarrollo que se deben conservar. Esta sesión no verifica ni modifica esas filas. Revisados Program, modelos, DbContext, JWT/políticas, validadores, configuración externa/UserSecretsId, bloqueo de asignación/cambio de rol y pruebas; no se leen valores de User Secrets.

Implementado HelpDesk.AdminBootstrap, consola net10.0 separada de HTTP y añadida a la solución. Reutiliza modelos/contexto/validación mediante referencia a API; esta no referencia ni inicia la consola. Configuración de PasswordHasher<User> extraída a AddHelpDeskPasswordHashing, común a API y CLI: Identity V3, 210.000 iteraciones, sin cambios de política ni endpoints.

La CLI exige terminal interactiva sin redirección y no acepta argumentos con credenciales. Lee únicamente HELPDESK_BOOTSTRAP_CONNECTION_STRING externa y filtra sus opciones, fija public y oculta errores del proveedor; no carga JWT, appsettings, User Secrets ni DefaultConnection. Muestra host/puerto/base/usuario y operación; el operador debe escribir el nombre exacto de base, email nuevo, nombre, contraseña oculta dos veces y CONFIRMAR PRIMER ADMIN. Cancelaciones/validación errónea no abren conexiones. Verifica también database/user efectivos antes de escribir.

BootstrapService calcula el hash fuera del bloqueo y usa ReadCommitted con LOCK TABLE public.Users IN SHARE ROW EXCLUSIVE MODE antes de consultar Admin/correo e insertar. El modo es autoconflictivo y excluye ROW EXCLUSIVE de escrituras, incluso de otros programas. Dos procesos se serializan: el segundo espera y ve el Admin confirmado por el primero en su consulta posterior. Rechaza cualquier Admin existente, incluso con hash NULL, y cualquier correo ocupado, sin promoción/activación ni cambios de contraseña. Solo INSERT de la cuenta nueva; sin cambios de Tickets, filas anteriores, roles existentes, migraciones ni indicadores persistentes. La condición es ausencia actual de Admin, no un registro de bootstrap irreversible.

Archivos creados:

- HelpDesk.AdminBootstrap/HelpDesk.AdminBootstrap.csproj.
- HelpDesk.AdminBootstrap/BootstrapProgram.cs: punto de entrada sin host HTTP ni migraciones.
- HelpDesk.AdminBootstrap/BootstrapConnection.cs: conexión dedicada validada y metadatos de destino sin exponer secretos.
- HelpDesk.AdminBootstrap/BootstrapConsole.cs: lectura interactiva y contraseña sin eco.
- HelpDesk.AdminBootstrap/BootstrapCommand.cs: flujo, confirmaciones, códigos de salida y errores seguros.
- HelpDesk.AdminBootstrap/BootstrapService.cs: validación defensiva y transacción del primer Admin.
- HelpDesk.Api/Authentication/PasswordHashing.cs: configuración compartida del hasher.
- HelpDesk.Tests/BootstrapSecurityTests.cs: 41 casos sin PostgreSQL, incluida cancelación en CLI real.
- HelpDesk.Tests/Integration/BootstrapTerminalProcess.cs: PTY Linux con script/stty, sin archivos de transcripción ni secretos en argumentos.
- HelpDesk.Tests/Integration/TicketEndpointsTests.Bootstrap.cs: siete casos PostgreSQL con fixture/limpieza existentes.

Archivos modificados: HelpDesk.Api/Program.cs (solo extraer registro del hasher), HelpDesk.NET.slnx, HelpDesk.Tests/HelpDesk.Tests.csproj y README, AUTHENTICATION, ARCHITECTURE, POSTGRESQL_TESTS y este registro. No hay dependencias NuGet nuevas; solo referencias de proyecto. Modelos, DTOs, políticas, migraciones, fixture y validador de destino de pruebas intactos.

Pruebas nuevas de entrada/confirmación, hasher común, opciones de conexión y no exposición de secretos. Integración preparada para creación/login/JWT/Admin, Admin existente con/sin contraseña, correo User/Technician duplicado, cancelación y dos procesos CLI concurrentes bajo PTY. Se preparan dos usuarios y seis tickets propios y se comparan campos/hashes/relaciones. Un bloqueo del test y pg_locks demuestran la espera simultánea antes de liberar a los dos procesos; no se usa un retraso para decidir el orden. Esas pruebas PostgreSQL no se han ejecutado. La clase parcial serializa su ejecución con las regresiones; si hay Admin ajenos no se borran ni degradan para preparar pruebas, se falla explícitamente. Limpieza por GUID/IDs propios heredada.

Verificaciones reales:

- dotnet restore HelpDesk.NET.slnx: correcto fuera del sandbox con autorización; intentos restringidos terminaron con código 1 sin diagnóstico.
- dotnet build HelpDesk.NET.slnx --no-restore: correcto, cero errores y advertencias. Intento restringido falló sin diagnóstico, repetido fuera con autorización.
- dotnet test HelpDesk.NET.slnx --no-build --filter 'Category!=PostgreSQL': 257 superadas, cero fallidas/omitidas. El intento restringido falló por sockets internos de MSBuild (Permission denied); ejecutado fuera con autorización. Primera suite de 256 ya pasó y se repitió tras añadir la comprobación de terminal real.
- La prueba real de PTY ejecutó el binario con conexión ficticia a helpdesk_test_db, contraseña efímera y confirmación incorrecta: salida 2 y sin mostrar secretos; cancelación antes de abrir conexión. No se creó ninguna cuenta ni se utilizó desarrollo.
- Descubrimiento --list-tests --filter 'Category=PostgreSQL': 280 casos, sin fixture ni conexiones. Total definido 537: 257 sin base y 280 con PostgreSQL. Descubrir no valida creación, login ni concurrencia PostgreSQL.
- HELPDESK_TEST_CONNECTION_STRING ausente: cero casos PostgreSQL ejecutados y ningún bootstrap contra una base. No se aplicaron migraciones ni se consultó/modificó desarrollo.
- Ejemplos Python de AUTHENTICATION.md comprobados sintácticamente sin ejecutarlos. git diff --check correcto al cierre; revisados archivos nuevos y diferencia de configuración/solución.

README y guías incluyen carga de conexión oculta, frase exacta, verificación Admin mediante login/GET sin alterar tickets, rechazo cuando existe Admin y limitación ante contraseña perdida. No hay recuperación ni activación de cuentas antiguas; no se propone borrar/degradar Admin ni editar hashes para reabrir el bootstrap. El rol PostgreSQL debe tener permisos legítimos; el bloqueo puede retrasar escrituras de Users, por lo que requiere ventana coordinada. Una pérdida de respuesta durante commit exige verificar el resultado antes de reintentar. No se promete borrado criptográfico de strings de memoria; entorno/terminal/equipo deben protegerse.

Sin commit ni push. Creación del primer Admin real pendiente de revisión y autorización explícita del usuario; no se solicita ni se ejecuta en esta entrega. No se continúa con otras etapas.

## Revisión de tres fallos PostgreSQL — 23 de octubre de 2026

El usuario comunica 280 ejecutadas, 277 superadas y tres fallidas. Al iniciar esta revisión ya había correcciones locales para los tres fallos y una regresión del orden inverso; se conservan y revisan junto con endpoints, transacciones y filtros de autorización.

- Fechas: AssertTicketEqual y el caso administrativo comparaban ticks completos de POST en memoria con lecturas persistidas. DateTime tiene resolución de 100 ns; timestamp with time zone conserva microsegundos y Npgsql descarta la fracción submicrosegundo al escribir. Las correcciones comparan exactamente los cocientes de ticks por TimeSpan.TicksPerMicrosecond y exigen UTC, conservando los demás campos. Sin modificar fechas, esquema ni migraciones.
- Concurrencia: PauseRelatedSave pausaba en SavingChangesAsync, antes del UPDATE de Tickets. El SHARE de Users no bloquea el FOR UPDATE de Tickets: el técnico podía terminar sin esperar y AssertBlockedByAsync agotaba diez segundos buscando un bloqueo inexistente. PauseTicketAfterSave pausa en SavedChangesAsync, después del SQL y antes del commit explícito, y exige CurrentTransaction. Se mantiene pg_blocking_pids y se exige una petición pendiente antes de liberar la pausa. Tras commit se exige 404 sin cuerpo y ticket íntegro con nuevo asignado y estado original.
- Regresión adicional ya presente: estado primero/reasignación después. Comprueba bloqueo real, ambas respuestas 200, estado/asignación finales y rechazo posterior del antiguo técnico. finally libera siempre las barreras. Sin aumentar timeouts ni omitir pruebas.

La inspección no justifica cambiar endpoints: status usa FOR UPDATE en ReadCommitted y comprueba el recurso antes de escribir. Assignment protege Users y después escribe Tickets; status bloquea Tickets sin solicitar después un bloqueo de Users. No aparece un ciclo entre ambas operaciones. La ausencia de interbloqueos y el comportamiento real de la consulta compuesta con VisibleTo requieren todavía ejecución PostgreSQL.

Archivos de correcciones: Integration/TicketEndpointsTests.cs, TicketEndpointsTests.Authorization.cs y TicketEndpointsTests.RoleConcurrency.cs. Esta revisión explicita la constante de precisión y añade cuerpo vacío al rechazo concurrente. Documentación actualizada en PROGRESS.md, ARCHITECTURE.md y POSTGRESQL_TESTS.md. Los demás cambios locales anteriores se conservan sin ampliarlos.

Validación realmente ejecutada:

- Restore correcto; build correcto con cero errores/advertencias, ambos fuera del sandbox. Intentos restringidos terminaron con código 1 sin diagnóstico.
- dotnet test HelpDesk.NET.slnx --no-build --filter 'Category!=PostgreSQL': 257 superadas, cero fallidas/omitidas, fuera del sandbox. Intento restringido bloqueado por SocketException/Permission denied de MSBuild.
- Descubrimiento --list-tests --filter 'Category=PostgreSQL': 281 casos; no ejecuta fixture ni conecta.
- HELPDESK_TEST_CONNECTION_STRING ausente: cero pruebas PostgreSQL ejecutadas en esta revisión. Sin conexión a desarrollo, migraciones ni modificaciones de sus seis tickets o usuarios; no se ha consultado su contenido.
- git diff --check correcto. Sin commit ni push, activación del administrador ni otras etapas.

Pendiente: suite PostgreSQL corregida y repetición de concurrencia exclusivamente en helpdesk_test_db según POSTGRESQL_TESTS.md. La etapa 9.4 sigue pendiente de cierre.

## Cierre funcional de la etapa 9.4 — 27 de octubre de 2026

Resultados manuales confirmados por el usuario, sin repetir escrituras durante este cierre documental:

- Primer administrador creado mediante la consola independiente; cuenta ID 3 con correo local esperado y rol Admin.
- Contraseña recuperada correctamente mediante una herramienta temporal fuera del repositorio. No se añade un comando, endpoint ni proceso permanente de recuperación al proyecto.
- Tres usuarios y seis tickets conservados.
- API iniciada en Development; login del administrador HTTP 200.
- `GET /api/users` sin token HTTP 401; con JWT del administrador HTTP 200, incluyendo la cuenta ID 3 con el rol esperado.
- Verificación administrativa superada; etapa 9.4 completada funcionalmente.

La revisión del código confirma las validaciones, el hasher compartido y la protección Admin del directorio. La CLI de bootstrap no restablece contraseñas ni modifica cuentas existentes: rechaza cualquier Admin previo, incluso sin credencial. La intervención temporal de recuperación no cambia esa decisión.

Este cierre solo modifica documentación; no ejecuta bootstrap, recuperación, migraciones ni escrituras de datos. La ejecución posterior de la suite PostgreSQL corregida está confirmada por el usuario: 281 superadas, 0 fallidas.


Comprobaciones ejecutadas para este cierre documental:

- `dotnet build HelpDesk.NET.slnx -p:NuGetAudit=false --nologo`: correcto, cero errores y advertencias. La consulta de vulnerabilidades NuGet se desactivó para esta compilación; no se declara realizada.
- `dotnet test HelpDesk.NET.slnx --no-build --no-restore --filter 'Category!=PostgreSQL' --nologo`: 257 superadas, cero fallidas y cero omitidas.
- Los intentos restringidos fallaron por las limitaciones del sandbox (build sin diagnóstico; tests con permiso denegado al crear sockets de MSBuild). Ambas comprobaciones se completaron fuera del sandbox con autorización.
- Revisión de documentación frente a BootstrapProgram, BootstrapCommand, BootstrapService, PasswordValidation y las políticas/endpoints existentes. Procedimiento de primer Admin y política de 15–128 unidades UTF-16 coherentes con el código.
- `git diff --check` correcto; solo cambios en PROGRESS.md, ARCHITECTURE.md y AUTHENTICATION.md. Sin ejecución de tests PostgreSQL, migraciones, escrituras de datos, commit ni push.


## Confirmación final de pruebas — etapa 9.4

Resultados comunicados y confirmados por el usuario tras ejecutar ambas suites:

| Comprobación | Resultado |
|---|---|
| Pruebas sin PostgreSQL | 257 superadas, 0 fallidas |
| Pruebas PostgreSQL | 281 superadas, 0 fallidas |
| Total | **538 superadas, 0 fallidas** |
| Build anterior | 0 errores, 0 advertencias |
| Login del administrador | HTTP 200 |
| Acceso administrativo autenticado | HTTP 200 |
| Auditoría de aislamiento PostgreSQL | Superada |

La etapa 9.4 queda completada con ambas suites superadas. Las menciones históricas a ejecución PostgreSQL pendiente ya no representan el estado vigente. Se mantiene el procedimiento de creación del primer Admin en AUTHENTICATION.md, incluida la política de 15–128 unidades UTF-16.

Esta actualización solo registra los resultados confirmados; no vuelve a ejecutar pruebas, migraciones ni operaciones de base de datos. Verificación documental mediante `git diff --check` y revisión de archivos modificados; sin commit ni push.


## Fase 10.1 — base Angular y conexión HTTP (27 de octubre de 2026)

- Proyecto generado con Angular CLI 22.2.4; dependencias instaladas con Node 24.15.0 y npm 11.12.1. TypeScript 6, Vitest y lockfile versionado, sin CLI global ni dependencias visuales adicionales.
- Organización mínima por funcionalidad: `layout`, `features/home` y `core/api`. Presentación separada en `HomeIntro`; servicio health inyectado y estado de la página mediante signals.
- Navegación Router, título de documento, idioma español, enlace para saltar al contenido, foco visible, estados anunciados con `role="status"`, iconos decorativos ocultos al lector y respeto de movimiento reducido.
- SCSS con tokens globales y estilos locales; layout adaptable para escritorio y móvil, sin métricas ni incidencias ficticias.
- Documentación de arranque y proxy en README. Exclusiones de node_modules, dist, caché Angular y cobertura; `package-lock.json` conservado.

Validaciones realizadas:

- `npm run build`: correcto, sin advertencias en la versión final. Un aviso inicial de presupuesto SCSS se resolvió separando la presentación en su componente, sin aumentar los presupuestos.
- `npm test -- --watch=false`: 14 pruebas superadas, cero fallidas. HTTP simulado; cubren navegación, carga, éxito, error, reintento, respuesta inválida, timeout y cancelación.
- API existente: GET `/api/health` correcto. Angular `/`: HTTP 200. Proxy real `http://localhost:4200/api/health`: HTTP 200 y contrato esperado. Solo peticiones de lectura, sin consultas a PostgreSQL.
- Revisión visual con Firefox headless a 1440 × 1100 y 390 × 1200; layout de escritorio y móvil con conexión correcta.
- `dotnet build HelpDesk.NET.slnx --no-restore --nologo`: correcto, cero errores y advertencias. `dotnet test HelpDesk.NET.slnx --no-build --no-restore --filter 'Category!=PostgreSQL' --nologo`: 257 superadas, cero fallidas/omitidas. Sin ejecutar las pruebas PostgreSQL ni migraciones.
- El intento inicial de generación Angular quedó sin salida dentro del sandbox; se canceló antes de crear archivos y se completó fuera de él. El sandbox también bloqueó sockets del servidor Angular y el build de MSBuild; repetidos fuera con autorización. Firefox necesitó crear previamente sus perfiles temporales en `/tmp`. Ninguno de estos diagnósticos cambió configuración de producción.

`git diff --check` correcto, incluida revisión de whitespace de los 34 archivos nuevos. Comprobado que node_modules, dist, caché y cobertura están excluidos y que package-lock.json no está ignorado. `git diff --exit-code` sobre los tres proyectos .NET y la solución confirma que no han cambiado.

La fase 10.1 añade únicamente el cliente, documentación y exclusiones de archivos generados; no modifica datos, endpoints ni autenticación. Sin commit ni push.


## Fase 10.2 — autenticación y sesiones Angular (27 de octubre de 2026)

Revisión previa de AGENTS.md, documentación, contratos y proxy, con repositorio limpio. Login usa email/password y respuesta accessToken/tokenType/expiresIn. Registro usa name/email/password, responde usuario público con 201 y fija User en servidor. Ningún endpoint nuevo.

- Nuevos archivos en `core/auth` para contratos, servicio de sesión, interceptor y guards; páginas en `features/auth` y menú de sesión en `layout`.
- Contraseñas ocultas en inputs, autocomplete apropiado, etiquetas y errores accesibles; política de registro 15–128 unidades UTF-16 sin recortar, normalizar ni truncar. Login no fuerza esa longitud.
- Token solo en memoria, sin logs o secretos en configuración. Los claims se leen para UX, no se verifican criptográficamente en el navegador. La expiración utiliza el límite menor de exp y expiresIn; al leer la sesión vuelve a comprobarse el reloj para cubrir pestañas suspendidas. Se admite para nbf la misma tolerancia inicial de 30 segundos del backend, sin prolongar exp.
- Interceptor limitado a URLs relativas protegidas, con normalización de ruta y exclusión de separadores codificados; no envía tokens a servicios externos ni a endpoints públicos. Redirecciones desactivadas para credenciales y peticiones Bearer.
- Logout local, 401 autenticado y caducidad limpian estado. Versionado de sesión evita carreras entre login/logout y respuestas HTTP tardías.
- Registro no selecciona rol ni inicia sesión automáticamente. `/session` muestra identidad, rol y vencimiento; los guards por rol quedan preparados para futuras rutas, sin paneles simulados.
- Pruebas nuevas con HttpTestingController, fixtures exclusivas de tests y relojes controlados. Ninguna respuesta o cuenta ficticia se incorpora al funcionamiento de producción. Los archivos de pruebas existentes se conservan intactos.

Validaciones realizadas:

- `npm run build`: correcto, sin advertencias. No se añaden dependencias ni se modifica package-lock.json.
- `npm test -- --watch=false`: **105 pruebas superadas, 0 fallidas**, en 10 archivos; las 14 anteriores siguen intactas. Las nuevas cubren contratos reales, formularios, mensajes seguros, roles, interceptor, sesión en memoria, caducidad, cancelación, condiciones de carrera, navegación privada y logout desde el menú real. Fixtures excluidas del código de aplicación; sin cuentas o respuestas simuladas en producción.
- `dotnet build HelpDesk.NET.slnx --no-restore --nologo`: correcto, 0 errores y 0 advertencias.
- `dotnet test HelpDesk.NET.slnx --no-build --no-restore --filter 'Category!=PostgreSQL' --nologo`: 257 superadas, 0 fallidas/omitidas. Sin pruebas PostgreSQL ni migraciones.
- Revisión visual con Firefox headless: login en 1440 × 1100 y registro en 390 × 1250, sin introducir credenciales ni enviar formularios.
- El sandbox bloqueó el build .NET sin diagnóstico y el puerto Angular con EPERM; se completaron las comprobaciones necesarias fuera del sandbox con autorización. El puerto 4200 ya estaba ocupado, así que la revisión visual utilizó temporalmente 4201 sin cambiar la configuración ni detener el servidor existente.
- `git diff --check` y revisión de whitespace de archivos nuevos correctos. `git diff --exit-code` confirma que los proyectos .NET, su solución, sus pruebas y los archivos de tests Angular anteriores no cambian. Revisión de TypeScript sin uso de localStorage, sessionStorage, document.cookie o logs de aplicación.

La verificación manual de login con credenciales reales y el registro válido no se ejecutan para respetar la base de datos; pasos en README. El registro válido debe comprobarse únicamente con una API configurada para una base aislada. No se modifican datos durante la implementación. Sin commit ni push.


## Fase 10.3.1 — listado de tickets (27 de octubre de 2026)

Revisión previa con repositorio limpio, contratos de Program.cs, TicketPageDto y Ticket, enums y TicketAccess. GET /api/tickets admite search/status/priority/category/page/pageSize. Orden fijo por CreatedAt e Id descendentes; no admite ordenar por parámetros. Respuesta paginada con items/totalCount/page/pageSize/totalPages y IDs de relaciones nullable, sin nombres de usuarios.

- Ruta privada `/tickets` con el authGuard existente, carga bajo demanda y consultas relativas con HttpClient. El interceptor JWT actual ya cubre la ruta; no se cambia.
- Tipos y comprobación de la respuesta real antes de mostrar filas. Tabla de escritorio y tarjetas en móvil; datos y totales únicamente de la API. Técnico identificado por ID o Sin asignar; fechas locales.
- Búsqueda literal con debounce de 350 ms, filtros por enums admitidos, tamaño 1–100 y paginación. Los cambios de filtros/tamaño reinician la página. No se añaden filtros de usuario/asignación ni ordenación no soportados.
- URL como fuente de la consulta, normalización de entradas inválidas y restauración al navegar por el historial. Un único switchMap cancela HTTP y debounce al cambiar cualquier criterio, navegar o salir; peticiones con timeout de 15 segundos y sin caché.
- Estados explícitos de carga, error, lista vacía, ausencia de coincidencias y página fuera de rango, con reintento o recuperación. Los errores no reflejan cuerpos del proveedor; 401 sigue delegado a la autenticación existente.
- Nuevas pruebas con HTTP simulado y Router real, sin usar cuentas reales ni acceder a PostgreSQL. Las fixtures no se incorporan al código de producción.

Validaciones realizadas:

- `npm run build`: correcto, sin advertencias.
- `npm test -- --watch=false`: **162 superadas, 0 fallidas**, en 15 archivos. Se conservan las 105 pruebas anteriores; solo se actualiza la expectativa obsoleta sobre el enlace a tickets, con autorización del usuario. Nuevas pruebas de servicio, consulta URL, interacciones, tabla segura y Router real: filtros, búsqueda/debounce, historial, paginación, validación de respuesta, timeout, error, vacío, reintento, cancelación, recuperación de páginas y acceso por los tres roles.
- Los tres fallos iniciales correspondían a tests nuevos: un caso construía una respuesta válida mientras esperaba rechazo y el doble de Router no serializaba los números como strings. Se corrigieron las fixtures/doble y se añadieron casos con Router real; suite final superada.
- `dotnet build HelpDesk.NET.slnx --no-restore --nologo`: correcto, 0 errores y 0 advertencias. El intento dentro del sandbox falló sin diagnóstico; repetido fuera con autorización.
- `dotnet test HelpDesk.NET.slnx --no-build --no-restore --filter 'Category!=PostgreSQL' --nologo`: 257 superadas, 0 fallidas/omitidas. No se ejecutaron las pruebas PostgreSQL.
- `git diff --check` y revisión de whitespace de los 15 archivos nuevos correctos. Backend, solución, autenticación, proxy y dependencias intactos. Nueve de los diez archivos de pruebas Angular anteriores no cambian; en session-menu.spec.ts solo cambia una aserción obsoleta, autorizada por el usuario.

Cierre de navegación: enlace autenticado añadido con los mismos estilos e iconografía de la barra lateral. Pruebas con Router real verifican el clic, la clase active y aria-current con y sin filtros, su desactivación al salir y la ausencia del enlace sin sesión. El guard redirige al login antes de consultar tickets. Build Angular y suite completa repetidos: sin advertencias y 162 pruebas superadas.

Limitaciones: No se verificó visualmente un listado autenticado con datos reales ni se manejaron credenciales: el procedimiento manual queda para una cuenta existente, sin crear datos para preparar la prueba. Ordenación fija y técnico por ID porque así lo ofrece la API. Sin migraciones, escrituras de datos, commit ni push.


## Fase 10.3.2 — creación y detalle (27 de octubre de 2026)

Revisión previa de AGENTS.md, documentación, repositorio limpio, DTOs y endpoints. POST /api/tickets permite cualquier cuenta autenticada, valida título obligatorio/máximo 100 unidades UTF-16, descripción obligatoria y enums; ignora creador enviado y responde 201 con Ticket y Location. GET /api/tickets/{id} devuelve solo una incidencia visible o 404; no distingue inexistencia de falta de visibilidad. No hay fecha de modificación ni nombres de usuarios en la respuesta.

- Formulario reactivo en features/tickets/create, con defaults Medium/Other y sin campos de creador, estado, fecha o asignación. Valida espacios de .NET y longitud UTF-16 sin transformar los textos ni añadir límite a descripción.
- Métodos create/get en TicketService, compartiendo la validación del contrato con el listado. El POST envía exactamente cuatro campos y exige respuesta 201 con Ticket válido. No usa Location como destino de navegación.
- Botón Nuevo ticket para cuentas autenticadas y título del listado como botón de acceso al detalle. La tabla emite selección y el listado navega, manteniendo el componente de presentación independiente del Router. No es necesario modificar las pruebas anteriores por nuevas dependencias de navegación.
- Página features/tickets/detail, con descripción completa y texto escapado, fecha local y relaciones nullable representadas por ID o ausencia. Comparte estilos de badges mediante un mixin SCSS, y los estilos base de página con creación.
- Guards e interceptor existentes reutilizados sin cambios. Ruta estática new antes del ID; contexto de filtros/página conservado al volver al listado. Confirmación de creación transmitida como estado efímero de navegación, no en el JWT ni en almacenamiento persistente.
- Carga, errores seguros 400/401/403/404/409/red, ticket no disponible, reintento de lectura y cancelación al cambiar ID o salir. Envios bloqueados mientras hay petición pendiente y tras éxito confirmado, incluso si falla la navegación.
- Sin reintentos automáticos del POST. Se explica que timeout, desconexión o cancelar el cliente no garantizan rollback en el servidor. Revisar el listado antes de reenviar una creación incierta; no se propone ni aplica una modificación del backend.

Validaciones realizadas:

- `npm run build`: correcto, sin advertencias. Se conservan los presupuestos SCSS y no se añaden dependencias.
- `npm test -- --watch=false`: **226 superadas, 0 fallidas**, en 19 archivos. Las 162 anteriores permanecen intactas; cuatro nuevos archivos prueban servicio, formulario, detalle y rutas con HTTP simulado. Incluyen UTF-16/espacios, enums, envío duplicado, respuesta 201, Location externo ignorado, confirmación, retorno con filtros, los tres roles, protección anónima, 400/401/403/404/409, red, timeout, respuesta incorrecta, XSS escapado y cancelación.
- `dotnet build HelpDesk.NET.slnx --no-restore --nologo`: correcto, 0 errores y 0 advertencias. El intento restringido falló sin diagnóstico; completado fuera del sandbox con autorización.
- `dotnet test HelpDesk.NET.slnx --no-build --no-restore --filter 'Category!=PostgreSQL' --nologo`: 257 superadas, 0 fallidas/omitidas. Sin ejecutar pruebas PostgreSQL ni migraciones.
- `git diff --check` y revisión de whitespace de los 14 archivos nuevos correctos. Backend, solución, autenticación, proxy, dependencias y los 15 archivos de pruebas Angular anteriores sin cambios. No ha sido necesaria ninguna excepción para modificar pruebas previas.
- Verificado que las fixtures no aparecen en el build de producción. No se utilizan datos simulados en la aplicación.

Limitaciones: la comprobación visual/manual autenticada con datos reales queda para el usuario; no se solicitan credenciales ni se crean tickets reales durante la implementación. La creación manual debe realizarse solo en un destino autorizado para escritura, preferiblemente aislado y ya preparado, siguiendo README. El backend solo ofrece fecha de creación e IDs de usuarios, y no garantiza idempotencia del POST; no se modifica para ampliar ese contrato. Sin commit ni push.


## Fase 10.3.3 — edición y gestión (3 de noviembre de 2026)

Revisión previa con repositorio limpio, AGENTS, documentación, endpoints/DTOs, TicketAccess, transiciones y componentes existentes. PUT solo admite title/description; PATCH independientes para status, priority, category y assignment. Todos responden Ticket con 200. Se conservan validaciones reales y 400/401/403/404/409 según operación. DELETE existe solo para Admin, pero queda fuera del frontend solicitado.

TicketManagement encapsula formularios reactivos y permisos de presentación; el detalle recibe el Ticket confirmado mediante output. TicketService construye cada DTO con campos explícitos y comprueba la respuesta y su ID. No se carga el directorio de usuarios: asignación por ID sin inventar nombres. Se reutilizan validadores Unicode/UTF-16, labels y SCSS existentes. La API sigue decidiendo ante cambios concurrentes de asignación/rol.

Nuevas pruebas aisladas de servicio, componente e integración del detalle cubren DTOs, permisos de los tres roles y técnico no asignado, validación de textos/IDs/transiciones, bloqueo duplicado y carga, errores 400/401/403/404/409/red, respuesta con ID incorrecto, confirmación, actualización visible y conservación del enlace al listado con filtros/página. No se modifican tests previos ni se escriben tickets reales.

Validación ejecutada:

- `npm test -- --watch=false`: **243 superadas, 0 fallidas**, 22 archivos. Las 226 anteriores permanecen intactas. Hubo ejecuciones intermedias con timeouts de 5/10 segundos y fallos derivados de TestBed; la repetición final completa pasó sin cambiar tests/configuración para aumentar plazos. La causa exacta de esos timeouts no está determinada; la primera coincidió con builds paralelos.
- `npm run build`: correcto, sin advertencias, también tras el ajuste final que bloquea actualizar durante un guardado.
- `dotnet build HelpDesk.NET.slnx`: correcto, 0 errores y 0 advertencias. El sandbox falló sin diagnóstico; ejecutado fuera con autorización.
- `dotnet test HelpDesk.NET.slnx --filter 'Category!=PostgreSQL'`: **257 superadas, 0 fallidas/omitidas**. El intento restringido falló por sockets de MSBuild; completado fuera con autorización. Sin suite PostgreSQL ni migraciones.
- `git diff --check`: correcto. Backend, solución, proyectos .NET, dependencias y pruebas anteriores sin cambios. Archivos nuevos revisados para whitespace.

Limitaciones: asignación por ID conocido, sin selector de directorio. Sin ETag/versionado ni guardado conjunto; el backend conserva última escritura para edición administrativa concurrente. Fallo de red, timeout, respuesta ilegible o cancelación no garantiza rollback; revisar mediante Actualizar detalle antes de repetir. La revisión visual y las escrituras manuales autenticadas quedan pendientes para el destino aislado autorizado descrito en README. Sin commit ni push.

## Fase 10.4 — panel de técnicos y cierre de validación (4 de noviembre de 2026)

Se retoma la implementación guardada tras el reinicio: nueve archivos modificados y tres nuevos sin seguimiento. Se revisaron AGENTS.md, documentación, diff y tests sin descartar cambios. Se conserva íntegro el código de producción recibido: filtro assignedToMe en GET /api/tickets, panel /my-tickets, contadores, navegación y gestión de estado reutilizada. No se reimplementa el panel ni se modifican las aserciones existentes.

Diagnóstico de los fallos anteriores:

- .NET: el registro anterior contiene 257 éxitos y ocho HTTP 500 en AssignedToMeContractTests, pero no conserva las excepciones internas. El archivo ya corregido configura una conexión ficticia no sensible para construir DbContext sin abrir PostgreSQL. La explicación compatible con esa corrección es la falta de ConnectionStrings:DefaultConnection: Minimal API resuelve el contexto por DI antes de ejecutar la validación del handler, y su registro lanza InvalidOperationException si falta la configuración. No se puede certificar retrospectivamente la excepción del proceso anterior; los ocho errores no se reproducen con el archivo guardado, que supera sus ocho casos. No se cambió producción para eludirlos.
- Angular: los dos archivos que contienen los tres fallos anteriores pasan aislados (20 casos). La suite completa con paralelismo reproduce los timeouts del panel y de creación para User, y añade timeouts en listado y rutas existentes: 266 éxitos y cuatro fallos. Aparece también ApplicationRef destruida tras expirar una prueba, consistente con tareas pendientes durante el desmontaje. La petición ausente del resumen del registro anterior no se reproduce; pudo ser un efecto posterior al timeout, sin evidencia suficiente para asegurar su causa histórica exacta.
- Comparación controlada: la misma suite de 270 casos pasa con archivos en serie en 4,50 segundos mediante configuración temporal. Se guarda únicamente `test.fileParallelism=false` en HelpDesk.Web/vitest.config.mjs y se registra con runnerConfig en angular.json. La ejecución normal vuelve a pasar los 270 casos en 4,11 segundos. La evidencia apunta a contención entre workers Angular/jsdom; no a un fallo funcional demostrado del panel. No se aumentan timeouts ni se desactiva el aislamiento ni se reducen casos o aserciones.

Validación realmente ejecutada:

| Comando | Resultado |
| --- | --- |
| `dotnet test HelpDesk.Tests/HelpDesk.Tests.csproj --no-restore --filter FullyQualifiedName~AssignedToMeContractTests --nologo` | 8 superadas, 0 fallidas/omitidas |
| Desde HelpDesk.Web: `npm test -- --watch=false --include=src/app/features/tickets/technician-panel.spec.ts --include=src/app/features/tickets/ticket-create-detail-routing.spec.ts` | 20 superadas, 0 fallidas |
| `dotnet build HelpDesk.NET.slnx --no-restore --nologo` | Correcto, 0 errores y 0 advertencias |
| `dotnet test HelpDesk.NET.slnx --no-build --no-restore --filter 'Category!=PostgreSQL' --nologo` | 265 superadas, 0 fallidas/omitidas |
| Desde HelpDesk.Web: `npm run build` | Correcto, sin advertencias |
| Desde HelpDesk.Web: `npm test -- --watch=false`, con configuración final | 270 superadas, 0 fallidas, 24 archivos |
| `git diff --check` y comprobación de whitespace de archivos nuevos | Correctos |

Los casos dirigidos están incluidos en sus suites: no se suman de nuevo. Total final de las dos suites: 535 pruebas superadas, cero fallidas. La primera ejecución .NET en sandbox no pudo arrancar por SocketException (permiso denegado al crear pipes de MSBuild); se completaron las comprobaciones .NET fuera del sandbox con autorización. No hubo bucles de reintentos.

Limitaciones: HELPDESK_TEST_CONNECTION_STRING no está configurada, por lo que no se ejecutó integración PostgreSQL. Además, la fixture existente llama a MigrateAsync: no se invocó ni modificó ante la restricción de no ejecutar migraciones. Los ocho casos nuevos PostgreSQL están escritos y compilados, pero no validados contra la base de datos en este cierre. No se consultó ni modificó desarrollo ni datos reales. Comprobación visual/manual autenticada pendiente; instrucciones en README. No se ejecutaron migraciones, ni se añadieron dependencias, ni se hizo commit o push. Cierre de implementación y validación automatizada sin PostgreSQL, con estas limitaciones explícitas.

## Fase 10.5 — administración Angular (4 de noviembre de 2026)

Revisión previa con Git limpio y lectura de AGENTS, README, PROGRESS, ARCHITECTURE, AUTHENTICATION, endpoints/DTOs, validación de usuarios, políticas, guards, servicios y gestión existente de tickets. Los contratos disponibles permiten completar la fase sin modificar backend. Se aplica la guía Sites en modalidad local, sin publicación ni sincronización remota.

Implementado:

- Ruta lazy `/admin` con roleGuard('Admin') y enlace exclusivo con estado activo/aria-current. User/Technician vuelven a /session y las visitas anónimas al login antes de solicitar datos.
- Resumen de los cuatro estados mediante totalCount de cuatro GET paginados con pageSize=1, sin assignedToMe; enlaces al listado filtrado. Lecturas independientes, sin prometer una instantánea atómica.
- UserService consume únicamente GET /api/users y PUT /api/users/{id}. Valida el DTO público, IDs únicos y el ID de respuesta de escritura; conserva solo los cinco campos públicos. Construye el cuerpo de PUT explícitamente y normaliza el correo, sin caché ni reintentos de escritura.
- Directorio completo con búsqueda local por nombre/correo/ID y filtro de rol; se muestran ID, nombre, correo, rol y fecha de alta. Estados de carga, errores, vacío, sin coincidencias y actualización independiente del resumen.
- Edición con formularios reactivos: nombre según espacios Unicode de .NET y máximo 100 unidades UTF-16, correo máximo 254/dominio completo y enums reales. Confirmación explícita de cualquier cambio de rol, anulada si vuelve a editarse el formulario. Advertencias sobre el último Admin y cambio del propio rol. Una respuesta exitosa que cambia el rol propio cierra la sesión para renovar los claims mediante login; otras ediciones no cierran sesión.
- Bloqueo de duplicados y edición mientras guarda; mensajes propios para 400/401/403/404/409/red/respuesta inválida. Fallos de escritura exigen recargar el directorio antes de reenviar. No hay reintentos automáticos ni garantía de rollback por cancelación.
- AssignmentPicker sustituye el campo numérico solo al abrir Asignación como Admin. Carga GET /api/users y ofrece Technician/Admin por nombre y correo con ID interno, conservando selección y opción null. Si el responsable ya no aparece elegible se mantiene el valor y se exige una elección explícita. Carga fallida bloquea el envío de asignación y permite reintentar lectura. Se conserva la comprobación final de rol/existencia y concurrencia en API; las otras operaciones de TicketManagement permanecen iguales.

No se añade creación administrativa: POST /api/users no establece credenciales y no hay activación. Se conserva registro público con User y posterior cambio de rol por Admin. Tampoco hay eliminación de usuarios ni estados de actividad inventados. PUT puede degradar al último Admin y rechaza pasar a User con asignaciones; son reglas del backend existente, no se cambian permisos ni se implementa una protección exclusivamente cliente.

Pruebas y comprobaciones ejecutadas:

| Comando | Resultado final |
| --- | --- |
| Desde HelpDesk.Web: `npm test -- --watch=false` | 320 superadas, 0 fallidas; 28 archivos |
| Desde HelpDesk.Web: `npm run build` | Correcto, sin advertencias |
| `dotnet build HelpDesk.NET.slnx --no-restore --nologo` | Correcto, 0 errores y 0 advertencias |
| `dotnet test HelpDesk.NET.slnx --no-build --no-restore --filter 'Category!=PostgreSQL' --nologo` | 265 superadas, 0 fallidas/omitidas |
| `git diff --check` y whitespace de archivos nuevos | Correctos |
| Diff de API, consola, tests .NET, solución, dependencias y autenticación Angular | Sin cambios |

Se añaden 50 casos Angular en cuatro archivos: servicio de usuarios, panel/directorio, navegación con guards/interceptor y selector integrado. Cubren validación, DTO inválido, cancelación, timeout de lectura, confirmaciones, roles, 401/403, errores de escritura, asignación/desasignación, elegibilidad obsoleta, bloqueo duplicado, sesión y contadores mayores que una página. Las fixtures solo se usan en tests con HTTP simulado.

Se adaptan únicamente dos tests previos por incompatibilidades demostradas: ticket-submit-regression responde al GET de usuarios y selecciona opciones en lugar de escribir en el antiguo input (mantiene aserciones de cuerpo, duplicados, sesión y navegación); session-menu exige el nuevo enlace para Admin y conserva su ausencia para los otros roles. La primera ejecución falló por esas expectativas y dejó TestBed con peticiones pendientes, provocando fallos en cascada; tras adaptar el selector y corregir la preparación de un nuevo caso Technician, los 65 casos dirigidos pasaron. La siguiente suite completa tuvo solo la expectativa antigua del enlace (319 éxitos/1 fallo). Tras corregirla, la suite final pasa sin aumentar timeouts ni alterar configuración de ejecución.

El primer build .NET restringido falló sin diagnóstico de código; build y tests se completaron fuera del sandbox con autorización. Total final de ambas suites, sin sumar ejecuciones dirigidas de nuevo: 585 superadas y cero fallidas.

Limitaciones: no se ejecutó suite PostgreSQL ni migraciones, ni se accedió a datos reales para estas pruebas. La revisión visual autenticada con Admin y datos de prueba queda pendiente; instrucciones completas en README. El directorio es completo y no paginado por contrato, sin información de activación; los contadores y la elegibilidad pueden cambiar entre lecturas. Se conserva última escritura administrativa, sin ETag. Sin cambios de backend/dependencias, publicación, commit o push.

## Fase 10.6.1 — protección del último Admin (4 de noviembre de 2026)

Auditoría previa con Git limpio, lectura de AGENTS/documentación, endpoints/DTOs, autorización y pruebas de transacciones/concurrencia. Única vía HTTP que puede quitar Admin: PUT /api/users/{id}. No hay eliminación/desactivación de usuarios; registro solo crea User y bootstrap solo inserta el primer Admin. La protección anterior por fila no evitaba dos degradaciones simultáneas sobre usuarios distintos.

Se reutiliza el bloqueo de tabla SHARE ROW EXCLUSIVE de bootstrap, dentro del ReadCommitted existente y antes de FOR NO KEY UPDATE en todos los PUT de usuarios. Se comprueba si una transición desde Admin a otro rol dejaría cero Admin, consultando si existe otro bajo el bloqueo. En ese caso se devuelve 409 con error seguro y code=last_admin antes de modificar campos. No se usa un contador sin sincronización. El bloqueo se mantiene hasta commit/rollback; la segunda operación espera y su lectura ReadCommitted ve el resultado confirmado de la primera. Orden de bloqueos: tabla Users → fila usuario → comprobación de asignaciones → escritura. Assignment conserva usuario → ticket, sin cambios.

Todos los PUT toman primero el bloqueo global para evitar inversiones de orden con ediciones que preserven o promuevan Admin. El coste es serializar ediciones y retrasar temporalmente escrituras de Users (registro, aprovisionamiento o rehash), sin bloquear SELECT ordinarios. No se modifica el esquema ni se añaden servicios, dependencias o mecanismos externos de coordinación. Los cambios se mantienen dentro del endpoint sencillo y el protocolo ya existente.

Se preservan permisos Admin, validación 400, inexistente 404, correo duplicado 409 y cambio a User prohibido con asignaciones. Editar al único Admin sin cambiar su rol funciona; degradar uno con otro Admin restante también. JWT no cambia y las peticiones ya autorizadas no se revocan en mitad de su ejecución; aun así deben superar la comprobación transaccional de último Admin.

Angular reconoce solo 409 con código last_admin y muestra texto propio, no cuerpos del servidor. La sesión y el rol confirmado permanecen, el formulario conserva el intento y bloquea guardado hasta recargar. Se mantienen confirmaciones y cierre local de sesión únicamente tras éxito de cambio del propio rol. Textos de ayuda actualizados; sin rediseño.

Pruebas realmente ejecutadas:

| Comando | Resultado |
| --- | --- |
| `dotnet build HelpDesk.NET.slnx --no-restore --nologo` | Correcto, 0 errores y 0 advertencias; compila también los nuevos tests PostgreSQL |
| `dotnet test HelpDesk.NET.slnx --no-build --no-restore --filter 'Category!=PostgreSQL' --nologo` | 265 superadas, 0 fallidas/omitidas |
| Desde HelpDesk.Web: `npm test -- --watch=false --include=src/app/features/admin/*.spec.ts` | 43 superadas, 0 fallidas |
| Desde HelpDesk.Web: `npm test -- --watch=false` | 328 superadas, 0 fallidas; 29 archivos |
| Desde HelpDesk.Web: `npm run build` | Correcto, sin advertencias |
| `git diff --check` y whitespace de archivos nuevos | Correctos |

Total de suites finales: 593 superadas, cero fallidas; no se suman los casos dirigidos otra vez. Ocho nuevos casos Angular verifican los dos roles de destino, confirmación, 409, sesión/formulario/recarga, edición posterior con Admin, mensajes seguros y fallback de otros errores. El primer build .NET en sandbox terminó sin diagnóstico de código; build y tests se completaron fuera con autorización.

Doce nuevos casos PostgreSQL escritos y compilados en TicketEndpointsTests.LastAdmin.cs: rechazo a User/Technician y conservación de campos/ticket/sesión; degradación propia/ajena con otro Admin; restricción de asignaciones; User/Technician sin permisos; validación/404/duplicados; dos órdenes de degradación concurrente con bloqueo real observado mediante pg_blocking_pids. Los casos de último Admin fallan si hay Admin ajeno preexistente y no lo borran ni degradan para preparar el entorno. Limpian solo sus usuarios/tickets propios.

La prueba anterior de unicidad concurrente de PUT se adapta: una barrera que esperaba dos SaveChanges simultáneos bloquearía ahora la primera transacción. Se comprueba en cambio que la segunda espera el bloqueo real, después responde 409 y conserva los campos del perdedor. Se mantiene la carrera original de POST y sus aserciones. Las pruebas existentes de rol/asignación mantienen el bloqueo de fila y su orden.

Limitaciones: HELPDESK_TEST_CONNECTION_STRING ausente; no se ejecutaron los nuevos casos PostgreSQL ni la suite de integración. La fixture actual llama a MigrateAsync, por lo que no se invocó ante la prohibición de migraciones. La protección concurrente queda implementada y compilada, pero su validación real en PostgreSQL está pendiente. Revisión manual autenticada pendiente; pasos en README. La regla conserva al menos una fila Admin, no credenciales operativas; SQL externo puede eludirla y no se repara una base que ya tenga cero Admin. No se modificaron datos reales, esquema, configuración de secretos ni JWT. Sin migraciones, commit o push.

### Cierre de integración aislada de 10.6.1 — 4 de noviembre de 2026

El usuario autoriza preparar un entorno Docker exclusivo y aplicar migraciones solo allí. Se conservan los cambios pendientes existentes. Auditoría de contenedores: no había PostgreSQL aislado reutilizable; la configuración habitual se mantiene intacta y no se conecta a ella.

Se crea PostgreSQL 16.15 en contenedor `helpdesk-1061-pg-33937133`, volumen `helpdesk-1061-data-33937133`, red bridge exclusiva `helpdesk-1061-net-33937133` y publicación únicamente `127.0.0.1:15436`. Credenciales nuevas aleatorias de pruebas fuera del repositorio, directorio privado 0700 y archivos 0600; no se imprimen ni se reutilizan secretos habituales. Sin montajes de bases/configuración de desarrollo. La red internal del primer intento no publicó el puerto en esta instalación Docker: se corrigió solo la red/contenedor exclusivos conservando el volumen, antes de cualquier migración/prueba.

Antes de cada suite se verifica ID de contenedor, volumen, red con un único contenedor, publicación loopback y coincidencia de system_identifier entre TCP y el contenedor. Se comprueban base helpdesk_test_db, rol helpdesk_test_user limitado, ausencia de membresías, sin CONNECT a postgres/template1 y ausencia de helpdesk_db en el clúster. El lanzador temporal construye la conexión exacta y elimina variables heredadas de conexión del proceso hijo; TicketApiFactory/validador mantienen sus defensas y sustitución de DefaultConnection, sin modificaciones. Esquema vacío confirmado antes de iniciar. La fixture aplica siete migraciones únicamente al clúster verificado y con el rol limitado.

Ejecuciones reales, con límites de inactividad de 90 segundos y máximo global de 240 segundos por suite, sin dumps ni secretos en salidas:

| Comprobación | Resultado |
| --- | --- |
| `dotnet test ... --filter 'Category=PostgreSQL&FullyQualifiedName~LastAdmin_'` con conexión aislada | 12 superadas, 0 fallidas/omitidas; 2 segundos |
| `dotnet test ... --filter 'Category=PostgreSQL'` con conexión aislada | 301 superadas, 0 fallidas/omitidas; 23 segundos |
| `dotnet build HelpDesk.NET.slnx --no-restore --nologo` | Correcto, 0 errores y 0 advertencias |
| Desde HelpDesk.Web: `npm run build` | Correcto, sin advertencias |
| `git diff --check` | Correcto |

Los 12 casos están incluidos en los 301 de la suite completa: 301 casos PostgreSQL distintos, 313 ejecuciones contando la pasada dirigida. Se verifica concurrencia real con pg_blocking_pids en los dos órdenes de degradación del último Admin y en las regresiones de rol/asignación/estado; pasa también la carrera de bootstrap mediante procesos CLI reales. No hay fallos ni bloqueos indefinidos. Auditoría final de PostgreSQL: cero deadlocks, cero sesiones activas/bloqueadas/idle-in-transaction de pruebas y cero transacciones preparadas; limpieza con cero usuarios y cero tickets, siete migraciones aplicadas.

Contenedor exclusivo detenido al finalizar; volumen y archivos privados temporales conservados para reutilización controlada. Procedimiento y advertencia de caducidad de /tmp en POSTGRESQL_TESTS.md. No fue necesario cambiar código funcional, tests, fixtures ni configuraciones versionadas. Solo se actualiza documentación del procedimiento y los resultados. No se modificaron bases/datos habituales, ni se ejecutaron migraciones fuera de la instancia exclusiva. Sin commit ni push. Queda pendiente únicamente la comprobación visual autenticada, no la validación PostgreSQL ni la concurrencia.

## Fase 10.6.2.1 — comentarios de tickets (4 de noviembre de 2026)

Inicio con Git limpio, revisión de AGENTS/modelos/contratos/permisos/migraciones/detalle y guía de aislamiento. Decisiones aprobadas: comentario público dentro de la visibilidad del ticket, incluso cerrado; texto plano máximo 4.000 unidades UTF-16; nombre histórico sin correo; cursor ID 20/100; sin edición/eliminación individual, privados o adjuntos. El usuario exige impedir borrado físico con comentarios o futura actividad, sin cascada. Este incremento implementa solo comentarios; no existe TicketActivities ni se registran cambios de propiedades.

Implementación:

- TicketComment con IDs, AuthorNameSnapshot, Content y CreatedAt UTC. DTOs públicos explícitos sin correo/rol/hash. Autor/fecha/ticket se derivan del servidor, ignorando campos adicionales de identidad del cliente.
- AddTicketComments aditiva: tabla, índices de autor y (TicketId, Id), FK Restrict hacia ticket/autor y checks de contenido no blanco Unicode y longitud UTF-16. PostgreSQL cuenta code points: el check suma los caracteres suplementarios para imponer el mismo límite que .NET. Caracteres nulos rechazados con 400 antes de persistir.
- GET/POST /api/tickets/{id}/comments reutilizan RequireAuthorization, CurrentAccount y VisibleTo. GET toma FOR SHARE en ReadCommitted antes de validar visibilidad y materializar la página; POST toma FOR UPDATE antes de visibilidad/validación/inserción. Se conserva la autorización por petición existente y se evita publicar con una asignación anterior al bloqueo. Paginación descendente por ID con Take(pageSize+1), hasMore y nextBeforeId; sin conteos completos ni offset.
- DELETE Admin toma FOR UPDATE, comprueba comentarios y devuelve 409 con code=ticket_has_comments sin modificar filas. FK Restrict protege también contra borrado SQL referenciado; no hay cascada ni endpoint de borrado de comentarios. Si el borrado confirma antes, la publicación concurrente termina en 404; si publica primero, borrar termina en 409.
- Angular añade CommentService y TicketComments en el detalle. Apertura explícita bajo demanda, listado/formulario, fechas locales, Cargar anteriores y estados independientes. Contenido/nombre escapados; validación Unicode/UTF-16/NUL, bloqueo duplicado y de Actualizar detalle durante POST. Un fallo conserva borrador y exige revisar mediante recarga, sin reintentar escritura. Denegaciones limpian comentarios; cambios de ID cancelan lecturas/POST y limpian el contexto, sin asumir rollback del servidor.

Validación ejecutada:

| Comando | Resultado |
| --- | --- |
| Generación EF `migrations add AddTicketComments` con entorno Testing y conexión de diseño exclusiva sin contraseña | Generada, sin conexión/aplicación a base habitual |
| `dotnet build HelpDesk.NET.slnx --no-restore --nologo` | Correcto, 0 errores y 0 advertencias |
| `dotnet test HelpDesk.NET.slnx --no-build --no-restore --filter 'Category!=PostgreSQL' --nologo` | 280 superadas, 0 fallidas/omitidas |
| Lanzador aislado `comments` | 37 PostgreSQL nuevas superadas, 0 fallidas/omitidas |
| Lanzador aislado `all` | 338 PostgreSQL superadas, 0 fallidas/omitidas; 26 segundos |
| Desde HelpDesk.Web: `npm test -- --watch=false --include=src/app/features/tickets/comments/*.spec.ts` | 39 superadas, 0 fallidas |
| Desde HelpDesk.Web: `npm test -- --watch=false` | 367 superadas, 0 fallidas; 32 archivos |
| Desde HelpDesk.Web: `npm run build` | Correcto, sin advertencias; repetido tras bloquear actualización durante publicación |
| `git diff --check` y whitespace de archivos nuevos | Correctos |

Total final: 985 casos superados, sin sumar otra vez las ejecuciones dirigidas. Se añaden siete casos unitarios .NET y ocho casos de JWT inválido para las dos rutas nuevas, 37 PostgreSQL y 39 Angular. La expectativa de rutas protegidas se actualiza de 16 a 18 manteniendo las comprobaciones de anonimato/autorización. La limpieza de integración elimina dependencias solo de tickets propios antes de borrar esos tickets y sus usuarios; ninguna limpieza global.

Pruebas PostgreSQL cubren roles/visibilidad/cerrados, 400/401/403/404, identidad/fecha no falsificables, nombre histórico tras renombrado, persistencia/precisión UTC, límites ASCII/emojis/espacios Unicode, cursor con nuevas inserciones sin cruces ni duplicados, 409 de borrado y FK directa sin cascada. Seis casos de carrera observan espera real mediante pg_blocking_pids e interceptores: lectura/publicación antes y después de reasignación; publicación/borrado en ambos órdenes, sin sleeps de coordinación. Pasan también todas las regresiones anteriores, incluida la protección del último Admin.

Antes de cualquier operación de base se arranca únicamente helpdesk-1061-pg-33937133 y se verifica identidad TCP, ID de contenedor/volumen/red, puerto 127.0.0.1:15436 y rol limitado mediante el lanzador privado. La fixture aplica exclusivamente allí 20261104110125_AddTicketComments: ocho migraciones totales, ninguna sobre desarrollo. Auditoría posterior: cero usuarios, tickets y comentarios; cero deadlocks/sesiones bloqueadas o idle-in-transaction/transacciones preparadas. Contenedor detenido al finalizar y volumen conservado. Credenciales fuera del repositorio, no expuestas.

Limitaciones: revisión visual/autenticada manual pendiente; procedimiento en README. Sin idempotencia del POST ni garantía de rollback por cancelación/timeout. Se conserva el nombre histórico de autores, pero no se registra actividad de cambios de ticket; ese segundo incremento requerirá su propia implementación y migración. No se migró la base habitual ni se modificaron datos reales, JWT o dependencias. Sin commit ni push.
