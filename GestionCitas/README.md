# GestionCitas

Aplicación web para solicitar y administrar citas previas, con un flujo similar al de una web de ITV. Está construida con ASP.NET Core 8 MVC, Entity Framework Core, MySQL 8 y Bootstrap 5. La interfaz y los mensajes están en español.

## Funcionalidades implementadas

### Usuarios y reservas

- Consulta de trámites activos con duración y descripción.
- Flujo de reserva: elegir trámite, día, hora y confirmar nombre y correo.
- El calendario solo marca días con huecos para la duración del trámite seleccionado.
- La disponibilidad comprueba horarios, horas pasadas y solapes de intervalos completos.
- Se puede configurar si hace falta iniciar sesión para reservar mediante `Reservas:RequiereRegistro`.
- Los usuarios registrados pueden consultar y cancelar sus propias citas desde **Mis citas**.
- Las reservas anónimas requieren correo y generan un enlace de cancelación de un solo uso, válido durante 30 días. El token se almacena como hash. Para que el usuario reciba el enlace, hace falta configurar SMTP.
- La hora de negocio es `Europe/Madrid`, también cuando la aplicación se ejecuta en contenedores con reloj UTC.

### Administración

- Gestionar trámites: crear, editar, activar y desactivar, con duración en minutos.
- Consultar todas las citas, filtrar por fecha y cancelarlas.
- Consultar los eventos recientes de auditoría.
- Consultar el horario semanal predeterminado y editar franjas para días concretos. Los días se pueden cerrar y las franjas consecutivas son válidas.
- Los cambios de horario no pueden dejar citas existentes fuera de las nuevas franjas.

### Seguridad y operación

- Autenticación por cookie y roles `Usuario` y `Admin`; las páginas y operaciones de administración requieren rol Admin.
- Límite por IP: 10 solicitudes cada 10 minutos en login/registro y 5 solicitudes cada 10 minutos al crear reservas. Al excederlo, la app responde `429 Too Many Requests`.
- Cookies `HttpOnly`, `SameSite=Lax` y `SecurePolicy=Always`.
- Cabeceras CSP, HSTS en producción, HTTPS redirection en producción, `X-Content-Type-Options`, `Referrer-Policy`, `Permissions-Policy` y `Cache-Control: no-store` en API y cuenta.
- Endpoint de salud: `GET /health`.
- Registro de eventos en base de datos y logs de aplicación.
- Consumo opcional de APIs externas y notificación de citas, configurable en `ExternalApis`.

## Estructura

- **GestionCitasData**: modelos, `CitasDbContext`, validaciones y servicios de negocio (`CitaService`, `HorarioService`, `TramiteService`, `UsuarioService`, `AuditoriaService`).
- **GestionCitas**: aplicación MVC, controladores API, vistas y recursos estáticos.
- `GestionCitas/Controllers/Api`: endpoints REST.
- `GestionCitas/Views`: páginas MVC.
- `GestionCitas/wwwroot/js`: cliente API, calendario y lógica de las pantallas.

## Pantallas

| Ruta | Acceso | Función |
|---|---|---|
| `/` | Público | Flujo para solicitar una cita. |
| `/Account/Login` | Público | Iniciar sesión. |
| `/Account/Registro` | Público | Crear cuenta. |
| `/Citas/Mias` | Usuario autenticado | Consultar y cancelar citas propias. |
| `/Tramites` | Admin | Administrar trámites. |
| `/Citas/Admin` | Admin | Consultar y cancelar citas. |
| `/Eventos` | Admin | Consultar registro de eventos. |

El mapa funcional está en [FLOORPLAN.md](FLOORPLAN.md).

## API REST

| Recurso | Rutas | Acceso |
|---|---|---|
| Trámites | `GET /api/tramites`, `GET /api/tramites/{id}`, `POST /api/tramites`, `PUT /api/tramites/{id}`, `DELETE /api/tramites/{id}` | Lecturas públicas; escritura Admin. |
| Horarios | `GET /api/horarios/{yyyy-MM-dd}`, `GET /api/horarios/disponibilidad?year=&month=&duracionMinutos=`, `PUT /api/horarios/{fecha}` | Lecturas públicas; escritura Admin. |
| Citas | `GET /api/citas/disponibilidad?fecha=&tramiteId=`, `POST /api/citas`, `GET /api/citas/mias`, `GET /api/citas?fecha=`, `DELETE /api/citas/{id}` | Disponibilidad y reserva públicas sujetas a configuración; citas propias requieren sesión; listado general Admin. |
| Cancelación anónima | `GET /api/citas/{id}/cancelar?token=...`, `POST /api/citas/{id}/cancelar` | Enlace secreto enviado al correo; GET muestra confirmación y POST cancela. |
| Eventos | `GET /api/eventos`, `GET /api/eventos/tipos` | Admin. |

Los errores API suelen usar `{ "error": "..." }`. La reserva está limitada a 5 peticiones por IP cada 10 minutos.

## Cliente C# (GestionCitasClient)

Biblioteca con `ApiService`, el equivalente en C# de `wwwroot/js/api.js`: un método tipado por endpoint y los mismos mensajes de error. Los fallos lanzan `ApiException` (con `StatusCode`).

```csharp
builder.Services.AddGestionCitasClient("https://tu-servidor");

var slots = await api.SlotsAsync(new DateOnly(2026, 12, 15), tramiteId: 3);
await api.GuardarRangosAsync(fecha, new[] { new RangoDto("09:00", "14:00", 15) }); // admin
```

Los endpoints de administración requieren la cookie de sesión: el `HttpClient` debe conservarla (`CookieContainer`).

## Solapes y concurrencia

- Cada cita conserva hora de inicio y fin, calculadas con la duración del trámite al reservar.
- Se comprueban solapes entre intervalos, no solo coincidencias de hora de inicio.
- Las franjas pueden ser consecutivas y una cita puede continuar de una franja a la siguiente si no hay hueco entre ellas.
- Reservas y cambios de horario usan transacciones serializables y bloquean la fila de configuración del calendario para serializar operaciones concurrentes.
- Hay un índice único adicional sobre `(Fecha, Hora)`.

## Configuración

La configuración se lee de `appsettings.json` y puede sobrescribirse mediante variables de entorno usando `__` como separador. No guardes contraseñas reales en el repositorio.

| Variable / clave | Uso |
|---|---|
| `ConnectionStrings__Default` | Conexión MySQL. |
| `Admin__Nombre` | Nombre del administrador inicial. |
| `Admin__Email` | Correo del administrador inicial. |
| `Admin__Password` | Contraseña inicial del administrador. Configúrala siempre. |
| `Reservas__RequiereRegistro` | `true` exige iniciar sesión para reservar; por defecto `false`. |
| `Smtp__Host`, `Smtp__Port` | Servidor y puerto para enviar enlaces de cancelación. |
| `Smtp__User`, `Smtp__Password` | Credenciales SMTP, si el servidor las exige. |
| `Smtp__From` | Dirección remitente. Debe estar autorizada por el proveedor SMTP. |
| `Smtp__EnableSsl` | Habilita TLS SMTP; por defecto `true`. |
| `Cors__AllowedOrigins` | Orígenes web autorizados para CORS. |
| `Embed__AllowedOrigins` | Orígenes autorizados para mostrar el sitio en un iframe. |

Para reservar sin cuenta hay que indicar un correo. Si SMTP no está configurado o falla, la cita se crea, pero el usuario no recibirá el enlace; el fallo queda en el log. El despliegue debería configurar SMTP antes de permitir reservas anónimas.

## Ejecución local

Requisitos: .NET 8 SDK y MySQL 8 accesible.

1. Define las variables de entorno para la cadena de conexión y la contraseña de administrador. En desarrollo también puedes usar `dotnet user-secrets`.
2. Desde la raíz de la solución, ejecuta:

   ```powershell
   dotnet run --project GestionCitas
   ```

3. Abre la URL que muestra ASP.NET Core. El perfil local está definido en `GestionCitas/Properties/launchSettings.json`.

En el arranque se ejecuta `Migrate()` si existen migraciones; mientras no existan, se usa `EnsureCreated()` y se inicializan los datos de ejemplo. La cuenta Admin inicial solo se crea cuando la tabla de usuarios está vacía.

## Docker

El `docker-compose.yml` actual contiene credenciales de ejemplo en claro y es solo para desarrollo local. **No lo publiques ni lo uses en producción con esas claves.** Cambia las credenciales antes de ejecutar:

```powershell
$env:MYSQL_ROOT_PASSWORD = "una-clave-local"
$env:ADMIN_PASSWORD = "otra-clave-local"
docker compose up --build
```

La aplicación queda en `http://localhost:8080`; la base MySQL conserva datos en el volumen `dbdata`. Para un despliegue real, usa secretos de Docker/orquestador, crea un usuario MySQL dedicado con permisos solo sobre `gestioncitas`, configura SMTP y termina TLS en un proxy HTTPS.

## Migraciones de base de datos

El repositorio todavía no contiene migraciones; actualmente la base nueva se crea mediante `EnsureCreated()`. Las columnas `TokenCancelacionHash` y `TokenCancelacionExpiraUtc` son necesarias para el enlace de cancelación anónima.

**Si la base ya existía antes de estos campos, no despliegues la aplicación contra ella hasta aplicar una migración** que los añada y cree el índice sobre `TokenCancelacionHash`. Para una base nueva, `EnsureCreated()` genera el esquema actual.

Cuando se inicialice el flujo de migraciones, se puede crear una migración inicial con:

```powershell
dotnet ef migrations add Inicial -p GestionCitasData -s GestionCitas
```

## Integraciones

- **Iframe:** `?embed=1` oculta cabecera y pie. Configura el origen en `Embed:AllowedOrigins`. Se admiten parámetros `theme` y `accent` para adaptar la apariencia.
- **CORS:** configura los orígenes permitidos en `Cors:AllowedOrigins`. Si la API se sirve desde otro dominio, revisa también `connect-src` de la CSP.
- **APIs externas:** `ExternalApis:Apis` configura `Name`, `BaseUrl`, `ApiKey`, `HeaderName` y `NotificarCitas`. Con notificaciones activas se envía un POST a `{BaseUrl}/citas` al crear una cita.

## Pendiente / recomendaciones de entrega

- Añadir y ejecutar pruebas automatizadas para disponibilidad, solapes, concurrencia, rate limiting y cancelación anónima.
- Crear migraciones y retirar `EnsureCreated()` para instalaciones gestionadas por migraciones.
- Cambiar las contraseñas de ejemplo y mover secretos fuera de `appsettings.json` y Compose antes de publicar o desplegar.
- Configurar SMTP y comprobar recepción del correo y uso del enlace en el entorno real.
- Definir una política de retención y purga para los eventos de auditoría (incluyen IP y correo).
- Valorar CAPTCHA si la reserva anónima está expuesta públicamente; el límite actual es por IP y puede afectar a usuarios detrás de una misma IP compartida.
- En producción detrás de proxy, limitar `ForwardedHeaders` a los proxies conocidos y comprobar TLS, cookies y redirección HTTPS.
- Completar idempotencia, reprogramación de citas, festivos y versionado formal de API si los requisitos del servicio lo necesitan.
