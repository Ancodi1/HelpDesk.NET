# Arquitectura — HelpDesk.NET

Esta página describe la organización vigente. Las decisiones y comprobaciones de cada
etapa se conservan en el [registro histórico](history/ARCHITECTURE_HISTORY.md); sus
planes, versiones y estados corresponden a su fecha y no sustituyen esta página.

## Componentes

- `HelpDesk.Web`: Angular standalone, formularios reactivos, servicios HTTP, guards y
  sesión JWT en memoria. El cliente no decide la autorización efectiva.
- `HelpDesk.Api`: ASP.NET Core Minimal APIs; `Program.cs` configura servicios y
  middleware, y `Endpoints/` agrupa sistema, autenticación, usuarios y tickets.
- `HelpDeskDbContext`: EF Core con Npgsql, migraciones explícitas y PostgreSQL.
- `HelpDesk.AdminBootstrap`: CLI interactiva que crea el primer Admin bajo guardas.
- `HelpDesk.Demo`: CLI independiente para un destino demo exclusivo verificado.
- `HelpDesk.Tests` y `scripts/`: pruebas .NET, preparación aislada y ensayo de recuperación.

En desarrollo, Angular usa un proxy hacia la API. La imagen Docker sirve Angular y API
bajo un origen; contiene runtime ASP.NET y se ejecuta sin root. No ejecuta migraciones.
El modo demo está desactivado por defecto y exige base, rol y marca propios.

## Decisiones vigentes

- La API comprueba firma JWT y contrasta cuenta y rol actuales contra PostgreSQL en
  cada petición protegida. La visibilidad se filtra en la consulta por rol y relación.
- Los endpoints de tickets devuelven un DTO explícito. Usuarios, comentarios y actividad
  también utilizan contratos de respuesta delimitados.
- Los cambios de estado, prioridad, categoría y asignación generan actividad en la misma
  transacción. Los bloqueos explícitos coordinan concurrencia y autorización; las lecturas
  de comentarios e historial mantienen el bloqueo de visibilidad durante la consulta.
- La protección del último Admin y el protocolo de asignación conservan su orden de
  bloqueos. Comentarios e historial usan cursores; los tickets usan filtros y paginación.
- El login usa un hash ficticio reutilizado para reducir diferencias de tiempo cuando
  falta una credencial. El registro aún devuelve 409 si el correo existe.
- El SDK local usa `latestPatch` dentro de 10.0.1xx; CI fija 10.0.115. El SDK de la
  imagen es 10.0.404 y el runtime ASP.NET 10.0.15. Los lockfiles y digests se mantienen
  en el repositorio; npm 11.12.1 se usa en CI y en la construcción de imagen.
- La configuración de producción, las guardas demo, Docker y las operaciones de
  recuperación se conservan. Render está aplazado indefinidamente.

Para detalles operativos y límites, consulta [seguridad](SECURITY.md),
[autenticación](AUTHENTICATION.md), [demo](DEMO.md), [producción](DEPLOYMENT.md) y
[CI y recuperación](CI_RECOVERY.md). El histórico conserva el razonamiento detallado de
las decisiones anteriores sin presentar sus validaciones como resultados actuales.
