# Pruebas con PostgreSQL aislado

La última validación local completó **422 pruebas PostgreSQL**, sin fallos ni omisiones,
en un contenedor efímero. Se verificaron identidad Docker/TCP, volumen, red, roles y
credenciales nuevas antes de preparar las bases. Los recursos fueron retirados.
El [registro histórico](history/POSTGRESQL_TESTS_HISTORY.md) conserva resultados de
fases anteriores; sus referencias a archivos temporales ya no son instrucciones vigentes.

Para reproducir el flujo de CI desde la raíz, con Docker y herramientas PostgreSQL
instaladas, lee primero [CI_RECOVERY.md](CI_RECOVERY.md) y ejecuta:

```bash
dotnet build HelpDesk.NET.slnx -c Release
python3 scripts/ci_postgres.py
```

El script crea sus propios contenedores y bases, aplica las migraciones existentes,
ejecuta la suite y hace un ensayo de backup/restauración en otro clúster desechable.
No acepta una conexión existente como destino. No ejecutes las fixtures contra una
base habitual ni una demo pública. Los detalles y restricciones de aislamiento se
explican en la guía de CI; el código de las guardas permanece en `scripts/`.
