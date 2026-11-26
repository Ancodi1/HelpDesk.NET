# Estado y validación — HelpDesk.NET

Actualizado: 27 de noviembre de 2026. Esta página recoge el estado vigente. El
[registro histórico](history/PROGRESS_HISTORY.md) conserva las fases y resultados en
su contexto original; las tareas o limitaciones allí descritas pueden haber evolucionado.

## Estado actual

API .NET 10 y frontend Angular implementados, con JWT, roles, tickets, directorio,
comentarios e historial. Los endpoints del backend están organizados por área y los
tickets se devuelven mediante DTO. Docker, configuración de producción, demo y
recuperación permanecen disponibles como preparación avanzada.

El proyecto no está desplegado públicamente. Render queda aplazado indefinidamente;
el workflow de GitHub Actions requiere una ejecución real sobre el commit final.

## Validación local

- Build .NET Release y Angular production: correctos.
- .NET: 759 pruebas superadas, 0 fallidas y 0 omitidas; 337 sin PostgreSQL y 422 con
  PostgreSQL efímero aislado. Incluyen contratos HTTP, permisos, concurrencia y bloqueos.
- Angular: 431 pruebas superadas en 38 archivos. Python: 7 pruebas de guardas superadas.
- Imagen Docker construida; proceso sin root, liveness 200, readiness 503 sin esquema
  y 200 con esquema en PostgreSQL aislado.
- Brave con API y datos ficticios: User inició sesión, creó y comentó un ticket;
  Technician asignado lo consultó y cambió su estado. Admin editó un usuario, cambió
  su rol a Technician y asignó un ticket desde la interfaz. Las pruebas funcionales
  usaron Development; las sondas de la imagen se verificaron en Production.
- Gitleaks no notificó hallazgos en el análisis local de la fase 3; el resultado no
  garantiza ausencia de secretos.

Los entornos PostgreSQL se crearon con identidad, volumen, red y credenciales
independientes; se verificaron antes de preparar datos y se retiraron después. No se
utilizaron bases habituales ni Neon. No se realizó un despliegue ni una prueba de proxy
real. La sesión en memoria se pierde al recargar y el registro aún permite enumerar
correos existentes mediante 409. NuGet señala xUnit 2 como Legacy.

## Pendiente

- Ejecutar CI sobre el commit final cuando se publiquen los cambios.
- Añadir capturas o vídeo solo cuando existan materiales reales y revisados.
- Decidir por separado si cambiar el contrato de registro y cómo mantener xUnit.
- Si se retoma un despliegue, verificar infraestructura y proxy conforme a
  [DEPLOYMENT.md](DEPLOYMENT.md); no se considera validado actualmente.
