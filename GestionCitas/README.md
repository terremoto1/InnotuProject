# GestionCitas

ASP.NET Core 8 (MVC) + MySQL + Bootstrap 5 (incluido en `wwwroot/lib`, no necesita internet).

## Estructura
- **GestionCitasData**: `Models/`, `Context/` y `Services/` con la lógica de negocio, un servicio por recurso
  (`TramiteService`, `HorarioService`, `CitaService`, `UsuarioService`).
- **GestionCitas**:
  - `Controllers/Api/`: API REST, un controlador por recurso (`TramitesApi`, `HorariosApi`, `CitasApi`). Solo llaman a los servicios.
  - `Controllers/`: páginas MVC (`Home`, `Account`, `Tramites`, `Citas`). No tienen lógica; las pantallas piden los datos a la API.
  - `Views/Shared/`: `_Layout` (cabecera, cuerpo y pie por separado), `_Header` (menú), `_Footer`, `_Alerts` (alertas Bootstrap), `_Modals` (confirmación y avisos).
  - `wwwroot/js/`: `api.js` (todas las URLs), `ui.js` (toasts y modales), `calendario.js`, `citas.js`, `tramites-admin.js`.

## API REST
| Recurso | Endpoints |
|---|---|
| Trámites | `GET /api/tramites` · `GET /api/tramites/{id}` · `POST` · `PUT /{id}` · `DELETE /{id}` (admin salvo los GET) |
| Horarios | `GET /api/horarios/{yyyy-MM-dd}` · `PUT /api/horarios/{fecha}` (admin) · `GET /api/horarios/disponibilidad?year=&month=` |
| Citas | `GET /api/citas/disponibilidad?fecha=&tramiteId=` · `POST /api/citas` · `GET /api/citas/mias` · `GET /api/citas?fecha=` (admin) · `DELETE /api/citas/{id}` |

## Cómo se evitan los solapes
- Cada cita guarda `Hora` y `HoraFin` (hora + duración del trámite). Una hora solo está libre si la cita entera cabe en una franja y no choca con otra.
- Las franjas de un mismo día no pueden solaparse, dejar citas ya reservadas fuera del horario ni modificarse en medio de una reserva concurrente.
- Las operaciones de reserva y cambios de horario bloquean la fila de configuración dentro de una transacción para serializar cambios de agenda.
- El índice único `(Fecha, Hora)` sigue siendo una protección adicional; la detección de solapes también compara los intervalos completos.

## Seguridad y auditoría
- **Cabeceras:** `Content-Security-Policy` (scripts solo propios o con nonce, sin `object`, `form-action` y `frame-ancestors` restringidos), `X-Content-Type-Options`, `Referrer-Policy`, `Permissions-Policy` y HSTS en producción. `Cache-Control: no-store` en `/api` y `/Account`. Si cambias `BASE` en `api.js` a otro dominio, añádelo a `connect-src` en `Program.cs`.
- **Registro de usuarios:** responde igual exista o no el correo, y el login tarda lo mismo con usuarios que existen o no.
- **Correo en reservas:** se valida (formato, longitud, sin nombre visible) en el servidor.
- **Registro de eventos:** tabla `RegistrosEvento` + log de la aplicación. Se ve en Administración → Registro de eventos (`/api/eventos`). Guarda inicios de sesión (correctos y fallidos), altas, citas creadas/canceladas y cambios de horarios y trámites. Contiene IP y correos: define un plazo de conservación (RGPD).
- Detrás de un proxy inverso la IP registrada será la del proxy salvo que configures `ForwardedHeaders` con los proxies de confianza.

## Arrancar
1. En desarrollo, define `ConnectionStrings__Default` y `Admin__Password` como variables de entorno (por ejemplo, con user-secrets); no guardes contraseñas en `appsettings.json`.
2. `dotnet run --project GestionCitas` (crea la base y los datos iniciales). En producción también se requiere una contraseña de administrador configurada.
3. Con Docker, define `MYSQL_ROOT_PASSWORD` y `ADMIN_PASSWORD` en el entorno y ejecuta `docker compose up --build` → http://localhost:8080.
4. `Reservas:RequiereRegistro` = `true` obliga a tener cuenta para reservar.

La aplicación toma las fechas y horas de reserva de `Europe/Madrid`, incluso cuando el contenedor usa UTC. El endpoint `/health` permite comprobar que la aplicación responde.

## Migraciones (recomendado en producción)
    dotnet ef migrations add Inicial -p GestionCitasData -s GestionCitas

## Integración con otras aplicaciones
- **Incrustar**: `<iframe src="https://tu-sitio/?embed=1&accent=%230e7c66&theme=light">` (`embed=1` oculta cabecera y pie). Añade el origen en `Embed:AllowedOrigins`.
- **Usar la API desde otra web**: añade su origen en `Cors:AllowedOrigins`.
- **Consumir APIs ajenas**: `ExternalApis:Apis` en appsettings y `IExternalApiClient`. Con `NotificarCitas: true` cada cita nueva se envía por POST a `{BaseUrl}/citas`.
