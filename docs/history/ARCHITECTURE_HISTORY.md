> Archivo histórico: describe decisiones, resultados y planes en sus fechas originales.
> Para el estado vigente, consulta [ARCHITECTURE.md](../ARCHITECTURE.md).

# Arquitectura — HelpDesk.NET

Última actualización: 2026-11-12.

## Estado actual

Fase 10.7.3: modo demo optativo, guardias backend, conexión exclusiva verificada,
consola de dataset/restauración y avisos Angular. Desactivado por defecto, sin
migraciones nuevas ni modificación de JWT/políticas de roles. Decisión 050 y DEMO.md.

Fase 10.7.2: refuerzo de validación y rate limiter integrado por endpoint, sin cambio de arquitectura, esquema, JWT o roles. Decisión 049 y guía SECURITY.md.

Fases 10.1 a 10.6.2.2: Angular con sesión en memoria, gestión de tickets, paneles, comentarios e historial automático. TicketActivities conserva valores y nombres históricos; cambio y actividad comparten transacción y bloqueo del ticket. Decisiones 039–048 al final. Migraciones solo en Docker exclusivo; resultados vigentes en PROGRESS.md. Revisión visual autenticada pendiente.


Revisión del 23 de octubre de 2026: los tres fallos PostgreSQL comunicados en 9.4 se abordan en las pruebas, sin cambios del protocolo de bloqueo, endpoints, esquema ni dependencias. Las comparaciones POST/persistencia usan microsegundos y la barrera de reasignación se sitúa después del UPDATE, antes del commit explícito. Se cubren ambos órdenes con pg_blocking_pids y rechazo del antiguo técnico. Las correcciones quedaron validadas por las 281 pruebas PostgreSQL superadas que confirma el usuario al cierre; junto con las 257 sin PostgreSQL suman 538 superadas y 0 fallidas. Resultados en PROGRESS.md. No constituye una nueva decisión de arquitectura.

La etapa 9.3 protege todas las rutas excepto health/register/login mediante JWT y comprobación de cuenta/rol actual en PostgreSQL. Tickets se filtran por propietario o asignación; la gestión completa y administración de usuarios requieren Admin (decisión 037). La etapa 9.4 incorpora una consola manual del primer Admin, sin cambiar rutas ni permisos; creación real y acceso administrativo confirmados por el usuario al cerrar 9.4 el 27 de octubre de 2026 (decisión 038). Las decisiones anteriores registran la evolución histórica.

El repositorio contiene la solución `HelpDesk.NET.slnx` y los proyectos `HelpDesk.Api` (ASP.NET Core Web API), `HelpDesk.AdminBootstrap` (consola del primer Admin), `HelpDesk.Demo` (consola privada de dataset/restauración) y `HelpDesk.Tests` (xUnit e integración HTTP), todos para `net10.0`. `HelpDeskDbContext` está registrado mediante DI con Npgsql y `ConnectionStrings:DefaultConnection` en modo normal, o la conexión demo explícita validada en modo demo. El cierre del 8 de octubre de 2026 confirmó mediante consultas de lectura PostgreSQL 16.15, la base `helpdesk_db` y `InitialCreate` aplicada en `__EFMigrationsHistory`. Todo el CRUD accede a `Tickets`; la comprobación del 13 de octubre confirmó creación y lectura de un ticket incluso tras reiniciar la API.

`GET /api/tickets` compone un IQueryable con AsNoTracking, filtros y búsqueda ILIKE parametrizada; cuenta antes de ordenar por CreatedAt/Id descendentes y aplicar Skip/Take. Devuelve HTTP 200 con items y metadatos de paginación (decisión 030). `GET /api/tickets/{id}` usa `FirstOrDefaultAsync` y devuelve 200 con el objeto o 404 sin cuerpo. Health mantiene HTTP 200 con `{"status":"ok"}`.

POST inyecta el contexto, registra el nuevo ticket con `Add` y lo persiste con `SaveChangesAsync` antes de responder 201. PUT consulta una entidad seguida por EF Core con `FirstOrDefaultAsync`, valida y guarda sus textos con `SaveChangesAsync` antes de responder 200. DELETE consulta por ID con `FirstOrDefaultAsync`, elimina mediante `Remove` y persiste con `SaveChangesAsync`; devuelve 404 o 204. La lista temporal ya no existe. Los handlers de datos usan directamente EF Core; la emisión JWT se encapsula en un servicio pequeño, sin repositorios ni capas adicionales.

La serialización JSON de las Minimal APIs se configura centralmente con `ConfigureHttpJsonOptions` y `JsonStringEnumConverter`: los estados se devuelven como texto (decisión 019). Las referencias a JSON numérico en decisiones anteriores son históricas.

PATCH aplica las transiciones definidas en `TicketStatusTransitions` y devuelve 409 para cambios prohibidos; repetir el estado actual devuelve 200 sin guardar (decisión 021).

Ticket incorpora Priority (Medium por defecto), independiente de Status. POST permite indicarla y PATCH /api/tickets/{id}/priority la modifica sin afectar otros campos. AddTicketPriority está aplicada según el desarrollador; véase su evolución en decisión 028.

Category clasifica el ticket mediante TicketCategory, con Other por defecto. Se admite en POST y se modifica mediante PATCH /api/tickets/{id}/category; AddTicketCategory está aplicada según el desarrollador (decisión 029).

Ticket referencia opcionalmente a User como creador y asignado mediante dos relaciones independientes (decisión 033). La etapa 8.2 añade GET (listado/ID), POST y PUT con DTOs y validación compartida (decisión 032). El desarrollador comunica AddUsers aplicada a desarrollo y las 318 pruebas hasta la etapa 8.2 superadas; esta sesión no conecta a desarrollo.

## Decisiones iniciales

### 001 — Desarrollo incremental orientado al aprendizaje

Estado: aceptada.

Decisión: implementar únicamente tareas solicitadas, en cambios pequeños, explicando antes el concepto .NET y los archivos afectados.

Motivo: comprender las decisiones y el código, y construir un portfolio que refleje aprendizaje profesional.

Consecuencia: el alcance funcional completo se desarrollará por etapas; cada etapa se validará y documentará.

### 002 — Backend previsto con .NET 10, ASP.NET Core Web API y EF Core

Estado: CRUD completo persistido; migración de estado aplicada por el desarrollador y PATCH de estado implementado.

Decisión: utilizar .NET 10 y ASP.NET Core Web API para el backend, e incorporar Entity Framework Core para persistencia en la etapa correspondiente.

Motivo: aprender desarrollo de APIs y acceso a datos dentro del ecosistema .NET.

Consecuencia: entorno comprobado con SDK .NET 10.0.112 y runtime ASP.NET Core 10.0.12. PostgreSQL y Npgsql se han elegido para la primera integración (decisión 012). Se incorporan EF Core/Design `10.0.12` y Npgsql EF Core `10.0.3`, compatibles con `net10.0`. Todo el CRUD utiliza PostgreSQL.

### 003 — Estructura inicial sencilla

Estado: aceptada.

Decisión: no adoptar Clean Architecture inicialmente ni añadir capas o patrones sin una necesidad concreta. La estructura inicial consiste en un único proyecto `HelpDesk.Api` en la raíz de la solución.

Motivo: reducir complejidad inicial y centrar el aprendizaje en los fundamentos de .NET y ASP.NET Core.

Consecuencia: la organización podrá evolucionar con motivos documentados cuando el proyecto lo requiera.

### 004 — Alcance del dominio previsto

Estado: alcance aceptado; diseño detallado pendiente.

Decisión: contemplar usuarios, técnicos y administradores, así como incidencias, prioridades, categorías, asignaciones, estados, comentarios e historial.

Motivo: practicar un dominio con relaciones, reglas de negocio y responsabilidades distintas.

Consecuencia: entidades, relaciones, transiciones de estado, permisos y mecanismo de historial se definirán al abordar cada tarea. No se establece todavía un esquema de datos ni un contrato de endpoints.

### 005 — Incorporación posterior de tecnologías adicionales

Estado: prevista; implementación pendiente de solicitud.

Decisión: incorporar Angular y TypeScript para el frontend, autenticación y autorización, tests automatizados y Docker en etapas posteriores. El mecanismo de autenticación, herramientas de tests y configuración de contenedores están pendientes.

Motivo: aprender cada concepto con una base comprensible y evitar introducir tecnologías innecesarias.

Consecuencia: no se generan todavía frontend, infraestructura, autenticación ni proyectos de tests. Cada cambio se verificará desde el inicio con los medios disponibles, aunque la suite automatizada se incorpore después.

### 006 — Secretos fuera del repositorio

Estado: aceptada.

Decisión: nunca incluir secretos ni credenciales en archivos versionados o documentación. El mecanismo de configuración segura se concretará cuando se necesite.

Motivo: mantener prácticas profesionales y evitar exponer datos sensibles.

Consecuencia: los ejemplos utilizarán marcadores y las futuras configuraciones sensibles se suministrarán mediante un mecanismo adecuado al entorno.

### 007 — Arranque mínimo de Web API

Estado: implementada.

Decisión: generar la plantilla `webapi` de .NET 10 con Minimal APIs, sin OpenAPI ni HTTPS local en esta etapa. Eliminar el endpoint WeatherForecast y su archivo de peticiones de ejemplo. Mantener `Program.cs`, el archivo de proyecto, `appsettings.json`, `appsettings.Development.json` y `Properties/launchSettings.json`.

Motivo: aprender primero el arranque de ASP.NET Core y la relación entre solución y proyecto con la estructura mínima solicitada.

Consecuencia: `Program.cs` crea el builder, construye la aplicación y ejecuta el servidor. El primer endpoint se registra directamente con `app.MapGet("/api/health", () => new { status = "ok" })`; no hay controllers ni capas adicionales. HTTP se utiliza para la comprobación local; una petición a una ruta sin endpoint devuelve 404. HTTPS y el estilo de los futuros endpoints podrán revisarse cuando se soliciten.

### 008 — Primer modelo de dominio Ticket

Estado: modelo implementado; consulta inicial en memoria sustituida por EF Core en la decisión 014.

Decisión: ubicar una clase C# sencilla `Ticket` en `HelpDesk.Api/Models/Ticket.cs`, con únicamente `Id` (`int`), `Title` (`string`), `Description` (`string`) y `CreatedAt` (`DateTime`), mediante propiedades automáticas públicas.

Motivo: aprender la diferencia entre clase y objeto y representar una incidencia sin introducir persistencia ni capas adicionales.

Consecuencia inicial (histórica): los textos se inicializan con `string.Empty` para evitar valores nulos; no hay validaciones ni asignación automática de identificador o fecha dentro del modelo. El endpoint POST asigna ambos valores al crear el recurso. En la etapa inicial, la clase se utilizaba en el endpoint `GET /api/tickets/{id}`, que recibe el parámetro de ruta como `int id`, consulta mediante `FirstOrDefault` una `List<Ticket>` creada en `Program.cs` al arrancar, con tres objetos de ejemplo (IDs 1, 2 y 3). Si el resultado es `null`, devuelve `Results.NotFound()` (HTTP 404 sin cuerpo); en caso contrario, devuelve `Results.Ok(ticket)` (HTTP 200 con JSON). Los datos se recrean al reiniciar. Sustituye a la ruta literal `/api/tickets/1`; si el segmento no puede convertirse a `int`, ASP.NET Core responde con HTTP 400 antes de ejecutar la función. Cuando encuentra el ticket, ASP.NET Core lo serializa con System.Text.Json, con nombres de propiedades camelCase y fecha ISO 8601. No incorpora configuración de Entity Framework ni persistencia.

### 009 — Creación de tickets en memoria mediante POST

Estado: implementación inicial histórica; entrada evolucionada a DTO en la decisión 010 y persistencia sustituida en la decisión 015.

Decisión inicial: registrar `POST /api/tickets` directamente en `Program.cs`, recibiendo un `Ticket` desde el cuerpo JSON. La decisión 010 sustituye esta entrada por un DTO para delimitar los datos recibidos. Calcular el ID mediante `tickets.Max(ticket => ticket.Id) + 1`, asignar `DateTime.UtcNow`, añadir el objeto a la lista compartida con GET y responder con `Results.Created($"/api/tickets/{ticket.Id}", ticket)`.

Motivo: aprender deserialización del cuerpo, creación de recursos y la respuesta HTTP 201 sin añadir capas ni dependencias.

Consecuencia histórica (antes de la decisión 015): el servidor asigna ID y fecha al nuevo ticket; la respuesta incluye el ticket y una cabecera `Location` que permite consultarlo mediante GET. La lista comienza con tres ejemplos, pero DELETE permite dejarla vacía: en ese caso, el cálculo actual con `Max` falla y POST devuelve HTTP 500. Eliminar el ID máximo también permite que `Max + 1` lo reutilice. La revisión del cálculo queda pendiente; POST se mantiene sin cambios en esta etapa. Los datos se pierden al reiniciar. La colección y el cálculo de ID no están sincronizados para peticiones simultáneas; esta implementación temporal se verifica con peticiones secuenciales. El endpoint valida el título obligatorio (máximo 100 caracteres) y la descripción obligatoria antes de asignar ID y fecha o añadir el ticket. Usa `string.IsNullOrWhiteSpace` y `Title.Length`; el primer fallo devuelve HTTP 400 mediante `Results.BadRequest` con un JSON que contiene `error`. Las peticiones inválidas no modifican la colección. La persistencia permanece pendiente.

### 010 — DTO de entrada para crear tickets

Estado: implementada.

Decisión: crear `DTOs/CreateTicketDto.cs` con únicamente `Title` y `Description`, inicializadas con `string.Empty`. POST recibe este DTO, mantiene las validaciones manuales existentes y, si son correctas, construye un `Ticket` mediante un inicializador de objeto. Copia los textos y asigna fecha UTC en el servidor; desde la decisión 015 el ID lo genera PostgreSQL.

Motivo: separar el contrato de creación del modelo de dominio y evitar que propiedades internas se incorporen accidentalmente a la entrada del cliente al evolucionar `Ticket`.

Consecuencia: el DTO no contiene ID ni fecha; los campos JSON adicionales se ignoran con la configuración actual. Los valores ausentes, nulos o inválidos de los textos siguen devolviendo HTTP 400 antes de crear o guardar el ticket. La colección y las respuestas siguen utilizando `Ticket`; HTTP 201 y `Location`, GET y health se mantienen. El mapeo es manual y no requiere servicios, capas ni dependencias adicionales.

### 011 — Actualización en memoria con PUT y validación compartida

Estado: implementación inicial histórica; persistencia sustituida en la decisión 016.

Decisión: crear `DTOs/UpdateTicketDto.cs` con `Title` y `Description`, inicializadas con `string.Empty`. Registrar PUT por ID directamente en `Program.cs`. Buscar primero el ticket; si existe, validar y actualizar únicamente sus textos. Devolver HTTP 404 si no existe, HTTP 400 con JSON de error si falla la validación, o HTTP 200 con el objeto actualizado.

Motivo: aprender actualización idempotente y conservar las propiedades administradas por el servidor, evitando duplicar las reglas de creación y actualización.

Consecuencia: ID y fecha de creación permanecen intactos; repetir los mismos datos mantiene el mismo estado. Los DTOs de creación y actualización son independientes. La función local `ValidateTicket` recibe dos textos anulables y devuelve el primer mensaje de error o `null`. Centraliza las reglas ya existentes sin servicios ni capas adicionales; POST conserva sus respuestas y comportamiento. En esta etapa inicial, la colección era temporal y no estaba sincronizada para peticiones simultáneas.

### 012 — Preparación de EF Core con PostgreSQL

Estado: contexto, registro y esquema implementados; GET persistidos (decisión 014), POST persistido (decisión 015) y PUT persistido (decisión 016); DELETE pendiente.

Decisión: añadir EF Core y Design `10.0.12` y el proveedor oficial del proyecto Npgsql `10.0.3` (requiere EF Core >= 10.0.4 y < 11). Design usa `PrivateAssets=all`. Crear `Data/HelpDeskDbContext.cs` en el único proyecto, con constructor que recibe `DbContextOptions<HelpDeskDbContext>` y `DbSet<Ticket> Tickets`. Registrar con `AddDbContext` y `UseNpgsql`; su duración predeterminada es scoped.

Motivo: introducir acceso relacional y DI progresivamente sin reemplazar todavía los endpoints ni añadir servicios o repositorios.

Consecuencia: el mapeo configura ID como clave identity by default, título obligatorio/máximo 100, descripción obligatoria y fecha timestamptz. La clase de dominio no necesita atributos ni propiedades nuevas. `IsRequired` configura nulabilidad del esquema; las reglas contra textos vacíos o espacios siguen siendo responsabilidad de la validación HTTP. Npgsql requiere fechas UTC al persistir timestamptz; los valores actuales ya se crean con UTC.

La cadena se obtiene de `ConnectionStrings:DefaultConnection`, mediante User Secrets en Development o `ConnectionStrings__DefaultConnection` en el entorno. Solo se versiona el identificador no sensible del almacén; no se han guardado credenciales reales. User Secrets no cifra los datos y se limita al desarrollo. El contexto comprueba que hay una cadena al resolverse; el registro no abre conexiones ni crea tablas; los GET lo solicitan ahora para consultar (decisión 014). No se llama a `EnsureCreated` ni `Migrate`; POST y PUT utilizan `SaveChangesAsync` desde las decisiones 015 y 016 respectivamente. La migración inicial está aplicada en `helpdesk_db`, verificada al cierre (decisión 013). Instalación/configuración local y etapas pendientes documentadas en `POSTGRESQL.md`.

### 013 — Primera migración InitialCreate

Estado: generada; aplicada posteriormente por el desarrollador y confirmada mediante consulta del historial al cierre de sesión.

Decisión: alinear la lectura de configuración con `ConnectionStrings:DefaultConnection` en User Secrets y fijar `dotnet-ef` 10.0.12 en el manifiesto local `dotnet-tools.json`. Generar `InitialCreate` mediante el contexto registrado en DI, con entorno Development, sin fábrica adicional.

Motivo: versionar el esquema inicial y permitir reproducir las herramientas, manteniendo secretos fuera del código.

Consecuencia: `Migrations` contiene la creación de `Tickets`, metadatos del modelo objetivo y la instantánea usada para futuras diferencias. `Up` define las cuatro columnas y su clave identity; `Down` describe la reversión. La generación no aplicó SQL ni modificó datos. Después el desarrollador aplicó `InitialCreate`; la revisión de cierre confirmó su registro en `__EFMigrationsHistory` de `helpdesk_db`. No se reaplicó ni revirtió la migración. Los GET, POST y PUT ya utilizan esa tabla; DELETE sigue en memoria.

### 014 — GET asíncronos con EF Core

Estado: implementada; POST y PUT migrados posteriormente (decisiones 015 y 016), DELETE pendiente.

Decisión: inyectar `HelpDeskDbContext` en las dos Minimal APIs GET. Obtener el listado con `ToListAsync` y buscar por ID con `FirstOrDefaultAsync`, usando `async`/`await` y manteniendo HTTP 200 o 404.

Motivo: aprender consultas asíncronas y DI sobre PostgreSQL de forma incremental.

Consecuencia inicial: GET consulta la tabla persistida y deja de leer los ejemplos en memoria. En esta etapa POST, PUT y DELETE conservaban su lista; la decisión 015 migra posteriormente POST. No se generan migraciones ni se modifica el modelo. Las pruebas reales confirmaron 200 con tabla vacía y 404 por ID inexistente; el caso de ID existente queda pendiente por falta de filas.

## Comprobaciones y pendientes históricos al cierre del 8 de octubre de 2026

Build correcto sin errores ni advertencias. GET del listado devolvió 200 con `[]`; GET por ID inexistente, 404 sin cuerpo. No se verificó la rama 200 por ID porque la tabla está vacía. La revisión de archivos versionados/no ignorados no detectó credenciales y staging estaba vacío.

La coexistencia de almacenes es temporal: POST devuelve una ubicación de GET, pero el ticket creado en memoria aún no existe en PostgreSQL. PUT y DELETE tampoco afectan la tabla. Pendiente migrar esas escrituras con operaciones asíncronas y `SaveChangesAsync` por tareas autorizadas, y eliminar la lista al completar esa transición. El cálculo actual `Max + 1` falla con lista vacía y puede reutilizar IDs eliminados; la generación identity está configurada en PostgreSQL pero POST todavía no la utiliza. La lista tampoco está sincronizada para concurrencia. Tests automatizados y futuras funcionalidades siguen pendientes.

### 015 — POST asíncrono con EF Core

Estado: implementada el 13 de octubre de 2026; sustituye la persistencia en memoria de la decisión 009.

Decisión: mantener POST en `Program.cs`, con `CreateTicketDto`, `ValidateTicket` e inyección de `HelpDeskDbContext`. Crear `Ticket` con Title, Description y fecha UTC sin asignar Id; registrar con `dbContext.Tickets.Add(ticket)` y guardar con `await dbContext.SaveChangesAsync()` antes de responder con `Results.Created`.

Motivo: aprender seguimiento de entidades, guardado asíncrono y generación de claves en PostgreSQL sin añadir capas.

Consecuencia: `Add` marca la entidad como Added; `SaveChangesAsync` ejecuta el INSERT y actualiza el ID del objeto con el generado por la columna identity existente. La respuesta conserva HTTP 201, el ticket y Location con su ID; los datos inválidos siguen devolviendo 400 antes de registrar o guardar. POST deja de depender de la lista y de `Max + 1`. El esquema no cambia y no se generan migraciones. En esta etapa PUT y DELETE conservaban la lista temporal; la decisión 016 migra posteriormente PUT. DELETE continúa pendiente.

Validación: build sin errores ni advertencias; nueve POST inválidos con 400 sin cambios; POST válido con 201 e ID 1 generado; ambos GET recuperan el ticket antes y después de reiniciar. Se dejó un único ticket de prueba en la tabla inicialmente vacía, sin eliminar datos. PostgreSQL conserva la fecha con precisión de microsegundos. `dotnet test` terminó con código 0, pero no hay proyectos de tests automatizados. Las comprobaciones HTTP requirieron autorización fuera del sandbox por el bloqueo de sockets.

### 016 — PUT asíncrono y seguimiento de cambios con EF Core

Estado: implementada el 13 de octubre de 2026; sustituye la persistencia en memoria de la decisión 011.

Decisión: conservar `UpdateTicketDto` e inyectar `HelpDeskDbContext` en PUT. Buscar por ID mediante `FirstOrDefaultAsync`, devolver 404 si no existe y validar con `ValidateTicket` antes de modificar. Cambiar únicamente Title y Description, guardar con `await dbContext.SaveChangesAsync()` y devolver 200 con el ticket actualizado.

Motivo: aprender cómo el contexto sigue una entidad consultada, detecta sus cambios y los persiste sin llamar a `Update` ni añadir servicios o repositorios.

Consecuencia: la consulta usa el seguimiento predeterminado. Al guardar, EF Core compara los valores originales con los actuales y ejecuta la actualización necesaria. Id y CreatedAt permanecen intactos; las entradas inválidas devuelven 400 sin modificar la entidad. El esquema no cambia y no se generan migraciones. GET y POST mantienen su implementación; DELETE conserva la lista temporal y es la única operación pendiente de migración.

Validación: build correcto sin errores ni advertencias; `dotnet test` con código 0, sin proyectos de tests. PUT válido devolvió 200; GET por ID y listado confirmaron los textos guardados con ID y fecha originales. Repetir PUT mantuvo el mismo resultado. Nueve entradas inválidas devolvieron 400 sin cambios y un ID inexistente devolvió 404 sin cuerpo, incluso con entrada inválida. Se creó y actualizó un ticket de prueba (ID 5), conservando los cuatro tickets previos. API detenida tras las pruebas HTTP autorizadas fuera del sandbox por el bloqueo de sockets. Sin commit ni push.

### 017 — Estado de tickets mediante enum y conversión a texto

Estado: implementada el 20 de octubre de 2026; migración aplicada posteriormente por el desarrollador, con seis tickets verificados en Open. La generación original no aplicó la migración.

Decisión: definir `TicketStatus` en Models con `Open`, `InProgress`, `Resolved` y `Closed`. Añadir `Ticket.Status = TicketStatus.Open`. Configurar `HasConversion<string>()` y `HasDefaultValue(TicketStatus.Open)` en el contexto. Generar `20261020092721_AddTicketStatus` sin modificar endpoints ni DTOs.

Motivo: aprender enums, conversores y evolución del esquema conservando tickets existentes, con estados legibles en PostgreSQL.

Consecuencia: Up añade exclusivamente `Status` como `text NOT NULL DEFAULT 'Open'`. Al aplicarse, las filas existentes recibirán `Open` sin recrear la tabla ni borrar registros; el inicializador cubre objetos nuevos y el default cubre inserciones que omitan la columna. Down elimina únicamente Status, perdiendo sus valores al revertir. Designer y snapshot reflejan el nuevo modelo. Renombrar estados en el futuro requerirá considerar los textos persistidos. No hay reglas de transición todavía. La conversión no cambia la serialización JSON: las respuestas con Ticket incorporarán status numérico con la configuración actual. El CRUD actualizado requiere aplicar previamente la migración; no se ha ejecutado database update ni SQL sobre la base.

Validación: build correcto (0 errores, 0 advertencias); dotnet test con código 0, sin proyectos de tests. Revisados migración, metadatos y SQL generado tras compilar. No se han repetido pruebas HTTP ni comprobado la migración aplicada sobre datos reales.

La revisión local también confirma DELETE persistido sin lista temporal; las cinco pruebas HTTP principales superadas fueron comunicadas por el desarrollador. Las referencias a DELETE pendiente en decisiones y cierres anteriores describen etapas históricas.

### 018 — Actualización parcial del estado mediante PATCH

Estado: implementada el 20 de octubre de 2026.

Decisión: crear `UpdateTicketStatusDto` con `string? Status` y registrar `PATCH /api/tickets/{id}/status`. Inyectar HelpDeskDbContext, consultar por ID y devolver 404 si no existe. Validar los nombres exactos de TicketStatus con Enum.IsDefined y convertir mediante Enum.Parse. Asignar únicamente Status, guardar con SaveChangesAsync y devolver 200 con Ticket.

Motivo: aprender actualización parcial, deserialización de DTOs y seguimiento de cambios, evitando que la entrada modifique otras propiedades.

Consecuencia: solo se aceptan Open, InProgress, Resolved y Closed con esa capitalización. Cadenas numéricas, combinaciones, textos desconocidos, null y campos ausentes devuelven 400. Un número JSON no se deserializa como string y produce 400 antes del handler; para DTOs deserializados la búsqueda precede a la validación. EF sigue la entidad consultada y persiste solo el estado modificado, usando el conversor a texto existente. Las respuestas conservan la serialización numérica del enum. No hay reglas de transición, cambios de esquema, nuevas migraciones ni capas. Los demás handlers permanecen intactos.

Validación: build con 0 errores y 0 advertencias; dotnet test con código 0, sin proyectos de tests. Pruebas HTTP reales: cuatro estados con 200 y GET posterior; ocho entradas inválidas con 400 y sin cambios; ID inexistente con 404. Conservadas las otras propiedades incluso enviando campos adicionales. Restaurado el estado original y comparados los seis tickets con el listado inicial. Sockets bloqueados en sandbox: pruebas completadas fuera de él con autorización y servidor detenido. No se repitieron POST, PUT ni DELETE. Sin commit ni push.

### 019 — Enums como texto en JSON

Estado: implementada el 20 de octubre de 2026.

Decisión: registrar `JsonStringEnumConverter` en las opciones HTTP JSON de las Minimal APIs mediante `builder.Services.ConfigureHttpJsonOptions`, antes de construir la aplicación.

Motivo: devolver estados legibles como `"Resolved"` en las respuestas, configurándolo una sola vez para todos los endpoints.

Consecuencia: la representación JSON es independiente del valor subyacente del enum C# y del conversor de EF Core para PostgreSQL. La configuración afecta a la serialización y deserialización de propiedades enum; el DTO de PATCH sigue usando string nullable, por lo que sus validaciones explícitas y el rechazo de números JSON permanecen intactos. No se cambian handlers, esquema, migraciones, dependencias ni capas.

Validación: build con 0 errores y 0 advertencias; dotnet test código 0 sin proyectos de tests. PATCH con los cuatro estados y GET posterior confirmaron nombres de texto. Ocho entradas inválidas, incluidas Inventado, número, null y ausente, devolvieron 400 sin cambios. ID inexistente: 404. Restaurado el estado original y comparados los seis tickets con el listado inicial. API de pruebas detenida; sin commit ni push.

### 020 — Respuestas breves para errores de enlace del cuerpo JSON

Estado: implementada el 20 de octubre de 2026.

Decisión: configurar RouteHandlerOptions.ThrowOnBadRequest=false y añadir UseStatusCodePages antes de los endpoints. Completar las respuestas 400 sin cuerpo con el JSON fijo `{"error":"El cuerpo JSON de la petición no es válido."}`.

Motivo: los DTOs se deserializan antes de entrar al handler; los números incompatibles con strings o JSON mal formado no llegan a su validación. Evitar que esos errores expongan detalles del servidor en Development mediante los mecanismos integrados de Minimal APIs.

Consecuencia: no hay captura general de excepciones. El framework produce 400 por errores de enlace y el middleware añade el mensaje; también cubre otros 400 vacíos de enlace, como parámetros de ruta incompatibles. Las respuestas de validación que ya tienen cuerpo se conservan. No se cambian otros códigos como 404 o 415, ni se convierten fallos de negocio o de PostgreSQL en 400. Development y los logs internos permanecen disponibles. Sin cambios en handlers, persistencia, esquema, migraciones o dependencias.

Validación: build con 0 errores y 0 advertencias; dotnet test código 0, sin proyectos de tests. HTTP en Development: PATCH numérico, mal formado, array, null y vacío, y POST/PUT incompatibles devolvieron exactamente el JSON genérico con 400. Inventado y demás validaciones conservaron su mensaje. Resolved devolvió 200 y GET confirmó texto. Restaurado el estado original y comparados los seis tickets por ID; 404 y health intactos. API detenida, sin commit ni push.

### 021 — Reglas explícitas de transición de estados

Estado: implementada el 20 de octubre de 2026; evoluciona la decisión 018, que inicialmente permitía cualquier cambio entre estados válidos.

Decisión: separar la tabla de transiciones en `Models/TicketStatusTransitions.cs`, clase estática con IsAllowed(currentStatus, requestedStatus), sin HTTP, EF Core ni servicios. Su switch permite Open → InProgress; InProgress → Resolved u Open; Resolved → Closed, InProgress u Open; Closed → Open. Otros cambios devuelven false. El endpoint resuelve por separado la igualdad como operación idempotente.

Motivo: expresar una máquina de estados sencilla y mantener las reglas de negocio independientes del transporte y la persistencia, sin introducir capas ni dependencias.

Consecuencia: PATCH conserva su DTO y validaciones 400/404. Si el estado coincide devuelve 200 con el ticket sin asignar ni guardar; si la transición no está permitida devuelve 409 con error, currentStatus y requestedStatus. Solo las transiciones permitidas modifican Status y llaman a SaveChangesAsync. Las respuestas conservan enums como texto y los errores JSON breves. No hay cambios de esquema ni migraciones. Los otros endpoints mantienen sus handlers. No se incorpora control de concurrencia entre peticiones simultáneas en esta etapa; las pruebas son secuenciales.

Validación: build con 0 errores y 0 advertencias; dotnet test código 0, sin proyectos de tests. HTTP real verificó las 16 combinaciones, los errores 400 y 404, persistencia mediante GET y conservación de las demás propiedades. Se restauró el estado original siguiendo las reglas y se compararon los seis tickets por ID. API detenida tras pruebas fuera del sandbox autorizadas; sin commit ni push.

### 022 — Primer proyecto de pruebas unitarias xUnit

Estado: implementada el 20 de octubre de 2026; inicia las pruebas automatizadas previstas en la decisión 005.

Decisión: añadir HelpDesk.Tests (net10.0) a la solución con ProjectReference a HelpDesk.Api. Usar xUnit 2.9.3, Microsoft.NET.Test.Sdk 17.14.1 y xunit.runner.visualstudio 3.1.4, sin colector de cobertura, mocking ni infraestructura adicional. TicketStatusTransitionsTests llama directamente a la función pública IsAllowed mediante tres Theory con InlineData y Assert.True/False.

Motivo: verificar las reglas puras de negocio de forma rápida y aislada, sin servidor HTTP ni PostgreSQL.

Consecuencia: 16 casos cubren siete transiciones permitidas, cinco prohibidas y cuatro igualdades. IsAllowed devuelve false para estados iguales; la idempotencia HTTP pertenece al endpoint y no se prueba aquí. Referenciar la API permite compilar contra sus tipos públicos y no ejecuta Program. No se modifican reglas ni visibilidad de producción. Las pruebas de integración siguen pendientes. Las referencias anteriores a ausencia de tests describen etapas históricas.

Validación: build código 0, 0 errores y 1 advertencia MSB3277 por EF Core Relational transitivo 10.0.4/10.0.12; se registra para revisión específica sin alterar persistencia en esta tarea. dotnet test: 16 ejecutadas, 16 superadas, 0 fallidas, 0 omitidas. SDK 10.0.113. Ambos comandos completados fuera del sandbox con autorización por restricciones del entorno. Diff verificado; sin API arrancada ni acceso a PostgreSQL. Sin commit ni push.

### 023 — Referencia explícita a EF Core Relational

Estado: implementada el 20 de octubre de 2026; resuelve la advertencia registrada en la decisión 022.

Decisión: añadir Microsoft.EntityFrameworkCore.Relational 10.0.12 como dependencia directa de HelpDesk.Api, manteniendo EF Core y Design 10.0.12 y Npgsql.EntityFrameworkCore.PostgreSQL 10.0.3.

Motivo: Design aporta Relational 10.0.12 solo al grafo de la API por PrivateAssets=all. En Tests, Npgsql resolvía la versión mínima 10.0.4 de su rango [10.0.4, 11.0.0), provocando MSB3277 al referenciar la API compilada contra 10.0.12. La referencia explícita de ejecución propaga la versión correcta a los consumidores de la API.

Consecuencia: ambos proyectos resuelven Relational 10.0.12, compatible con el rango de Npgsql y net10.0. No se añaden referencias EF en Tests, no se actualizan otros paquetes y no se suprimen advertencias. Sin cambios de negocio, endpoints, tests o migraciones.

Validación: restore y build correctos sin advertencias ni errores; test ejecutó 16 casos, 16 superados, 0 fallidos y 0 omitidos, sin advertencias. Grafo verificado con dotnet nuget why; diff correcto. Comandos fuera del sandbox con autorización por restricciones de MSBuild. Sin uso de PostgreSQL, commit ni push.

### 024 — Primera prueba HTTP con WebApplicationFactory

Estado: implementada el 20 de octubre de 2026; amplía la decisión 022 con integración HTTP sin base de datos.

Decisión: añadir Microsoft.AspNetCore.Mvc.Testing 10.0.12 en Tests y exponer Program mediante una declaración public partial al final del archivo de arranque. HealthEndpointTests crea una fábrica local por prueba, configura el entorno Testing y envía GET /api/health mediante el HttpClient de TestServer.

Motivo: comprobar conjuntamente arranque, enrutamiento y serialización de la API sin ejecutar manualmente Kestrel ni depender de infraestructura externa.

Consecuencia: la prueba verifica el contrato existente: 200, application/json y objeto con únicamente status=ok. TestServer ejecuta el pipeline en memoria, sin puerto HTTP. Health no resuelve HelpDeskDbContext; el registro diferido de sus opciones no configura ni conecta PostgreSQL en esta prueba, por lo que no se necesita sustituirlo. Las pruebas CRUD y cualquier configuración de base de datos de pruebas siguen pendientes. No se modifican handlers, migraciones ni reglas. Las 16 pruebas unitarias se conservan.

Validación: restore y build correctos con 0 errores y 0 advertencias; test con 17 superadas, 0 fallidas y 0 omitidas, sin advertencias. Comandos fuera del sandbox con autorización por restricciones de NuGet/MSBuild. Diff correcto; sin conexiones ni operaciones con PostgreSQL, commit o push.

### 025 — Integración PostgreSQL aislada y activación por filtro

Estado: infraestructura y tres pruebas implementadas y compiladas; validación sobre PostgreSQL pendiente de configuración manual.

Decisión: implementar en HelpDesk.Tests/Integration una fábrica específica, fixture xUnit y validador de conexión. Exigir HELPDESK_TEST_CONNECTION_STRING sin fallback, base exacta helpdesk_test_db, usuario exclusivo helpdesk_test_user, contraseña explícita y host local. Rechazar opciones fuera de una lista cerrada antes de conectar. Comprobar mediante SELECT la base y usuario efectivos y que el rol no tenga SUPERUSER, CREATEDB o CREATEROLE antes de MigrateAsync. Mantener abierta esa conexión de verificación durante la preparación. Base/rol se crean manualmente; no se usan conexiones administrativas ni EnsureCreated/EnsureDeleted.

Motivo: probar con el motor y migraciones reales sin escribir en helpdesk_db, separando credenciales y evitando depender de secretos de desarrollo. El rol debe carecer también de permisos de escritura sobre desarrollo y de membresías privilegiadas; preparación manual descrita en POSTGRESQL_TESTS.md.

Consecuencia: ConfigureTestServices sustituye HelpDeskDbContext, DbContextOptions y su IDbContextOptionsConfiguration original, exclusivamente en Testing. La fábrica usa TestServer y suprime logs de proveedor; los errores propios no incluyen secretos. Cada instancia de prueba genera un GUID para su título y limpia únicamente sus filas mediante DisposeAsync y DELETE filtrado. No hay resets globales ni reinicio de secuencias. Interrupciones o pérdida de conexión pueden dejar filas; no se garantiza limpieza tras abortar el proceso. No coordina migraciones de procesos distintos. Sin cambios de API, esquema versionado o dependencias.

Ejecución: las pruebas PostgreSQL tienen Trait Category=PostgreSQL. El comando con filtro Category!=PostgreSQL mantiene los tests actuales sin base configurada; solicitar PostgreSQL o ejecutar todo sin filtro falla claramente si falta configuración. No se oculta esa ausencia mediante skip o conexión alternativa.

Validación real: restore/build correctos sin errores ni advertencias. Pruebas sin PostgreSQL: 25 superadas (17 existentes y ocho del validador), 0 fallidas. No existe configuración de pruebas en esta sesión; no se conectó a PostgreSQL ni se ejecutaron los tres casos HTTP PostgreSQL. Quedan pendientes la preparación manual, verificación del destino y ejecución. Diff correcto; sin commit ni push.

### 026 — Validación repetible de la conexión de pruebas

Estado: corregida el 20 de octubre de 2026.

Decisión: permitir Include Error Detail, Persist Security Info y Enlist únicamente con false, además de la lista cerrada original. Mantener la validación tanto en la fixture como en el constructor de TicketApiFactory. Separar errores de sintaxis, claves no admitidas, valores inválidos y restricciones de seguridad sin revelar configuración ni inner exceptions.

Motivo: una prueba reprodujo que Validate añadía esas tres claves y luego rechazaba su propia salida cuando la fábrica la validaba otra vez. No es necesario eliminar controles ni cambiar el flujo de conexión para resolverlo.

Consecuencia: la normalización es repetible; siguen siendo obligatorios helpdesk_test_db, helpdesk_test_user, contraseña explícita y servidor local. Pruebas con NpgsqlConnectionStringBuilder verifican contraseñas ficticias especiales y las opciones inseguras siguen rechazadas. Sin cambios de fixture, fábrica, API, esquema ni paquetes.

Validación: regresión reproducida antes de corregir; después restore/build sin errores ni advertencias y 39 pruebas sin PostgreSQL superadas. Variable real ausente en el proceso del agente: contraseña no inspeccionada y tres pruebas PostgreSQL no ejecutadas. No se asume una causa adicional en la configuración del usuario. Diff correcto; sin commit ni push.

### 027 — Integración de PUT, PATCH y DELETE con aislamiento por prueba

Estado: 17 casos nuevos implementados y compilados, sin ejecución PostgreSQL en esta sesión por configuración ausente.

Decisión: ampliar TicketEndpointsTests reutilizando sin cambios la fixture, fábrica y validador PostgreSQL. Preparar tickets específicos con GUID mediante scopes EF y recargarlos para comparar con la precisión real de PostgreSQL. Verificar cada efecto mediante GET y contexto independiente AsNoTracking. Usar un segundo ticket propio como control al probar DELETE. Mantener los casos en la colección de la clase existente.

Motivo: cubrir persistencia y preservación de propiedades en PUT/PATCH, rechazo de entradas/transiciones y eliminación selectiva, sin modificar contratos ni reglas para adaptar los tests.

Consecuencia: registrar títulos GUID antes de guardar y los IDs propios después permite limpieza limitada a esos registros incluso cuando PUT cambia el título o falla una aserción. El POST previo mantiene la limpieza por su título original si falla antes de leer el ID. No se comparan ni borran conjuntos globales que puedan interferir con otras ejecuciones. No hay nuevas dependencias ni cambios de seguridad, esquema o API. Interrupciones o fallos de conexión pueden impedir la limpieza; no se amplía la garantía a procesos abortados.

Validación: restore/build correctos, 0 errores y 0 advertencias; 39 tests sin PostgreSQL superados. Descubiertos 20 casos PostgreSQL, tres previos más 17 nuevos, mediante listado sin ejecución. Variable ausente en este proceso: no se conecta ni se ejecuta PostgreSQL; verificación funcional pendiente. Diff correcto; sin commit ni push.

### 028 — Prioridad independiente y evolución aditiva del esquema

Estado: implementada el 20 de octubre de 2026; migración generada y revisada, no aplicada en esta sesión.

Decisión: definir TicketPriority con Low, Medium, High y Critical y añadir Ticket.Priority=Medium. Configurar HasConversion<string>(), HasDefaultValue(Medium) y HasSentinel(Medium). Compartir una función pura de validación de nombres exactos entre POST y el nuevo PATCH de prioridad. DTOs mantienen strings para rechazar números JSON durante el enlace y textos numéricos mediante validación explícita.

Motivo: expresar urgencia independientemente de la fase del ticket, conservar compatibilidad de creación y evolucionar el esquema sin perder datos. El sentinel explícito garantiza que Low (valor cero del enum) se trate como valor real de inserción, no como ausencia que active el default Medium.

Consecuencia: POST acepta Priority opcional, con Medium al omitirla; null explícito es inválido. PATCH /api/tickets/{id}/priority busca primero el ticket, devuelve 404 si no existe, 400 por prioridad inválida, y 200 sin asignar ni guardar si coincide. Para un cambio válido asigna solo Priority y guarda con EF. No hay restricciones entre prioridades. PUT conserva Priority y no cambian las reglas de Status. El conversor JSON central devuelve los nombres de ambos enums.

Migración 20261020105220_AddTicketPriority: Up solo añade Priority text NOT NULL DEFAULT 'Medium' en Tickets. Al aplicarse, las filas anteriores reciben Medium sin borrar ni recrear la tabla; Down solo elimina la columna y pierde sus valores. Snapshot y Designer actualizados. No se aplica sobre desarrollo automáticamente. El esquema anterior debe migrarse tras revisión antes de usar el modelo actualizado.

Pruebas: 15 casos nuevos sin base para nombres válidos/invalidos, defaults y metadatos EF; 29 casos PostgreSQL de POST/PATCH, JSON, idempotencia, 404 y conservación de campos. Se agrupan en otro archivo de la misma clase parcial de integración, reutilizando fixture, validación y limpieza por GUID/ID. Las comparaciones previas también incluyen Priority. No hay nuevas dependencias ni cambios de seguridad.

Validación real: restore/build sin errores ni advertencias; 54 pruebas sin PostgreSQL superadas, 0 fallidas. Descubiertos 49 casos PostgreSQL sin ejecutarlos por variable ausente. El desarrollador comunica que los 59 casos previos pasaron antes de esta etapa. SQL aditivo revisado sin ejecutar; migración y pruebas de persistencia pendientes de aplicación/ejecución en entorno seguro. Diff correcto; sin commit ni push.

### 029 — Categorías con enum y migración aditiva

Estado: implementada el 20 de octubre de 2026; migración generada/revisada, aplicación y pruebas PostgreSQL pendientes en esta sesión.

Decisión: TicketCategory define Hardware, Software, Network, Access y Other. Ticket.Category se inicializa en Other y el contexto configura conversión string, default Other y sentinel Other. La función pura TicketCategoryValidation.TryParse valida nombres exactos y se comparte entre POST y PATCH, siguiendo el patrón de prioridades sin añadir capas o paquetes.

Motivo: clasificar el tipo de incidencia independientemente de estado y prioridad, preservar clientes que omiten categoría y conservar los tickets previos al evolucionar el esquema. El sentinel evita confundir Hardware (valor cero) con ausencia de valor al insertar.

Consecuencia: CreateTicketDto acepta Category como texto opcional inicializado en Other; null explícito se rechaza. PATCH recibe UpdateTicketCategoryDto, busca primero por ID, devuelve 404 si no existe, valida con 400 y devuelve 200 sin escritura si coincide. Solo Category cambia y se guarda cuando corresponde; no hay transiciones entre categorías. El conversor JSON existente conserva nombres de enums. Status, Priority, textos y fecha no se alteran por este PATCH.

Migración 20261020110201_AddTicketCategory: Up solo añade Category text NOT NULL DEFAULT 'Other' a Tickets, asignando Other a los registros anteriores al aplicarse. No hay eliminación/recreación de tabla ni cambios a migraciones previas. Down elimina solo la columna y pierde sus valores. Snapshot y Designer actualizados. No se aplica automáticamente en desarrollo; la API actualizada necesita el esquema migrado tras revisión.

Validación: restore/build sin errores ni advertencias; 70 casos sin PostgreSQL superados (16 nuevos). Descubiertos 81 PostgreSQL (32 nuevos) con --list-tests sin ejecución, por variable de pruebas ausente. Pruebas preparadas de POST, PATCH, JSON, idempotencia, GET y preservación de propiedades con la infraestructura y limpieza existentes. SQL revisado sin ejecutar. No se accede a helpdesk_db; diff correcto, sin commit ni push.

### 030 — Listado filtrado y paginado mediante IQueryable

Estado: implementada el 21 de octubre de 2026; verificación PostgreSQL pendiente por configuración ausente.

Decisión: mantener el endpoint en Program.cs y definir TicketPageDto como contrato de salida. Validar parámetros conocidos y duplicados antes de ejecutar SQL. Aceptar enums con nombres exactos, page positivo y pageSize entre 1 y 100; calcular offset en long y rechazar valores superiores a int.MaxValue para usar Skip de forma segura. No se cambia el esquema ni se crean migraciones.

Motivo: componer consultas LINQ diferidas para que PostgreSQL filtre y limite las filas transferidas, sin materializar el conjunto completo. AsNoTracking evita seguimiento innecesario en el listado.

Consecuencias: filtros combinables, búsqueda literal mediante ILIKE con escape de comodines y parámetros EF; CountAsync previo a OrderByDescending(CreatedAt), ThenByDescending(Id), Skip y Take. TotalPages usa aritmética long y vale cero sin resultados. TicketPageDto conserva tickets completos. Se rompe únicamente el contrato del listado anterior en array; los demás endpoints y reglas permanecen intactos. Conteo y página son dos consultas sin transacción de snapshot; escrituras concurrentes pueden cambiar totales o desplazar filas entre peticiones. La ordenación estable resuelve empates en datos sin cambios.

Pruebas HTTP en TicketEndpointsTests.List.cs, en la misma clase parcial, fixture y limpieza por IDs/títulos propios. No se cambian las protecciones de helpdesk_test_db ni las migraciones existentes.

### 031 — Usuarios independientes y correo canónico único

Estado: implementada el 21 de octubre de 2026; AddUsers generada/revisada sin aplicar. Pruebas PostgreSQL pendientes por configuración ausente.

Decisión: User contiene Id identity by default, Name requerido varchar(100), Email requerido varchar(254), Role convertido a texto con default y sentinel User, y CreatedAt timestamptz. UserRole define User, Technician y Admin. El objeto inicia CreatedAt con DateTime.UtcNow; Npgsql rechaza fechas no UTC al escribir. DbSet<User> y Fluent API se añaden al contexto existente sin capas, paquetes ni relación con Ticket.

Email se normaliza al asignar con Trim y ToLowerInvariant. Se combina un índice único convencional sobre Email con CHECK Email = lower(btrim(Email)): el motor exige la representación canónica, también para escrituras ajenas a EF. SQL directo con mayúsculas se rechaza, no se transforma. El índice protege ante concurrencia; una comprobación previa de existencia no lo sustituye. Se descarta la extensión citext para evitar un requisito adicional y mantener varchar(254). La política considera insensible a mayúsculas toda la dirección, incluida la parte local; se pierde la grafía original. No valida formato ni equivalencias específicas de proveedores. Futuras consultas por igualdad deben normalizar su parámetro. Revisar el comportamiento de lower y la configuración regional de PostgreSQL si se van a admitir direcciones internacionalizadas: .NET y PostgreSQL tienen reglas de capitalización propias. No se garantiza equivalencia de todas las representaciones Unicode.

IsRequired implica NOT NULL, no validación de strings vacíos o espacios. Esta etapa configura persistencia; la validación de entrada se definirá al crear endpoints. No se añaden restricciones de valores de Role en SQL, siguiendo el patrón de los enums de tickets.

AddUsers.Up crea exclusivamente Users (PK y CHECK incluidos) y IX_Users_Email único. Down elimina únicamente Users; revierte el esquema perdiendo los usuarios que contenga. El SQL generado incluye el registro convencional en __EFMigrationsHistory. No contiene ALTER/DROP/UPDATE/DELETE sobre Tickets ni datos iniciales. Snapshot y Designer incorporan solo User, manteniendo el mapeo de Ticket.

Pruebas sin base inspeccionan metadatos, roles, normalización, defaults y operaciones de migración. Los casos PostgreSQL están en la clase parcial TicketEndpointsTests.Users.cs para compartir la fixture existente sin preparaciones de esquema paralelas. Limpieza por correos GUID exactos e IDs de entidades propias, y limpieza de tickets en finally. Infraestructura y validación de seguridad sin cambios; no se usa helpdesk_db.

### 032 — Endpoints de usuarios con DTOs y control de unicidad concurrente

Nota de evolución: POST/PUT públicos sustituidos por 403 en la decisión 035; se conserva aquí el diseño histórico.

Estado: implementada el 21 de octubre de 2026; verificación HTTP PostgreSQL pendiente en esta sesión por conexión ausente.

Decisión: mantener Minimal APIs en Program.cs con HelpDeskDbContext. CreateUserDto y UpdateUserDto delimitan Name, Email y Role; UserResponseDto delimita Id, Name, Email, Role y CreatedAt. Los GET proyectan DTOs en consultas AsNoTracking; el listado ordena por Id ascendente y devuelve array sin paginación. POST genera fecha UTC y devuelve 201/Location. PUT consulta primero el ID (404 si falta), valida y asigna solo campos editables, conservando Id/CreatedAt.

UserValidation es una función compartida y comprobable sin base. Name obligatorio/no whitespace, longitud original máxima 100, texto conservado. Email se recorta y pasa a minúsculas invariantes antes de comprobar longitud máxima 254 y formato. MailAddress.TryCreate debe devolver la misma dirección, sin display name ni whitespace. Dominio con al menos dos etiquetas ASCII, límites de 63 caracteres, sin guiones extremos; se admite punycode, no dominios Unicode sin convertir. No se comprueba existencia/entrega ni equivalencias por proveedor. Role usa nombres exactos del enum, sin aceptar números; POST inicializa User si se omite y PUT exige Role explícito. Null explícito se rechaza. JSON incorrecto utiliza el tratamiento central ya existente.

Un AnyAsync sobre Email normalizado permite anticipar 409; PUT excluye su propio ID. El índice único existente sigue siendo la garantía ante concurrencia. Se captura únicamente DbUpdateException cuya InnerException sea PostgresException con SqlState=23505 y ConstraintName=IX_Users_Email; devuelve 409 con mensaje fijo, sin datos internos. No se convierten otros errores en conflictos. PUT no escribe nada si falla la validación o la consulta previa; la escritura que falla por unicidad se revierte por PostgreSQL.

Pruebas: unitarias de validación y defaults de DTOs; HTTP PostgreSQL en la misma clase parcial/fixture con correos GUID y limpieza propia. Un SaveChangesInterceptor exclusivo de dos tests sincroniza las solicitudes después de AnyAsync para comprobar las carreras POST/POST y PUT/PUT contra el índice real, con un límite temporal para detectar fallos de sincronización. Se añade a una fábrica derivada de la ya validada sin cambiar destino, logs ni controles de seguridad. Se comprueba persistencia y conservación del usuario que pierde la carrera.

Sin cambios de modelo, contexto, migraciones, paquetes, endpoints/contrato de tickets ni relaciones. Sin autenticación, DELETE de usuarios o contraseñas. Los roles son editables por estos endpoints durante esta etapa; el control de acceso queda para una tarea posterior. El listado completo no tiene límite de tamaño todavía.

### 033 — Relaciones opcionales de creador y técnico asignado

Estado: implementada el 21 de octubre de 2026; AddTicketUserRelations generada/revisada sin aplicar. Verificación PostgreSQL pendiente en esta sesión por conexión ausente.

Decisión: Ticket incorpora CreatedByUserId y AssignedToUserId como int? y navegaciones CreatedByUser/AssignedToUser opcionales. Fluent API configura dos HasOne/WithMany independientes, con índices no únicos y DeleteBehavior.Restrict. No se añaden colecciones inversas a User porque todavía no se utilizan. JsonIgnore en las navegaciones conserva respuestas de tickets basadas en entidad, añadiendo solo los dos IDs públicos, sin objetos de usuario ni ciclos. El sobre paginado no cambia.

Motivo: preservar tickets y clientes anteriores mediante null, representar autoría y responsabilidad independientemente y dejar la integridad de existencia a PostgreSQL. ON DELETE RESTRICT impide borrar un usuario con referencias persistidas sin resolverlas primero; nunca se borran tickets en cascada. No se crea endpoint DELETE de usuarios.

POST de tickets recibe CreatedByUserId opcional y comprueba existencia para cualquier rol. Ausente/null es válido, inexistente devuelve 400. AssignedToUserId no se acepta en creación. PUT de tickets sigue limitado a textos; PATCH de estado/prioridad/categoría no cambia las relaciones. PATCH assignment usa UpdateTicketAssignmentDto con JsonRequired: campo ausente o tipo incorrecto produce 400, null explícito desasigna. Tras buscar el ticket (404), valida usuario y rol Technician/Admin (400), asigna solo el FK y guarda; repetir un destino válido no guarda. No añade restricciones por estado.

POST de tickets y PATCH assignment convierten únicamente 23503 de FK_Tickets_Users_CreatedByUserId o FK_Tickets_Users_AssignedToUserId en 409 con texto fijo, para una eliminación concurrente tras la comprobación previa. No se capturan errores de infraestructura ni otras restricciones como si fueran validación.

PUT de usuarios rechaza Role=User con 409 cuando existen tickets asignados, antes de asignar cualquier campo. Ser creador no impide cambiar el rol; Technician y Admin siguen siendo destinos válidos con asignaciones. Se incorpora esta comprobación por la nueva regla de asignación, manteniendo DTO y demás respuestas.

Límite de la implementación inicial, sustituido por la decisión 034: los chequeos de rol y asignaciones no comparten bloqueo/transacción entre endpoints. Una degradación de rol y asignación concurrentes pueden superar ambos chequeos y persistir User con tickets asignados. FK no valida roles y SQL directo también evita las reglas HTTP. Un test con interceptor pausa la asignación después de validarla, permite el cambio de rol y constata esa limitación; no se presenta como garantía resuelta. Resolverla requeriría una decisión posterior sobre bloqueo común/aislamiento o reglas en base. La asignación concurrente del mismo ticket no tiene token de concurrencia; prevalece la última escritura.

Migración 20261021120235_AddTicketUserRelations: Up solo añade dos integer NULL, índices y FK RESTRICT a Tickets. No altera columnas anteriores, actualiza filas, crea usuarios, borra o reconstruye tablas. Down retira FK/índices/columnas nuevas; pierde relaciones al revertir pero conserva el resto del ticket. SQL incremental desde AddUsers revisado sin ejecutar. La API actualizada necesita aplicar el esquema antes de arrancar; el DDL toma bloqueos de tabla.

Pruebas de modelo, serialización y operaciones de migración sin conexión. Integración en la clase parcial existente con scopes y datos GUID propios, incluido el rechazo SQL de usuarios inexistentes/borrado referenciado, carreras de eliminación y límite concurrente de rol. La limpieza cambia de orden: tickets propios primero, usuarios propios después (finally), respetando las FK. Fixture, fábrica base, validador y destino seguro sin cambios. No se garantiza limpieza si el proceso se interrumpe o la conexión falla.

### 034 — Exclusión entre asignación y cambio de rol en PostgreSQL

Nota de evolución: PUT público deshabilitado por la decisión 035; assignment conserva su transacción y FOR SHARE. El protocolo de PUT se recupera con autorización Admin en la decisión 037.

Estado: solución local revisada el 21 de octubre de 2026; compilada, ejecución PostgreSQL pendiente por conexión de pruebas ausente.

Decisión: transacciones explícitas ReadCommitted en asignación a un usuario y PUT de usuarios. PATCH obtiene FOR SHARE sobre la fila del destino mediante SQL parametrizado y lee su rol en esa misma consulta. PUT obtiene FOR NO KEY UPDATE al leer el usuario; consulta después las asignaciones y conserva 409 si se solicita User con tickets asignados. Ambos mantienen el bloqueo hasta commit o disposición de la transacción. Desasignar solo necesita la escritura atómica habitual de EF Core.

Motivo: los chequeos previos independientes permitían que ambas operaciones validaran antes de persistir y produjeran User con un ticket asignado. Los dos modos de bloqueo son incompatibles, por lo que el segundo solicitante valida después de la confirmación del primero. ReadCommitted permite a la consulta posterior de asignaciones observar el commit que desbloqueó al PUT. FOR KEY SHARE no bastaría: permite actualizaciones del rol.

Consecuencias: orden de bloqueo de filas usuario → escritura del ticket; PUT consulta tickets sin bloquear sus filas. No se serializan asignaciones a tickets distintos del mismo usuario ni operaciones de usuarios independientes. La fila del usuario se bloquea también en PUT que modifica otros campos para evitar conversiones posteriores de bloqueo. No se añaden bloqueos explícitos de tabla, reintentos, triggers, paquetes ni migraciones. Se conservan contratos y errores HTTP. SQL ajeno a estos endpoints no queda sujeto a esta regla de rol.

Pruebas: doce casos concurrentes para ambos órdenes, roles válidos, asignación/reasignación, independencia de usuarios, compatibilidad de asignaciones y borrado restringido. Sincronización con interceptores y TaskCompletionSource; observación de pg_blocking_pids para demostrar espera real, sin Task.Delay. Compiladas y descubiertas, sin ejecución PostgreSQL en esta sesión. Las 120 pruebas sin PostgreSQL sí se ejecutaron y superaron.

### 035 — Credenciales nullable, registro User y retirada de gestión pública

Estado: implementada el 21 de octubre de 2026; migración generada/revisada sin aplicar. PostgreSQL pendiente por conexión de pruebas ausente.

Decisión: User.PasswordHash string? con JsonIgnore y columna text NULL. PasswordHasher<User> V3 del framework compartido, registrado por DI mediante IPasswordHasher<User>, con 210.000 iteraciones PBKDF2-HMAC-SHA512. No hay paquetes nuevos, modelo completo de Identity ni criptografía propia. La política valida 15–128 unidades UTF-16, no whitespace exclusivo ni controles, sin transformar la contraseña. PasswordHash no forma parte de ningún DTO público.

POST /api/auth/register reutiliza UserValidation con rol fijo User, normaliza email y genera hash/fecha/ID en servidor. Su DTO solo acepta Name, Email y Password; campos adicionales no alteran el modelo. Devuelve 201/Location/UserResponseDto, 400 por entrada inválida y 409 por duplicado. La consulta previa y el índice único IX_Users_Email cubren también concurrencia mediante la captura acotada de 23505.

Por ausencia de autorización, POST/PUT /api/users quedan incondicionalmente deshabilitados con 403 antes de resolver el contexto o leer el cuerpo, en todos los entornos. Se retiran los handlers anteriores; no hay clave fija ni bypass de desarrollo/pruebas. GET y tickets conservan sus contratos y bloqueos. Cuando vuelva la edición autorizada de roles deberá conservarse el protocolo de concurrencia 034.

AddUserPasswordHash solo añade una columna nullable sin default/backfill. No modifica Tickets, relaciones ni filas anteriores. Down perdería los hashes al eliminar la columna. Las cuentas anteriores siguen sin credencial: el futuro login debe rechazar hash null/vacío. La primera contraseña requerirá activación con titularidad verificada, token de un uso y caducidad; no se implementa ese procedimiento ahora ni se permite reclamar cuentas repitiendo registro. Detalle y revisión previa en AUTHENTICATION.md.

Pruebas: 17 casos nuevos sin PostgreSQL y 39 PostgreSQL (registro, validación, roles, hash/verificación, privacidad y logs, duplicados concurrentes con barrera, bloqueo de gestión y preservación). Las pruebas de los antiguos handlers públicos se sustituyen por el contrato actual, sin skips ni activación especial en Testing. La prueba de migración aplica el DDL generado sobre tablas temporales privadas con datos anteriores y FK, sin revertir el esquema compartido. Fixture, fábrica base y validador de conexión segura permanecen intactos. Suite actual: 137 sin PostgreSQL ejecutadas/superadas y 217 PostgreSQL solo descubiertas.

## Mantenimiento del registro

Ante un cambio arquitectónico importante, registra la decisión, su estado, motivos y consecuencias. Si reemplaza una decisión previa, conserva el motivo de la evolución y actualiza el estado anterior. Refleja también el avance en `PROGRESS.md`.


### 036 — Login y autenticación JWT sin autorización (etapa 9.2)

Estado: implementada el 23 de octubre de 2026; validación HTTP PostgreSQL pendiente por conexión segura ausente.

Decisión: POST /api/auth/login verifica la contraseña mediante el hasher existente y consulta por correo canónico con AsNoTracking. Devuelve un 401 genérico para cuenta inexistente, hash ausente o contraseña incorrecta. No escribe ni actualiza hashes. LoginDto limita la entrada a email/password y LoginResponseDto limita la salida al token, tipo y duración.

JwtTokenIssuer, registrado mediante DI, emite HS256 con ID, email, rol almacenado, issuer, audience, iat, nbf y exp. TimeProvider permite comprobar fechas sin esperas. JwtSettings y su IValidateOptions validan al arrancar issuer/audience y clave externa Base64 de al menos 32 bytes; se rechazan patrones triviales, sin confundir esa heurística con garantía de entropía. No hay defaults, claves efímeras de arranque ni secretos versionados.

Se añade Microsoft.AspNetCore.Authentication.JwtBearer 10.0.12. El handler estándar valida firma, algoritmo HS256, emisor, audiencia y caducidad con 30 segundos de tolerancia. UseAuthentication prepara el principal sin restringir los endpoints; no se añade autorización por roles ni rutas privadas. POST/PUT de usuarios siguen bloqueados. Un manejador global evita respuestas de excepción con detalles sensibles también en Development; los errores 400 mantienen su contrato.

Motivo: aprender emisión y validación de credenciales Bearer con las opciones y servicios de ASP.NET Core, separando autenticación de autorización y conservando una estructura pequeña.

Consecuencias: configuración JWT obligatoria incluso para health; ningún cambio de esquema ni migración. Los JWT no están cifrados ni se revocan automáticamente ante cambios posteriores de rol/contraseña o futura deshabilitación. No hay refresh tokens, recuperación ni limitación de intentos; la autorización y revocación quedan pendientes. Se mantienen diferencias temporales entre cuenta ausente y hash verificable. Procedimiento Linux Mint sin imprimir secretos y límites en AUTHENTICATION.md.

Las fábricas de pruebas inyectan opciones efímeras solo por ConfigureTestServices; no existe bypass en la aplicación. Las pruebas Bearer verifican el handler real por AuthenticateAsync sin añadir un endpoint público de perfil. Las pruebas HTTP de login reutilizan exclusivamente helpdesk_test_db y la limpieza propia existente. Resultados ejecutados en PROGRESS.md.

### 037 — Políticas de cuenta actual y acceso a recursos (etapa 9.3)

Estado: implementada el 23 de octubre de 2026; ejecución PostgreSQL pendiente por conexión segura ausente. Evoluciona 032/034/035/036: se reactiva la administración de usuarios exclusivamente para Admin con el protocolo de concurrencia existente.

Decisión: AddAuthorization con DefaultPolicy/FallbackPolicy que requieren autenticación y CurrentAccountRequirement; políticas Admin y ChangeStatus añaden los roles permitidos. Todas las rutas llevan metadatos explícitos y solo health/register/login son anónimas. UseAuthorization sigue a UseAuthentication. No hay esquema alternativo ni bypass de Testing.

CurrentAccountHandler scoped exige sub único entero positivo y role único reconocido. Consulta la existencia y rol actual en PostgreSQL y exige coincidencia con el token antes de completar CurrentAccount. La verificación ocurre una vez por petición protegida; no se reutilizan datos entre peticiones. JWT ausente/inválido/caducado produce 401 con challenge Bearer; cuenta ausente o rol cambiado produce 403 sin explicar cuál de esas condiciones falló. Una avería de PostgreSQL falla de forma cerrada con 500 genérico. El handler resuelve DbContext después de comprobar la autenticación para evitar consultas con peticiones anónimas.

TicketAccess centraliza visibilidad por propietario/asignado mediante IQueryable: User solo creados por él, Technician creados por él o asignados a él, Admin todos. Se aplica antes de contar/paginar y en detalle (404 si es invisible). Los históricos con creador NULL quedan para Admin o Technician asignado. POST fija el creador a la cuenta autenticada e ignora el valor enviado por cualquier rol. PUT, DELETE, prioridad, categoría y asignación requieren Admin. Estado requiere Admin o Technician asignado; un ticket propio visible pero no asignado al técnico da 403, invisible da 404.

Estado obtiene FOR UPDATE sobre el ticket dentro de ReadCommitted antes de comprobar el recurso y conserva el bloqueo hasta finalizar, evitando usar una asignación anterior a una reasignación concurrente. Assignment mantiene usuario FOR SHARE antes de guardar el ticket; PUT de usuarios recupera usuario FOR NO KEY UPDATE antes de consultar asignaciones, guardando al final de ReadCommitted. Se conserva el orden usuario → ticket en estas dos operaciones. Las pruebas de ambos órdenes de cambio de rol/asignación y de reasignación/estado observan bloqueos reales mediante pg_blocking_pids, sin temporizadores usados como sincronización.

GET de usuarios requiere Admin; GET por ID permite también el perfil propio y oculta otros con 404. POST/PUT administrativos reutilizan DTOs, validación y captura acotada de unicidad. POST crea sin credencial; PUT conserva hash/ID/fecha y rechaza cambiar a User con asignaciones. No hay bootstrap ni activación de Admin: si no existe una cuenta privilegiada con credencial válida, la administración queda inaccesible hasta una etapa de aprovisionamiento seguro solicitada por separado. No se modifican cuentas existentes para eludir esa limitación.

Motivo: separar autenticación, permisos por rol y acceso a cada recurso, evitando comprobaciones dispersas o confiar solo en roles obsoletos firmados. Se mantiene la estructura sencilla: dos archivos en Authorization, sin nuevas dependencias, capas, modelos ni migraciones.

Consecuencias: las peticiones protegidas consultan PostgreSQL incluso para lecturas. El chequeo de rol no cancela operaciones ya autorizadas que estén en curso, ni es una revocación permanente del JWT: si el rol vuelve a su valor anterior antes de expirar, el token puede volver a autorizarse. No hay revocación por cambio de contraseña, deshabilitación, rate limiting ni prevención de auto degradación del último Admin. Operaciones externas SQL pueden eludir las reglas de rol; se mantienen las limitaciones de última escritura para gestión administrativa concurrente de tickets. Alcance pendiente documentado en AUTHENTICATION.md.

Los tests anteriores de validación, persistencia y filtros utilizan ahora un Admin propio persistido por caso y JWT firmado real. Registro/login siguen anónimos; los tests nuevos verifican User/Technician/Admin y negaciones con las políticas reales, sin ocultar regresiones mediante skip. Fixture/validador de destino exclusivo helpdesk_test_db intactos; solo los helpers HTTP de las pruebas se adaptan. Resultados realmente ejecutados y limitaciones en PROGRESS.md.


### 038 — Primer Admin mediante consola interactiva y bloqueo de Users (etapa 9.4)

Estado: implementada el 23 de octubre de 2026; cierre funcional confirmado por el usuario el 27 de octubre de 2026 con creación real del primer Admin, login y acceso administrativo. La suite completa está confirmada por el usuario: 538 pruebas superadas, 0 fallidas; véase PROGRESS.md. La recuperación puntual mediante una herramienta temporal externa no añade una capacidad permanente ni cambia esta decisión.

Decisión: añadir HelpDesk.AdminBootstrap (net10.0) como consola separada, con referencia a HelpDesk.Api para reutilizar User/UserRole, DbContext y validadores. La API no referencia ni ejecuta la consola; su punto de entrada explícito BootstrapProgram no arranca un host, no carga JWT/User Secrets/appsettings ni llama a Migrate/EnsureCreated. No hay endpoints de bootstrap ni cambios a la autorización existente.

Extraer el registro del hasher a Authentication/PasswordHashing.cs, utilizado por ambos ejecutables: mismos 210.000 ciclos, V3 y PasswordHasher<User>. La CLI acepta exclusivamente una conexión externa dedicada, exige terminal sin redirección, pide email/nombre y contraseña oculta dos veces, y valida como registro. No permite credenciales por argumentos. BootstrapConnection no tiene ToString con campos secretos; filtra opciones de conexión, fija public y desactiva diagnósticos sensibles. Solo muestra host/puerto/base/usuario y operación. El operador escribe la base exacta y CONFIRMAR PRIMER ADMIN antes de conectar/escribir; el servicio comprueba también database/user efectivos.

BootstrapService calcula el hash antes del bloqueo, abre ReadCommitted, toma LOCK TABLE public.Users IN SHARE ROW EXCLUSIVE MODE antes de consultar roles/correo y mantiene el bloqueo hasta commit/rollback. Rechaza cualquier Admin, incluso sin hash, y correo existente; no promueve ni activa cuentas anteriores. Solo inserta un Admin nuevo con hash. El modo es autoconflictivo y excluye escrituras de otros programas: el segundo inicializador espera y lee el Admin confirmado al ejecutar su SELECT posterior. La CLI no establece ninguna restricción global sobre la administración posterior, que puede gestionar otras cuentas según sus permisos. Referencias y procedimiento en AUTHENTICATION.md.

Motivo: resolver el bloqueo del primer administrador sin introducir una vía HTTP privilegiada ni contraseñas predeterminadas. Bloquear Users permite proteger la comprobación global incluso con la tabla vacía y frente a escritores que no usan un advisory lock común, sin migraciones ni estado persistente adicional.

Consecuencias: operación excepcional que requiere acceso PostgreSQL legítimo y permisos para SELECT/INSERT, secuencia y este modo de bloqueo; coordinarla porque el bloqueo afecta temporalmente a escrituras de Users. No mantener interacción humana ni el coste del hash bajo el bloqueo. No hay UPDATE/DELETE de usuarios existentes ni escrituras de Tickets. La condición es ausencia actual de Admin, no un registro permanente de que ya hubo un bootstrap. Pérdida de respuesta durante commit exige verificar el resultado; no hay recuperación de contraseña. No se garantiza borrado de strings de memoria ni protección frente a operadores con control del equipo/base. No hay nuevas dependencias NuGet, capas, modelos ni migraciones.

Pruebas: nueva referencia de Tests a la consola para verificar servicio/entrada y ejecutar el binario con una PTY Linux real (script/stty, sin grabaciones ni secretos en argumentos). Un caso sin PostgreSQL cancela por confirmación incorrecta y comprueba que no se muestra la contraseña. Integración añadida a la clase parcial existente: primera creación/login/JWT/Admin, rechazos, conservación de dos usuarios/seis tickets propios y dos procesos CLI realmente bloqueados a la vez. No se eliminan Admin ajenos para preparar casos: si existen en helpdesk_test_db, se falla con diagnóstico seguro. Se mantiene fixture/validador y limpieza por datos propios. Resultados realmente ejecutados en PROGRESS.md.


### 039 — Frontend Angular independiente y proxy de desarrollo (fase 10.1)

Estado: implementada el 27 de octubre de 2026. Angular 22.2 y TypeScript 6, con configuración estricta explícita, Router y componentes standalone. Proyecto hermano `HelpDesk.Web`, independiente de la solución y los proyectos .NET. Sin SSR ni bibliotecas visuales adicionales.

Decisión: organización por funcionalidad con `layout`, `features/home` y `core/api`; crear otras carpetas solo cuando haya código que las necesite. `HomeIntro` encapsula la presentación y sus estilos; `Home` gestiona el panel y `HealthService` ejecuta la petición HTTP. `provideHttpClient` se registra junto a `provideRouter`. La ruta inicial se carga bajo demanda y las desconocidas redirigen al inicio.

La única integración es GET relativo `/api/health`. Se valida el contrato real `{status: 'ok'}` antes de mostrar éxito, se limita la espera a ocho segundos y se cancela al destruir la página. Signals representan el estado visible; RxJS gestiona la petición. La comprobación no prueba disponibilidad de PostgreSQL ni autentica al usuario. No se consulta ni almacena JWT en esta fase.

Proxy registrado en `angular.json`: `/api/**` hacia `http://localhost:5085`, mientras Angular sirve en localhost:4200. Evita CORS en desarrollo sin modificar el backend. El proxy no forma parte de los archivos estáticos de producción; el despliegue deberá resolver `/api` mediante proxy inverso o una configuración CORS explícita si se usan orígenes separados. No hay secretos en la configuración pública del frontend.

Motivo: conectar incrementalmente la interfaz a la API probada, manteniendo responsabilidades simples y el backend intacto. El layout usa SCSS local y tokens globales, diseño responsive y elementos semánticos con accesibilidad básica.

Consecuencias: frontend y backend se arrancan por separado en desarrollo; `package-lock.json` permite instalaciones reproducibles. Vitest y HttpTestingController validan el cliente sin acceder a la base de datos. Login, guards por rol, interceptores JWT y gestión de tickets quedan para futuras tareas. Estrategia prevista de autenticación: token solo en memoria y autorización efectiva siempre en el servidor; aún no implementada. Resultados de validación en PROGRESS.md.


### 040 — Sesión JWT en memoria y autenticación Angular (fase 10.2)

Estado: implementada el 27 de octubre de 2026. Sin cambios de backend, política JWT, contratos, proxy ni dependencias.

Decisión: `AuthService` centraliza login, registro y sesión en signals. Solo conserva token, identidad y vencimiento en memoria; no usa almacenamiento del navegador ni cookies. La destrucción de la pestaña o la recarga elimina la sesión. El servicio resuelve HttpClient al necesitar una petición; observar el estado de sesión no crea peticiones ni requiere inicializar el cliente HTTP.

Login envía email/password a `/api/auth/login`. Antes de establecer sesión comprueba el contrato Bearer y la estructura de los claims sub/email/role/exp/nbf. Decodificarlos no verifica firma: sirven exclusivamente para presentación y navegación. La API valida firma, emisor, audiencia, vigencia y rol actual en cada acceso protegido. La caducidad del cliente usa el menor de exp y el plazo expiresIn, sin aprovechar la tolerancia posterior del servidor; nbf admite los 30 segundos de tolerancia del backend para pequeños desfases de reloj. Un temporizador y la comprobación antes de usar el token evitan conservar sesiones vencidas tras suspensión de la pestaña.

Registro envía únicamente name/email/password a `/api/auth/register`; la API decide User y devuelve un usuario público, no JWT. La UI vuelve al login sin iniciar sesión automáticamente. Los formularios usan validación reactiva; la longitud de contraseña se mide en unidades UTF-16 como .NET. Solo el correo se normaliza. El servidor mantiene la validación definitiva.

El interceptor funcional añade Bearer exclusivamente a URLs relativas `/api/users` y `/api/tickets`, tras normalizar segmentos y rechazar separadores codificados. Excluye URLs absolutas/externas y health/login/registro. Peticiones autenticadas y credenciales usan redirect:error para evitar reenvíos HTTP de secretos. No hay refresh tokens. HTTP 401 autenticado limpia y redirige; 403 y 409 se comunican de forma distinta sin borrar una sesión válida. Errores visibles son mensajes propios, nunca cuerpos o detalles del proveedor.

Cada sesión tiene una versión en memoria: un 401 de una petición antigua no invalida un login posterior; una respuesta de login anterior a logout o a otro login no restaura acceso. Las páginas cancelan peticiones al destruirse y limpian los controles de contraseña al finalizar. No se promete borrado inmediato de strings de memoria.

Rutas públicas login/registro y ruta privada session con guard funcional. La navegación cambia su etiqueta según User/Technician/Admin y conduce a la misma página de sesión; no hay rutas vacías de tickets o administración. Guard por roles preparado y probado para futuras páginas. Ocultar enlaces y bloquear rutas cliente no es una autorización de seguridad.

Consecuencias: recargar exige login y cada pestaña tiene su propia sesión. Logout es local; no revoca un JWT ya emitido porque el backend no ofrece esa función. Mantener el token en memoria reduce persistencia, pero no protege frente a scripts maliciosos/XSS: se conserva el escape de Angular y no se inserta HTML arbitrario. Fuera del desarrollo local, se requiere HTTPS. Registro manual válido solo contra una base aislada autorizada; los tests automatizados del cliente simulan HTTP y no escriben en PostgreSQL.


### 041 — Listado privado de tickets y consulta en la URL (fase 10.3.1)

Estado: listado y navegación implementados el 27 de octubre de 2026; 162 pruebas Angular superadas y build sin advertencias. Resultados en PROGRESS.md.

Decisión: concentrar tipos, contrato de consulta, servicio y componentes en `features/tickets`. Ruta lazy `/tickets` protegida por el authGuard existente y enlace lateral «Tickets» visible solo con sesión, para los tres roles. Se reutiliza el diseño responsive, la clase active y aria-current de la navegación existente. TicketService usa únicamente GET relativo /api/tickets con los seis parámetros soportados; el interceptor actual añade el JWT. No hay cambios de autenticación, backend o dependencias.

El contrato refleja TicketPageDto y los campos serializados de Ticket. IDs de creador/técnico son number|null, no objetos de usuario. Enums como strings y fechas ISO; presentación en hora local. Se verifica la estructura de la respuesta, sin rellenar datos ausentes con fixtures. Sin consultas auxiliares a usuarios: se muestra el ID del técnico cuando existe.

La URL representa búsqueda, filtros, página y tamaño. Los valores desconocidos/repetidos o numéricos inválidos se normalizan antes de consultar, omitiendo defaults y parámetros no soportados. La búsqueda conserva los caracteres literales (el backend escapa comodines) y aplica 350 ms de debounce; filtros y tamaño actúan inmediatamente y reinician página. La ordenación sigue siendo la fija de la API (CreatedAt e Id descendentes), sin control de ordenación ficticio.

Un flujo de eventos de ruta, formulario y acciones usa switchMap para sustituir tanto peticiones como temporizadores; evita respuestas obsoletas incluso al cambiar un select durante una búsqueda o volver por el historial. takeUntilDestroyed cancela al salir. La URL no almacena el JWT; las consultas son sin caché y tienen timeout de 15 segundos. Los términos de búsqueda sí forman parte del historial/URL, por lo que no deben contener secretos.

TicketAccess del servidor decide visibilidad y conteos: User creados por él, Technician creados o asignados y Admin todos. La UI no solicita otros usuarios ni filtra permisos localmente. Los guards solo orientan navegación. Estados de error seguros y reintento; el interceptor conserva la responsabilidad del 401. Tabla semántica en escritorio y presentación en tarjetas en móvil, con texto además del color para estado/prioridad.

Consecuencias: se reutiliza la sesión en memoria; una recarga exige nuevo login antes de volver a la URL del listado. Puede haber páginas vacías si el total cambia o la URL pide una fuera de rango: se ofrece volver a la primera, sin crear ni modificar registros. Creación, detalle, edición y eliminación quedan fuera del alcance. Validación automatizada aislada de PostgreSQL y verificación manual solo con cuentas existentes.


### 042 — Creación y detalle con contratos existentes (fase 10.3.2)

Estado: implementada el 27 de octubre de 2026. Sin cambios de backend, autenticación, esquema, dependencias ni pruebas anteriores.

Decisión: ampliar TicketService con POST /api/tickets y GET /api/tickets/{id}, reutilizando el contrato y la validación de Ticket del listado. El DTO de entrada Angular contiene solo title/description/priority/category. CreatedByUserId se omite porque el backend lo ignora y deriva el creador de la sesión; estado, fecha, ID y asignación nunca son campos del formulario. User, Technician y Admin pueden crear. Validación reactiva acorde a .NET: título no blanco de hasta 100 unidades UTF-16, descripción no blanca sin máximo añadido, enums reales y textos sin transformación.

Componentes standalone bajo features/tickets/create y detail. Las rutas reutilizan authGuard y el interceptor existentes; la estática /tickets/new precede a /tickets/:id. La tabla sigue siendo de presentación y emite la selección del ID; el listado controla navegación a detalle/nuevo y transporta su contexto mediante los query parameters ya existentes. Así se conservan filtros y página sin almacenar tokens o resultados. Los estilos comunes de página y badges se comparten con SCSS; no se añade una biblioteca visual.

POST pendiente desactiva el formulario. Tras 201 se valida el Ticket y se navega solo a su ID, nunca a una URL de Location recibida del proveedor. La confirmación y el enlace manual quedan visibles si falla la navegación, y un éxito confirmado bloquea otro envío. El ID confirmado se pasa al detalle como estado de navegación efímero para el aviso, sin sustituir el GET autorizado del detalle.

El GET muestra únicamente el Ticket devuelto por la API, con descripción completa escapada, fecha de creación local e IDs nullable de usuarios, sin consultas adicionales para nombres ni fechas inventadas. IDs inválidos se tratan como no disponibles sin petición; las peticiones obsoletas se cancelan al cambiar de ID o abandonar la vista. Inexistente y no visible comparten mensaje 404. El servidor conserva la autorización; los errores nunca reflejan cuerpos del proveedor.

Consecuencias: no hay idempotencia del POST en el backend. Un timeout, desconexión o cancelación del cliente no permite garantizar que la escritura no ocurrió. El cliente no reintenta automáticamente y pide revisar el listado antes de reenviar en esos casos. Cancelar una suscripción HTTP no equivale a rollback del servidor. Las pruebas automatizadas aíslan todo HTTP y no crean filas; el procedimiento manual válido exige un destino autorizado para escritura, preferiblemente aislado. Edición, eliminación y asignación siguen fuera del alcance.


### 043 — Gestión Angular mediante contratos existentes (fase 10.3.3)

Estado: implementada el 3 de noviembre de 2026. Backend, esquema, autenticación y dependencias intactos.

TicketManagement es un componente standalone del detalle, con formularios reactivos y una operación por envío. TicketService limita cada cuerpo al DTO efectivo del PUT o PATCH y valida el Ticket devuelto, incluido su ID; no reintenta escrituras. El detalle incorpora la respuesta confirmada y conserva su contexto de navegación.

La presentación consulta el rol de sesión y la asignación del ticket: Admin gestiona textos, estado, prioridad, categoría y asignación; Technician asignado solo estado; User ninguna edición. El servidor conserva la autorización efectiva y decide ante roles o asignaciones obsoletos. Los estados disponibles reproducen TicketStatusTransitions, incluido repetir el estado actual, sin sustituir la comprobación del servidor.

La asignación usa un ID explícito o null para desasignar, sin peticiones auxiliares ni nombres ficticios. La API permite destinos Technician y Admin. Se reutilizan validadores de texto y enums y estilos de página/formulario responsive. No se incorpora eliminación.

Pendiente bloquea envíos duplicados; errores seguros 400/401/403/404/409 y resultados inciertos exigen recargar el detalle antes de reenviar. El interceptor sigue resolviendo 401. La cancelación al destruir no garantiza rollback. No hay versión/ETag ni protección contra última escritura concurrente porque el backend no la ofrece; cada operación es independiente. Pruebas con HTTP simulado y procedimiento manual en README; resultados en PROGRESS.

### 044 — Consulta de asignaciones propias y panel Technician (fase 10.4)

Estado: implementada; cierre automatizado sin PostgreSQL el 4 de noviembre de 2026. Integración PostgreSQL y revisión visual autenticada pendientes, según PROGRESS.md.

Decisión: ampliar GET /api/tickets con assignedToMe opcional, exclusivamente true/false exactos y no repetidos. Solo Technician puede enviarlo, incluso false. true añade AssignedToUserId == CurrentAccount.Id al IQueryable después de VisibleTo y antes de los filtros, CountAsync y Skip/Take; false u omisión mantiene la visibilidad anterior. No se admite elegir el ID de otro técnico. No cambian DTO, ordenación, autenticación ni permisos de escritura. Contrato completo en README, sección «Filtrar y paginar tickets».

La ruta lazy /my-tickets usa roleGuard('Technician') y los datos de ruta para reutilizar Tickets, sus filtros y paginación. TicketService añade assignedToMe=true solo cuando se solicita explícitamente; /tickets permanece compatible para los tres roles. Enlace lateral solo para Technician. El detalle admite el marcador from=my-tickets una sola vez y para Technician; el retorno conserva únicamente los filtros/página soportados. El marcador orienta navegación y no autoriza recursos.

Los contadores usan forkJoin de tres consultas filtradas por Open/InProgress/Resolved y pageSize=1; muestran totalCount del servidor, sin descargar ni contar todas las filas localmente. Son independientes de los filtros del listado y tienen estado de error/reintento propio. No incluyen Closed. No son una instantánea transaccional: las tres consultas pueden observar cambios distintos. Se recargan al entrar al panel o reintentar el resumen, sin sondeo ni recarga al cambiar filtros. La gestión de estado reutiliza TicketManagement; al volver del detalle el panel vuelve a consultar.

Motivo: separar las asignaciones propias del conjunto de tickets visibles sin duplicar listados ni introducir un endpoint de estadísticas. Se mantiene la estructura sencilla y la autorización efectiva en servidor.

Consecuencias: cuatro peticiones al entrar al panel (tres de resumen y una de listado); no hay consistencia atómica entre contadores y filas. HTTP 401 conserva la limpieza/redirección del interceptor y 403 no destruye una sesión válida. Sin nuevas dependencias, modelos, migraciones ni acceso al directorio de usuarios.

Validación: pruebas de contrato sin persistencia, ocho casos nuevos de integración PostgreSQL escritos pero no ejecutados y pruebas Angular con Router/HTTP simulado. La resolución por DI del contexto requiere configuración aun cuando un caso rechace parámetros antes de ejecutar SQL: el test de contrato aporta una conexión ficticia, no una conexión a desarrollo. Vitest ejecuta archivos en serie mediante runnerConfig y fileParallelism=false tras reproducir timeouts bajo paralelismo y comprobar la misma suite en serie; se conservan aislamiento, aserciones y timeouts predeterminados. No cambia el comportamiento de la aplicación. Resultados y límites en PROGRESS.md.

### 045 — Administración Angular con contratos existentes (fase 10.5)

Estado: implementada y validada automáticamente sin PostgreSQL el 4 de noviembre de 2026. Revisión visual autenticada pendiente. No se modifica backend, autenticación, esquema, dependencias ni permisos.

Decisión: añadir features/admin con Admin standalone, su plantilla/SCSS y UserService. Reutilizar PublicUser/UserRole y etiquetas existentes, validación de correo, validación de textos según espacios .NET, formularios reactivos, AuthService, roleGuard e interceptor. Ruta lazy /admin y enlace solo para Admin. No se introduce una nueva capa ni una biblioteca visual.

UserService valida respuestas desconocidas y proyecta únicamente id/name/email/role/createdAt, rechaza IDs duplicados o respuestas de actualización de otro ID y limita PUT a name/email/role. No almacena el directorio en una caché global. GET /api/users devuelve el conjunto completo, por lo que búsqueda y rol se filtran localmente sin presentar una página como si fuese todo el directorio. Las escrituras no se reintentan y un error exige recargar/revisar antes de volver a editar. La cancelación no garantiza rollback. No existe versionado optimista y se conserva la política de última escritura del servidor.

El resumen consulta los cuatro estados de tickets con pageSize=1, lee totalCount y enlaza a /tickets con el estado correspondiente. No descarga todas las incidencias ni cuenta filas de una página. No es una instantánea transaccional: lecturas independientes pueden observar cambios concurrentes. Resumen y directorio tienen flujos switchMap separados y cancelación al destruir el componente.

Confirmar cualquier cambio de rol antes del PUT. Pasar a User con asignaciones produce 409; la API permite degradar Admin incluso si es el último y la UI lo advierte sin cambiar esa regla. La respuesta confirmada de un cambio del rol propio termina la sesión y redirige al login porque el JWT anterior ya no coincide con el rol actual. Otras escrituras y 403 no fuerzan logout; 401 conserva el tratamiento del interceptor. La API sigue siendo la autoridad para permisos por rol/recurso.

AssignmentPicker, bajo tickets/detail, encapsula la carga del directorio solo cuando Admin elige Asignación. Recibe el FormControl existente y ofrece únicamente Technician/Admin con nombre/correo e ID interno, más null para desasignar. TicketManagement verifica que el directorio esté listo y la selección sea elegible antes de llamar al mismo TicketService.update. Una selección actual ausente se representa sin sobrescribir el control; hay que elegir explícitamente un destino o null. Un fallo de lectura bloquea esta operación, no las otras ediciones. La API vuelve a validar el rol bajo su protocolo de bloqueo existente: el directorio no garantiza elegibilidad futura. No hay campo activo/inactivo ni capacidad para inferir credenciales; no se inventan.

Motivo: hacer operables la administración existente y la selección de responsables sin ampliar contratos ni ofrecer cuentas sin acceso funcional. POST /api/users crea sin credencial y no hay activación segura, por lo que no se expone creación administrativa. Se mantiene registro público y posterior cambio de rol por Admin. No se implementa eliminación de usuarios.

Consecuencias: cinco lecturas iniciales de /admin (directorio y cuatro conteos) y una del directorio por apertura/actualización de Asignación. El contrato no paginado limita la escalabilidad del directorio; una futura paginación o estadísticas atómicas exigirían autorizar cambios de API. No se muestran hashes ni se piden credenciales en este flujo. Pruebas con HTTP simulado, Router/guards/interceptor reales y fixtures exclusivas de tests; comandos, resultados y adaptaciones justificadas de dos tests previos en PROGRESS.md.

### 046 — Último Admin y serialización de PUT de usuarios (fase 10.6.1)

Estado: implementada y validada el 4 de noviembre de 2026. Tras la compilación y suites sin PostgreSQL, se ejecutan los 12 casos nuevos y la suite PostgreSQL completa de 301 casos, todos superados, en Docker exclusivo. Concurrencia real y ausencia de interbloqueos verificadas. Sin cambios de esquema, JWT, dependencias o políticas de acceso.

Decisión: reutilizar `LOCK TABLE public."Users" IN SHARE ROW EXCLUSIVE MODE`, ya empleado por bootstrap, al inicio de la transacción ReadCommitted de cada PUT /api/users/{id}, antes de tomar FOR NO KEY UPDATE sobre el usuario. Rechazar Admin → User/Technician si no existe otro Admin, dentro de esa misma transacción y antes de modificar campos. Devuelve 409 con `error` seguro y `code: "last_admin"`; código aditivo y DTOs de éxito intactos. Las otras validaciones y conflictos permanecen.

Motivo: bloquear solo la fila o contar Admin sin sincronización permite que dos peticiones sobre filas diferentes observen al otro Admin y ambos se degraden. El bloqueo de tabla es autoconflictivo, funciona entre procesos/instancias y excluye escrituras de Users durante la decisión. ReadCommitted obtiene una lectura nueva después de esperar; no se conserva una instantánea anterior al bloqueo. Todos los PUT siguen el mismo orden tabla → fila, incluso si conservan/promueven Admin, evitando una inversión entre filas retenidas y adquisición posterior del bloqueo de tabla. No se añade un mutex en memoria ni un advisory lock que otros escritores puedan ignorar durante la transacción.

La comprobación y el guardado se mantienen bajo el bloqueo hasta commit, o rollback al rechazar/fallar/disponer la transacción. Dos degradaciones de los dos últimos Admin se serializan: una puede confirmar y la otra observa un único Admin y responde 409. La asignación mantiene su protocolo usuario → ticket y FOR SHARE de usuario; el nuevo bloqueo de tabla permite ROW SHARE y conserva la coordinación por fila existente. Bootstrap toma el mismo bloqueo antes de consultar/inserir Admin.

Consecuencias: PUT de usuarios serializados y espera temporal de registro, creación administrativa o rehash al escribir Users. Las lecturas ordinarias no se bloquean; no se mantiene interacción humana dentro de la transacción. Se requieren permisos PostgreSQL para el modo de bloqueo, como en el protocolo de bootstrap; un fallo de adquisición no permite continuar ni guardar. No se cancelan operaciones ya autorizadas ni se cambia la comprobación de rol JWT vigente.

Alcance de la garantía: conservar una fila Admin mediante las rutas de la aplicación. Se cuentan Admin con o sin credencial, sin leer hashes para decidir elegibilidad. No garantiza acceso operativo si las credenciales se pierden; tampoco repara datos previos sin Admin ni impide que SQL externo u otras aplicaciones cambien roles/barren cuentas después de liberar el bloqueo. No existen endpoints de eliminación/desactivación de usuarios; si se incorporan deberán participar en este protocolo.

Angular usa el código conocido para mostrar texto local, conserva sesión y formulario tras 409 y exige actualizar directorio antes de reenviar. Mantiene confirmaciones y logout solo tras cambio exitoso del rol propio. No usa un conteo del directorio para autorizar cambios.

Tests: doce casos nuevos PostgreSQL con JWT/políticas reales y coordinación por interceptores/TaskCompletionSource/pg_blocking_pids, sin sleeps como sincronización. Se adapta la carrera de unicidad de PUT para observar espera real, manteniendo la conservación del perdedor. Ocho nuevos casos Angular con HTTP simulado validan 409 y recuperación sin fugas de mensajes ni pérdida de sesión. Todos ejecutados satisfactoriamente; las suites previas de rol/asignación/estado/bootstrap pasan también en los 301 PostgreSQL del cierre. Procedimiento Docker, verificación de identidad del clúster TCP, rol limitado y limpieza en POSTGRESQL_TESTS.md; resultados en PROGRESS.md. Esta validación no cambia el despliegue ni conecta a desarrollo.

### 047 — Comentarios por ticket, cursor y borrado restrictivo (fase 10.6.2.1)

Estado: implementada y validada sin base y con PostgreSQL aislado el 4 de noviembre de 2026. Esta decisión describe el primer incremento; el historial se incorpora en la decisión 048. Sin nuevas dependencias ni alteraciones JWT.

Decisión: añadir TicketComment y DbSet con clave identity int, TicketId/AuthorUserId obligatorios, AuthorNameSnapshot hasta 100, Content hasta 4000 y fecha UTC timestamp with time zone. FK Restrict hacia Tickets/Users, índices de autor y (TicketId,Id). Dos checks de base verifican no blanco según espacios Unicode de .NET y longitud real UTF-16 (número de code points más caracteres suplementarios); no se confunde longitud PostgreSQL con unidades UTF-16. El servicio HTTP rechaza también NUL, no representable en PostgreSQL text. Migración AddTicketComments solo añade tabla/índices/restricciones y actualiza snapshot; no modifica filas históricas ni crea actividad.

DTO de creación únicamente Content; el servidor usa CurrentAccount.Id, consulta el nombre actual y lo conserva como instantánea, más DateTime.UtcNow. DTO de respuesta id/ticketId/authorUserId/authorName/content/createdAt, sin correo, rol, secretos o navegaciones. Ticket conserva su JSON previo, sin colecciones nuevas serializadas. No hay edición o borrado individual ni endpoint público para escribir historia.

GET/POST bajo /api/tickets/{id}/comments usan la autorización actual y VisibleTo: User creador, Technician creador o asignado y Admin todos. Se permite comentar tickets cerrados. Inexistente e invisible comparten 404 vacío. GET abre ReadCommitted y toma FOR SHARE antes de comprobar acceso y leer la página; POST toma FOR UPDATE antes de comprobar visibilidad e insertar. El bloqueo se conserva hasta materialización/commit o rollback. Esto serializa publicación con publicaciones, reasignaciones y borrados; si perdió visibilidad mientras esperaba, el técnico recibe 404 y no publica. No se intenta revocar a mitad de una petición una autorización JWT ya validada: se conservan sus reglas actuales.

Paginación por ID descendente y beforeId exclusivo, predeterminado 20/máximo 100. Se leen como máximo pageSize+1 filas y se devuelven items/hasMore/nextBeforeId/pageSize. nextBeforeId es el último ID devuelto solo si quedan anteriores; null al finalizar. Índice (TicketId,Id), parámetros positivos no repetidos, sin offset ni totalCount. La secuencia de publicación obtiene el ID después de tomar el bloqueo del ticket; entradas nuevas no desplazan páginas anteriores. Orden por ID, no por un reloj de cliente.

Política aprobada: impedir pérdida de comentarios por borrado físico. DELETE /api/tickets/{id} mantiene Admin y 404/204 previos para tickets sin comentarios, pero abre ReadCommitted con FOR UPDATE y devuelve 409/code=ticket_has_comments si hay dependencias. Restrict impide también borrar directamente la fila referenciada; no hay cascada. Publicación primero → DELETE 409; borrado primero → POST 404. Cuando se incorpore actividad deberá aplicarse la misma política, sin crear esa tabla anticipadamente.

Angular: features/tickets/comments con servicio de contratos comprobados y componente standalone. Se monta en el detalle listo y solicita datos al pulsar Abrir comentarios, evitando descargas implícitas de conversaciones. Listado y formulario conservan estilo, texto escapado, saltos de línea y fechas locales. Cursores/errores independientes, bloqueo de duplicados, cancelación al destruir/cambiar ticket y eliminación de resultados anteriores. El formulario reactivo impide navegación nativa al enviar. Actualizar detalle se desactiva durante POST. Respuesta ilegible/error conserva borrador y exige recarga antes de repetir; no hay reintento automático ni idempotencia adicional y cancelar no garantiza rollback.

Tests con JWT/políticas/EF/PostgreSQL reales para seguridad/persistencia/FK/cursor y seis casos de concurrencia, más validación/migración sin base y Angular con HTTP simulado. La limpieza borra solo comentarios de tickets propios antes de tickets/usuarios, sin cambiar Restrict para facilitar tests. Todas las suites pasan: 280 sin PostgreSQL, 338 PostgreSQL y 367 Angular. Migración aplicada únicamente a Docker exclusivo con identidad TCP verificada; detalles y límites en PROGRESS/POSTGRESQL_TESTS. No hay actividad retroactiva ni cambios de permisos de usuarios/tickets fuera de los comentarios y el borrado protegido aprobados.

### 048 — Historial automático y atomicidad de cambios (fase 10.6.2.2)

Estado: implementada el 4 de noviembre de 2026. Evolución de los patrones de comentarios y asignaciones existentes, sin capas, dependencias, cambios JWT ni permisos nuevos.

Decisión: TicketActivity con ID identity, TicketId/ActorUserId obligatorios, ActorNameSnapshot, Field, OldValue/NewValue, OldAssigneeNameSnapshot/NewAssigneeNameSnapshot y CreatedAt UTC. FK Restrict a Tickets/Users para ticket y actor; los responsables históricos son IDs en texto e instantáneas, sin FK al directorio, por lo que siguen mostrándose aunque el usuario se renombre o deje de existir. Índices ActorUserId y (TicketId,Id). Checks restringen campos, valores de enums/IDs, diferencia entre valores y coherencia de nombres de asignación. La migración AddTicketActivities solo crea la tabla, índices y restricciones; no reconstruye historial anterior ni modifica filas de tickets/comentarios.

Los cuatro PATCH generan una actividad únicamente al cambiar el valor, tras validar acceso, valor y transición. La identidad procede de CurrentAccount y el nombre se obtiene del servidor; el cliente no puede escribir eventos ni elegir fecha. SaveChanges guarda ambas entidades dentro de una transacción explícita ReadCommitted; el commit confirma cambio y actividad juntos. Una excepción o salida sin commit revierte la transacción. El DTO del ticket no cambia ni incorpora colecciones de actividad.

Estado, prioridad y categoría adquieren FOR UPDATE del ticket antes de leer el valor anterior. Assignment observa el responsable sin bloqueo, bloquea anterior y nuevo con FOR SHARE por ID ascendente (eliminando duplicados), después toma FOR UPDATE del ticket y verifica que la observación siga siendo válida. Si cambió, rollback, detach del ticket y reintento completo antes de escribir; tres intentos como máximo, luego 409 recuperable. También desasignar bloquea el responsable anterior. Esto conserva el orden usuario → ticket y nombres confirmados frente a cambios de perfil/rol, sin adquirir después un usuario diferente bajo el bloqueo del ticket. Lecturas ordinarias de nombre del actor no añaden bloqueos de usuario incompatibles con el protocolo de roles. Se mantiene la autorización vigente de cada petición, sin introducir revocación a mitad de operación.

GET /api/tickets/{id}/activities mantiene FOR SHARE del ticket durante VisibleTo y lectura paginada. Un cambio concurrente de asignación se serializa con la lectura: si el lector pierde visibilidad antes de obtener el bloqueo, recibe 404 vacío. Cursor ID descendente exclusivo, beforeId positivo opcional, pageSize 20 por defecto y 100 máximo, comprobación de parámetros repetidos y lectura de size+1. DTO explícito sin correo/rol/credenciales; nextBeforeId null al finalizar. Los escritores obtienen IDs después de bloquear el ticket, de modo que nuevas entradas no desplazan páginas anteriores.

DELETE conserva su FOR UPDATE y comprueba comentarios antes de actividades. Devuelve 409 con ticket_has_comments o ticket_has_activities, respectivamente; sin ambos conserva 204. El bloqueo común serializa borrado y cambio: si cambia primero, el borrado observa la actividad y rechaza; si borra primero, el PATCH obtiene 404 sin insertar actividad. Las FK Restrict mantienen además integridad frente a SQL externo. No se ofrecen rutas para editar ni eliminar actividades.

Angular reutiliza estilos de comentarios en activities/ con servicio de validación del contrato y componente standalone. Carga independiente bajo demanda, estados vacío/error/carga, páginas anteriores, traducción de enums y nombres históricos interpolados como texto. Cambiar ticket/destruir/recargar cancela lecturas anteriores. El detalle incrementa una revisión tras una escritura confirmada, que refresca el historial abierto; errores de esa lectura no afectan al ticket/comentarios. No hay consultas del directorio, sondeo, WebSockets ni almacenamiento persistente.

Validación: pruebas de permisos, snapshots, persistencia/FK/checks, ausencia de eventos ante errores/repeticiones, rollback después de SaveChanges y concurrencia real con pg_blocking_pids. Carreras de cambios iguales/diferentes, cambio/borrado en ambos órdenes, lectura/reasignación y orden usuario anterior → ticket. Se adaptan los probes previos de comentarios/estado al nuevo FOR UPDATE de assignment. Limpieza limitada a actividades de tickets propios antes de comentarios, tickets y usuarios. Resultados y aislamiento Docker en PROGRESS.md y POSTGRESQL_TESTS.md; no se aplica esta migración a la base habitual.

### 049 — Validación de entrada y cuotas por endpoint (fase 10.7.2)

Estado: implementado el 6 de noviembre de 2026. Sin nuevas capas, paquetes .NET,
migraciones ni cambios de contratos de éxito. Se restringen entradas inválidas con
400 y se incorpora 429 para abuso, conforme al alcance solicitado.

Decisión: RequestLimits registra políticas de ventana fija mediante AddRateLimiter;
Program explicita routing → authentication → authorization → rate limiter. Login y
registro particionan por RemoteIpAddress; tickets/comentarios por CurrentAccount.Id.
Sin cola ni limitador global para lecturas. Configuración de duraciones por DI permite
probar recuperación con ventanas cortas conservando los cupos reales. No se interpretan
cabeceras de IP. Las condiciones para proxy/múltiples instancias quedan pendientes de
la topología concreta; no se habilita confianza global en forwarded headers.

Validación compartida existente conserva su ubicación: Program para tickets/login,
UserValidation para nombres/correos y validadores Angular para formularios. Máximos
10.000 descripción, 200 búsqueda y 128 login, medidos UTF-16; rechazo de NUL. PostgreSQL
mantiene text en descripción y varchar/checks existentes en otros campos. Los límites
de aplicación caben en el esquema, pero no añaden restricciones a SQL externo ni
modifican datos previos. No se altera el snapshot EF ni ninguna migración.

Builder pasa a 22.2.5 con Vite 8.3.5 y paquetes framework/compiler al parche coherente
22.2.5, sin major ni overrides. TestServer simula direcciones por cliente solo en la
fábrica PostgreSQL para conservar independencia de casos sin desactivar las cuotas.
Motivos, valores, garantías y limitaciones completas en SECURITY.md; resultados en
PROGRESS.md.

### 050 — Entorno demo explícito y restauración de contenido (fase 10.7.3)

Estado: implementado y validado el 6 de noviembre de 2026 exclusivamente en Docker.
Sin despliegue, migración nueva, cambios de tablas/modelo o capas. HelpDesk.Demo sigue
el precedente de consola operativa independiente de AdminBootstrap y referencia API
para reutilizar DbContext, modelos, hashing y guardias de destino.

Decisión: DemoSettings desactivado por defecto; al activarlo, conexión independiente
obligatoria, base/rol fijos y UUID corroborado por comentario PostgreSQL. DemoStartup
verifica identidad/privilegios, esquema existente y accesos públicos antes de servir.
El modo normal rechaza reutilizar la base/rol demo mediante DefaultConnection.

DemoMiddleware se ejecuta después de autorización y rate limiter; protege IDs 1/2/3,
cierra registro/creación de cuentas solo en demo y coordina escritores con la consola
mediante pg_advisory_xact_lock. Cuenta filas antes de POST tickets/comentarios y PATCH,
con máximos 100/500/1000 y rechazos 409 seguros. No se cambian las transacciones de los
endpoints: la coordinación usa una conexión/transacción separada, mantenida hasta que
termina el endpoint. Las escrituras demo se serializan entre instancias; el modo normal
no adquiere ese candado. Consecuencia: conexión extra y menor concurrencia en demo.
El lock_timeout de cinco segundos evita espera ilimitada al adquirirlo.

HelpDesk.Demo verifica confirmación/base/rol/marca antes de borrar. Inicializa solo
una base vacía con cinco identidades y credenciales externas; restaura actividades,
comentarios y tickets en una transacción, sin tocar cuentas/hashes ni reiniciar sus
identidades. Los IDs de tickets siguen avanzando: una URL vieja no pasa a otro ticket.
Dataset explícitamente ficticio, incluidas 27 actividades sintéticas coherentes con
los ocho tickets; no es reconstrucción de auditoría real ni una nueva ruta de escritura.

GET /api/demo es anónimo y no-store; devuelve enabled=false en modo normal y solo dos
cuentas públicas en demo. Angular lo consulta una vez al inicializar, muestra banner,
selección de cuenta con login normal y cierre visual del registro; no almacena
credenciales persistentes. Credencial Admin solo en inicialización privada, nunca en
configuración del cliente o contrato público. No hay una política de autorización nueva.

Motivo: no mezclar cuentas reales/demo ni añadir columnas, bases por visitante o un
reset público. Limitaciones: visitantes comparten cuenta/cupos/contenido; topes de
filas no sustituyen cuota de disco/vacuum/gateway. Publicación, secretos JWT propios,
proxies confiables y programación privada de restauración siguen siendo operación
futura. Garantías y límites precisos en DEMO.md; pruebas en PROGRESS.md.

### 051 — Contenedor y hosting de producción (fase 10.7.4)

Estado: preparación local implementada; publicación y proveedor pendientes.

Decisión: Docker multi-stage compila Angular con npm ci y publica API Release; copia
browser a wwwroot y usa únicamente ASP.NET runtime con APP_UID en la etapa final.
ProductionHosting mantiene Program pequeño y configura KeyPerFile, hosts explícitos,
proxy por IP exacta (un salto, sin forwarded host), cabeceras y archivos estáticos.
Forwarded headers precede autenticación y rate limiting. /api queda reservado; GET/HEAD
inexistentes responden 404 sin HTML, métodos conocidos conservan 405. SPA pública solo
con index.html presente, fallback para rutas sin extensión, autorización API intacta.

Readiness consulta las cuatro tablas con cancelación de tres segundos y respuesta
503 genérica. Liveness conserva /api/health y añade /api/health/live. Todas las
respuestas tienen no-store; CSP mínima compatible con estilos dinámicos Angular.
HTTPS se termina en proxy confiable, HSTS solo para esquema HTTPS reconocido. No se
introducen paquetes, cambios JWT/roles/esquema, migraciones ni arranque con Migrate.

Migrador privado propietario separado del rol runtime sin DDL. Grants explícitos para
cuatro tablas y secuencias en deploy/runtime-grants.sql; no grants sobre historial EF.
Secretos se montan externamente, nunca durante build. Tags de imágenes son cómodos para
preparación; releases deben fijar digests y registrar arquitectura. Configuración de
proveedor, IPs de proxy, TLS, backups y revisión visual siguen pendientes. Operación y
consecuencias en DEPLOYMENT.md; resultados reales de validación en PROGRESS.md.

### 052 — CI reproducible y ensayo de recuperación (fase 10.7.5)

Estado: implementado y comprobado localmente; ejecución real en GitHub pendiente.

Decisión: workflow CI para PR a main, push a main y dispatch, runner hospedado Ubuntu
24.04, permisos contents:read, checkout sin persistir credenciales y acciones oficiales
fijadas por SHA. Sin cachés compartidas, artifacts, secretos de entorno o despliegue.
SDK 10.0.114 en global.json; Node 24.15.0 y npm 11.12.1 explícitos en CI. Cuatro
lockfiles NuGet y Directory.Build.props permiten restore bloqueado; npm ci conserva
package-lock existente. Dockerfile consume lockfile/props y fija tres bases por digest.
No se cambian referencias csproj, package-lock, esquema, autenticación, roles o contratos.

Scripts Python de biblioteca estándar preparan un PostgreSQL 16 nuevo por invocación,
volumen/red exclusivos y puerto dinámico loopback. Identidad Docker/TCP y roles
verificados antes de delegar migraciones existentes a fixtures con sus guardias.
No aceptan conexiones o contenedores existentes ni usan configuración habitual.
Recuperación CI: pg_dump custom con origen explícito y solo lectura; pg_restore en
segundo clúster nuevo con propietario sin privilegios elevados, sin clean/create,
comparando filas, migraciones y secuencias y constraints validadas. Confirmación
RESTORE-ISOLATED obligatoria; limpieza solo de recursos generados en el proceso.

Motivo: reproducir validaciones sin secretos de operación y comprobar que el backup
es restaurable, sin abrir una vía para sobrescribir bases habituales. La herramienta
de recuperación es un ensayo que elimina su destino, no una promoción de servicio.
Backup puede leer un origen futuro explícitamente autorizado mediante libpq privado;
en esta fase solo se usa PostgreSQL desechable. Dataset demo y recuperación completa
siguen siendo operaciones distintas.

Consecuencias: más tiempo/red al no compartir cachés; actualización manual de pins y
digests. Red bridge exclusiva no aísla código hostil con acceso a Docker: PR solo en
runner hospedado desechable, dumps confiables y ningún acceso privado. Limpieza forzada
puede requerir revisión local de etiquetas UUID. CI no garantiza ejecución byte a byte,
RPO/RTO, validación visual, TLS/proxy real o publicación. Operación en CI_RECOVERY.md.


### 053 — Sistema visual y navegación accesible (fase 10.7.5.2)

Estado: implementado y validado localmente el 7 de noviembre de 2026; revisión visual
completa por rol y autorización de siguientes pantallas pendientes.

Decisión: conservar Angular standalone, componentes existentes y controles nativos.
Tokens CSS en styles.scss para paleta, semántica, tipografía, espaciado y radios;
los estilos compartidos existentes consumen los tokens sin biblioteca visual nueva.
Los estilos específicos de pantallas se migrarán en etapas posteriores: no se considera
completado el rediseño de tickets, Inicio, sesión o administración.

AppLayout organiza navegación por funciones y conserva condiciones de rol y guards.
Lateral de 224 px desde 960 px, cabecera de al menos 56 px y contenido flexible;
por debajo de 960 px, disclosure en flujo normal sin overlay ni trampa de foco.
El botón nativo controla aria-expanded/aria-controls; CSS oculta el lateral cerrado
solo en móvil, retirando sus enlaces del recorrido de teclado. Escape devuelve foco
al botón; seleccionar enlace o completar navegación cierra y enfoca main. La selección
de Incidencias incluye detalle y excluye creación. Mi sesión usa etiqueta estable.
No cambia ninguna ruta, contrato HTTP, política de sesión, permiso ni operación.

Motivo: aumentar coherencia y espacio útil con una base pequeña y comprensible,
preservando formularios reactivos y separación de componentes. Consecuencia: conviven
temporalmente estilos renovados compartidos con composiciones anteriores; las siguientes
etapas requerirán revisión visual específica. El menú no modal mantiene recorrido Tab
normal, sin implementar interacción de menú ARIA de aplicación.

Validación: 427 Angular, build production, build .NET y 316 tests sin PostgreSQL.
Brave real verifica dimensiones/desbordamientos del acceso anónimo a cinco anchuras y
Escape/foco en móvil mediante servidor local temporal con respuestas simuladas.
No equivale a prueba integral autenticada, zoom o lector de pantalla. Detalle de límites
e incidencias en PROGRESS.md. Sin commit, push o publicación.


### 054 — Workspace de incidencias y composición de presentación (fase 10.7.5.3)

Estado: implementado localmente el 7 de noviembre de 2026; aceptación visual pendiente.

Decisión: rediseñar todas las composiciones Angular sobre servicios/contratos existentes.
PageHeader reutiliza título/contexto/acciones mediante inputs y proyección; WorkspaceIcon
contiene trazos SVG originales y decorativos para acompañar etiquetas. No se crea una
biblioteca genérica DataTable ni capas nuevas: TicketTable conserva su contrato y el
directorio Admin utiliza HTML de tabla semántica. Tokens de 10.7.5.2 siguen vigentes.

Listado integra herramientas y tabla en una superficie de trabajo, con columnas adaptadas
y filas móviles. Detalle usa dos columnas para contenido/conversación y propiedades/
gestión, pasando a una columna según espacio disponible. Comentarios/historial conservan
carga explícita, cursores y una sola instancia; gestión conserva operaciones separadas,
controles de revisión y bloqueos de envío. No se cambian llamadas HTTP por reorganizar DOM.
Administración presenta resumen real, directorio y editor/confirmación existentes.
Inicio, autenticación y sesión pasan a accesos/contexto operativo; HomeIntro se elimina.

Motivo: resolver jerarquía y organización, además de los tokens. Inspiración conceptual
en navegación y work items de Azure Boards (https://learn.microsoft.com/en-us/azure/devops/boards/),
sin copiar marcas, recursos o una interfaz exacta. Consecuencia: estilos específicos
reemplazados, vistas móviles propias y pruebas de estructura adaptadas. PageHeader no
contiene lógica de acceso; todos los guards/condiciones y servicios existentes se conservan.

Validación: 427 Angular, build production sin advertencias, build .NET y 316 pruebas
sin PostgreSQL. Brave real con fixtures verifica las vistas de los tres roles y demo;
la API local real solo se comprueba anónimamente (demo desactivada, sin cuentas de
prueba disponibles). Capturas antes/después reales y fixtures permanecen fuera del repo.
Detalle de la matriz, intentos fallidos y límites en PROGRESS.md. No implica aprobación
visual, prueba integral contra DB real ni despliegue. Sin commit ni push.


### 055 — Refinamiento visual medido y continuidad de interacción (fase 10.7.5.4)

Estado: implementado localmente el 7 de noviembre de 2026, pendiente de aprobación visual.

Se mantiene la composición de 10.7.5.3. El refinamiento responde a capturas/medidas reales:
redistribución de tabla, escala de cabeceras, controles táctiles y navegación consistente.
El orden de lectura y foco del detalle sigue el DOM también en tablet, eliminando order:-1.
Las propiedades ya representadas en el encabezado no se duplican; no se oculta información
ni cambia acceso a operaciones. Login/registro retiran contexto decorativo y conservan
formularios/políticas; PageHeader y WorkspaceIcon se reutilizan sin biblioteca nueva.

Las microinteracciones solo modifican color/borde, respetan movimiento reducido y no
reubican controles. Menú de icono conserva botón nativo con nombre accesible dinámico;
error de comentario se asocia al textarea. No cambia la lógica de negocio, servicios,
rutas, autenticación ni contratos de .NET. No se crean capas ni dependencias.

Brave verifica las vistas con fixtures explícitas en cinco anchuras y las rutas anónimas
con Angular/API locales reales. No equivale a comprobar cuentas autenticadas o permisos
contra la base habitual. Tests Angular y .NET sin PostgreSQL, builds y diff ejecutados;
medidas, matriz, archivos e incidencias en PROGRESS.md. Sin commit, push ni despliegue.


### 056 — Preparación Render/Neon con confianza explícita y reintentos de lectura

12 de noviembre de 2026. Se mantiene contenedor único y autenticación Bearer, sin
cookies/CORS nuevos. Production bloquea login/registro con 503 si la configuración de
proxy no permite reconocer HTTPS y una dirección distinta del proxy conocido. Conserva
KnownProxies, un salto y simetría, y exige un peer de transporte confiable capturado
antes de procesar las cabeceras; topología Render pendiente, sin IPs inventadas.
La configuración no certifica por sí sola la identidad del visitante: requiere validación
privada y prueba de cuotas por clientes diferentes. Instrucciones en DEPLOYMENT.md.

DemoStartup reintenta hasta tres verificaciones de solo lectura, con recursos nuevos,
esperas cancelables de 1/2 segundos y clasificación conservadora de fallos de conexión.
DemoTarget conserva mensajes seguros y transmite únicamente una clasificación transitoria
sin excepciones internas sensibles. Guardas y fallos de configuración siguen definitivos.
Angular reintenta solo GET demo ante fallos temporales, no escrituras. Liveness independiente
y readiness de tres segundos conservadas. No se ejecutan cambios de base de datos.

### 057 — Organización de endpoints por área

Estado: implementado en la fase final de refactorización del backend. `Program.cs`
configura servicios, middleware y arranque; `Endpoints/` agrupa el registro y los
handlers de sistema, tickets, usuarios y autenticación mediante métodos de extensión.
Los auxiliares de respuesta y conflicto de usuario se comparten internamente entre
autenticación y usuarios. Se conservan rutas, metadatos, validaciones, transacciones
y orden de bloqueos, sin nuevas capas ni dependencias. Los handlers se han comparado
con el código anterior y las pruebas sin PostgreSQL han pasado; la regresión con
PostgreSQL permanece pendiente por las restricciones de esta fase. Render queda
aplazado indefinidamente, conservando la infraestructura y configuración existentes.

### 058 — Verificación ficticia y contrato explícito de tickets

Estado: implementado. El login usa un hash ficticio reutilizado y configurado como el
hasher de contraseñas nuevas para cuentas ausentes o sin hash; nunca acepta su
resultado. No elimina todas las diferencias temporales. El registro conserva su 409
y el riesgo de enumeración documentado. Los endpoints de tickets devuelven
`TicketResponseDto`, con los mismos campos JSON previos, sin relaciones EF. Las
consultas, autorizaciones, límites, transacciones y bloqueos se conservan; no se
añaden dependencias.

### 059 — Parches y reproducibilidad de herramientas

Estado: implementado. SDK local/CI mínimo 10.0.115 con `latestPatch` en banda
10.0.1xx; la imagen de construcción usa SDK 10.0.404, sin copiar global.json.
Ambos incluyen runtime 10.0.15, que también se fija por digest en la imagen final.
ASP.NET y EF Core usan 10.0.15, dotnet-ef la misma versión y Npgsql EF 10.0.4.
Los cuatro lockfiles se regeneran y validan en modo bloqueado. Las acciones CI se
fijan a SHA verificados; npm 11.12.1 se usa en CI e imagen. Se conservan Angular,
su lockfile, los controles de demo y el usuario no privilegiado. `latestPatch`
mejora la instalación local, pero un build puede usar otro parche disponible; CI
instala una versión concreta y las imágenes se fijan por digest. Render sigue
aplazado indefinidamente.
