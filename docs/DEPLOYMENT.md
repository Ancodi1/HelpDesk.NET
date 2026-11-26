# Preparación de producción — 10.7.4

El despliegue en Render está aplazado indefinidamente. La configuración se conserva
como referencia avanzada; no hay una aplicación públicamente desplegada.

No publica servicios ni ejecuta migraciones automáticamente. Una imagen contiene Angular
22 compilado y API .NET 10, bajo un único origen y puerto HTTP interno 8080.

## Construcción y reproducibilidad

Desde la raíz: `docker build -t helpdesk:local .`. Node/SDK solo existen en etapas de
construcción; la final contiene ASP.NET runtime y la publicación. `npm ci` usa el lockfile.
Para un release registrar commit, arquitectura, digest final y digests inmutables de
las tres imágenes base, pasados con `--build-arg NODE_IMAGE=...`, `SDK_IMAGE=...` y
`RUNTIME_IMAGE=...`. Desde 10.7.5 los valores por defecto están fijados por digest y NuGet usa lockfile;
actualizarlos deliberadamente al revisar parches. No garantiza reconstrucción idéntica
byte a byte. La etapa SDK usa 10.0.404 y el runtime ASP.NET 10.0.15; Docker no
copia global.json, por lo que emplea esa banda del SDK dentro de la imagen. Ambos
SDK (10.0.115 local y 10.0.404 en imagen) incluyen runtime 10.0.15. La etapa Node usa Node 24.22.2 en el digest fijado e
instala npm 11.12.1, como CI. No pasar secretos como build args ni incluirlos en el cliente.

## Configuración por entorno

Development conserva User Secrets y `ng serve` con proxy local. Testing usa únicamente
las fixtures y guardias de POSTGRESQL_TESTS.md. Production usa appsettings.Production.json,
rechaza AllowedHosts vacío/comodines y no carga User Secrets. Demo sigue desactivado;
activación y preparación separada exclusivamente según DEMO.md.

Montar un directorio privado de secretos en `/run/secrets:ro`, con archivos legibles por
UID 1654 (verificar UID en la imagen elegida), nombres `Jwt__SigningKeyBase64` y
`ConnectionStrings__DefaultConnection`. El proveedor KeyPerFile convierte `__` en `:`;
sus valores prevalecen sobre otras fuentes. No montar ahí configuración de desarrollo.
La conexión debe usar el rol limitado, TLS con `SSL Mode=VerifyFull` y CA confiable cuando
PostgreSQL no esté en una red local aislada. JWT: clave aleatoria externa de al menos
32 bytes Base64; conservar emisor/audiencia y arquitectura de autenticación existentes.
Variables no secretas en un archivo de operación externo:

```text
ASPNETCORE_ENVIRONMENT=Production
AllowedHosts=<nombre-dns-exacto>
Jwt__Issuer=<emisor>
Jwt__Audience=<audiencia>
ReverseProxy__KnownProxies__0=<ip-del-proxy-inmediato>
```

Ejecutar después de migrar y comprobar permisos:

```sh
docker run -d --name helpdesk --read-only --tmpfs /tmp:rw,noexec,nosuid,size=64m \
  --cap-drop ALL --security-opt no-new-privileges \
  --env-file /ruta/privada/produccion.env \
  --mount type=bind,src=/ruta/privada/secretos,dst=/run/secrets,readonly \
  -p 127.0.0.1:8080:8080 helpdesk:local
```

## Proxy, HTTPS y HTTP

El proveedor/proxy debe terminar TLS, redirigir HTTP público a HTTPS, validar Host,
reemplazar X-Forwarded-For y X-Forwarded-Proto con valores propios, y aislar el puerto
interno mediante red/firewall. Se admite un salto y una lista de IP exactas; sin lista
no se procesan forwarded headers. No usar ASPNETCORE_FORWARDEDHEADERS_ENABLED=true.
No se acepta X-Forwarded-Host. Reconfigurar IPs al cambiar proxy y probar antes de publicar.
El middleware se ejecuta antes de autenticación/cuotas; los cupos anónimos usan así la
IP validada. Cada instancia mantiene cuotas propias: varias requieren cuota en gateway.

HSTS solo para HTTPS reconocido; el proxy también debe emitirlo en sus errores. La API
no redirige HTTP interno para evitar bucles. Todas las respuestas de aplicación usan
no-store, incluidas privadas y errores. Desactivar caché de /api en CDN/proxy. Se añaden
nosniff, DENY, Referrer-Policy y Permissions-Policy. CSP limita marcos, objetos y base;
no restringe scripts/estilos con una política incompatible con Angular. Ampliarla exige
pruebas de navegador y nonces/hashes. Excepciones HTTP producen error genérico; logs
operativos son privados. No habilitar logging de cuerpos, tokens o SQL sensible.

## Migraciones como operación independiente

1. Crear una base exclusiva y roles separados mediante el administrador PostgreSQL.
   Propietario/migrador y runtime: LOGIN, NOSUPERUSER, NOCREATEDB, NOCREATEROLE,
   NOREPLICATION, NOBYPASSRLS; runtime no es miembro del propietario.
2. Revocar CONNECT/TEMP de PUBLIC en esa base y conceder solo CONNECT a ambos roles.
   Runtime no debe ser propietario de base, esquema, tablas ni secuencias.
3. Desde una estación/CI privada con SDK 10.0.115 o parche compatible y dotnet-ef **10.0.15**, generar artefacto SQL:
   `dotnet ef migrations script --idempotent --project HelpDesk.Api -o /ruta/privada/migrations.sql`.
   Revisar el SQL y respaldar antes de aplicar. Configuración externa de diseño si se
   solicita; nunca usar credenciales habituales para preparar o validar artefactos.
4. Ejecutar SQL revisado con `psql -X -v ON_ERROR_STOP=1 -f ...` mediante conexión
   explícita a esa base, usando el migrador y un archivo pgpass privado (0600).
   No pasar contraseñas por argumentos. No ejecutar estos pasos en producción durante
   esta fase. No hay llamadas Migrate/EnsureCreated en la API.
5. Aplicar `deploy/runtime-grants.sql` como propietario; conceder CONNECT previamente.
   No otorgar privilegios por defecto sobre tablas futuras sin revisión. Rotar/retirar
   acceso del migrador tras la operación. Bootstrap y demo siguen como operaciones
   privadas independientes; sus secretos nunca entran en la imagen final.
6. Arrancar API con runtime, verificar readiness, login y permisos antes de habilitar
   tráfico. Una migración fallida bloquea la activación; no intentar reparar desde API.

## Sondas y resolución de errores

- `/api/health` conserva el contrato histórico de vida.
- `/api/health/live`: 200 indica proceso HTTP funcionando, sin consultar base.
- `/api/health/ready`: 200 si puede consultar las cuatro tablas necesarias; 503 genérico
  ante fallo, con cancelación de tres segundos. No muestra host, credenciales o SQL.

Configurar el orquestador para enviar tráfico solo tras readiness 200 y reiniciar solo
por liveness fallida. No usar readiness como liveness durante una caída PostgreSQL.
503: revisar red, TLS, esquema y grants en canal privado. Arranque rechazado: revisar
hosts/JWT y permisos de secretos. 404 en assets: confirmar salida browser de Angular.
401/403: comprobar configuración JWT y cuenta/rol actuales, sin registrar tokens.
429: respetar Retry-After; verificar IP del proxy y no ampliar confianza globalmente.
Rutas SPA sin extensión admiten acceso directo; archivos ausentes y /api desconocidas
no deben devolver index.html. GET y HEAD del frontend son públicos; API mantiene roles.

## Validación aislada

Usar siempre una instancia PostgreSQL nueva, volumen y red exclusivos, puerto loopback,
identidad Docker/TCP verificada y bases helpdesk_test_db/helpdesk_demo_db con sus guardias.
Nunca reutilizar una base habitual. Ver POSTGRESQL_TESTS.md. Probar imagen como no root,
read-only, sin capabilities; rutas SPA, assets, login, 401/403, demo desactivada y cuotas.
Parar PostgreSQL debe cambiar readiness a 503 manteniendo liveness 200. Inspeccionar
configuración/historial/filesystem de imagen para ausencia de secretos, SDK y Node.
La revisión visual en navegador, TLS y proxy reales requiere el entorno concreto y no
queda sustituida por comprobaciones HTTP locales. Resultados ejecutados en PROGRESS.md.

Referencias: [proxy ASP.NET Core 10](https://learn.microsoft.com/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0)
y [fallback Angular](https://angular.dev/tools/cli/deployment).

## Integración continua y recuperación (10.7.5)

[CI_RECOVERY.md](CI_RECOVERY.md) documenta el workflow, sus permisos de lectura,
PostgreSQL desechable y herramientas de respaldo/ensayo de recuperación. CI construye
la imagen pero no la publica ni aplica migraciones en una base de operación. Los
respaldos privados se restauran únicamente en un clúster Docker nuevo y se destruyen
al terminar la comprobación. Recuperar servicio/tráfico, revisar datos y grants,
TLS/proxy, secretos y cualquier publicación siguen siendo operaciones manuales.
El reset de contenido HelpDesk.Demo es distinto de restaurar un backup PostgreSQL.

## Render Free + Neon: preparación del 12 de noviembre de 2026

Un único Web Service Docker, contexto raíz y Dockerfile existente. PORT=8080 y
ASPNETCORE_HTTP_PORTS=8080 (este último ya está en la imagen); PORT por sí solo no
configura Kestrel. No sobrescribir el ENTRYPOINT. Render termina TLS y redirige HTTP
público: https://render.com/docs/web-services .

Health Check Path: **/api/health/live**, independiente de PostgreSQL. /api/health/ready
conserva sus cuatro consultas y presupuesto total de tres segundos para diagnóstico.
Liveness no certifica disponibilidad de Neon. Render limita sus sondas a cinco segundos;
consultar continuamente readiness también puede mantener Neon activo:
https://render.com/docs/health-checks .

Variables de runtime obligatorias:

- ASPNETCORE_ENVIRONMENT=Production (incluida en la imagen).
- PORT=8080; ASPNETCORE_HTTP_PORTS=8080.
- AllowedHosts: hostname exacto onrender.com y dominios propios, separados por punto
  y coma, sin esquema/ruta/comodines. Incluir el dominio usado por las sondas de Render.
- Demo__Enabled=true, Demo__ConnectionString, Demo__InstanceId,
  Demo__UserPassword, Demo__TechnicianPassword. Conexión Npgsql privada directa a
  helpdesk_demo_db como helpdesk_demo_user con SSL Mode=VerifyFull. UUID y contraseñas
  públicas deben coincidir con los datos ya preparados. No volver a inicializarlos.
- Jwt__Issuer, Jwt__Audience y Jwt__SigningKeyBase64, exclusivos del entorno público;
  clave aleatoria de al menos 32 bytes en Base64, estable entre reinicios.
- ReverseProxy__KnownProxies__0 y siguientes: únicamente IPs de proxies inmediatos
  verificadas. No son las IPs de salida de Render ni las del DNS público.

No suministrar DefaultConnection, contraseña Admin, credenciales de propietario o
variables HELPDESK_DEMO_* al contenedor público. Usar variables privadas de runtime,
no build args ni archivos del frontend. /run/secrets, si se usa, prevalece sobre env.
No activar ASPNETCORE_FORWARDEDHEADERS_ENABLED.

### Bloqueo de proxy pendiente de infraestructura

No existe aquí una lista verificada de proxies de Render. No se inventan redes ni se
confía en cualquier emisor. Se conserva un salto, simetría de X-Forwarded-For/Proto y
KnownProxies explícitos. En Production login/registro responden 503 antes de consumir
cuota si el peer de transporte no es un proxy configurado, no se reconoce HTTPS,
falta configuración o la dirección resultante sigue
siendo un proxy configurado. Las sondas permanecen disponibles. No habilitar tráfico
público de login hasta validar la topología: una IP configurada no demuestra que el
último valor de X-Forwarded-For sea realmente el visitante.

Después de crear el servicio, mediante diagnóstico privado y mínimo (sin cuerpos,
Authorization, cookies ni configuración sensible), verificar peer de transporte,
longitudes/orden de cabeceras, reemplazo de valores suministrados por clientes y número
de saltos. Confirmar con Render estabilidad de las direcciones/redes confiables. Si la
topología no encaja con IPs exactas/un salto/simetría, requiere una adaptación revisada;
no desactivar las restricciones. No hay endpoint público de diagnóstico añadido.

Comprobar dos clientes distintos: HTTPS reconocido, IP final de cada cliente, HSTS,
cuotas de login independientes, 429 al agotar diez intentos/minuto por IP y cabeceras
falsificadas sin efecto. Repetir tras redeploy. Las cuotas de cuentas demo se comparten
por diseño; las de proceso se reinician al reiniciar. JWT Bearer en memoria, sin cookies
ni CORS necesarios para Angular/API de mismo origen; no se cambian estas políticas.

### Fallos transitorios y despertar

El arranque demo hace hasta tres intentos de lecturas completas, con esperas de uno y
dos segundos cancelables. Cada intento dispone un contexto/conexión nuevos y repite
las verificaciones. Npgsql clasifica errores de red transitorios; errores PostgreSQL
solo se reintentan para estados de conexión/disponibilidad de lista explícita. No se
reintentan credenciales, permisos, esquema, UUID/marca ni usuarios incorrectos. Al agotar
intentos se falla sin diagnóstico sensible. Los timeouts de conexión/comando siguen
siendo independientes: tres intentos no equivalen a tres segundos de arranque.

Angular reintenta únicamente GET /api/demo hasta dos veces, con pausas de 500/1000 ms,
para red, timeout y HTTP 502/503/504. Cada petición tiene cinco segundos; máximo teórico
aproximado 16,5 segundos más planificación. Respuestas inválidas y otros estados no se
reintentan. Al fallar conserva aviso y elimina cuentas cargadas. Ningún POST se reenvía.

Pendiente comprobar despliegue real, despertar Render/Neon, presupuesto de conexiones,
health checks y login real. No se ejecutan migraciones, seeds o restores al arrancar.
