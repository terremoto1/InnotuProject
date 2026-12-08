# Floorplan de GestionCitas

Mapa funcional de las pantallas, rutas y pasos principales de la aplicación.

## Mapa de navegación

```mermaid
flowchart TD
    Home[Inicio / Pedir cita<br/>seleccionar trámite]
    Home --> Calendario[Calendario mensual<br/>elegir día]
    Calendario --> Horas[Disponibilidad<br/>elegir hora]
    Horas --> Confirmar[Modal: confirmar cita<br/>nombre y correo opcional]
    Confirmar --> Resultado[Confirmación de reserva]
    Resultado --> Home

    Home -. "si quiere identificarse" .-> Login[Iniciar sesión]
    Home -. "si quiere una cuenta" .-> Registro[Crear cuenta]
    Login --> Home
    Registro --> Login
    Login --> MisCitas[Mis citas]
    MisCitas --> Cancelar[Cancelar cita]
    MisCitas --> Home

    Home --> Admin{Administrador autenticado}
    Admin --> Tramites[Administrar trámites]
    Admin --> Agenda[Agenda / Todas las citas]
    Admin --> Eventos[Registro de eventos]
    Admin --> CalendarioAdmin[Calendario en modo administrador<br/>editar franjas del día]
    CalendarioAdmin --> Calendario
```

## Pantallas y contenido

| Ruta | Pantalla | Acceso | Contenido/acciones |
|---|---|---|---|
| `/` | Pedir cita | Público | Flujo de selección de trámite, día, hora y datos de reserva. |
| `/Account/Login` | Iniciar sesión | Público | Correo y contraseña. Al entrar, vuelve a inicio. |
| `/Account/Registro` | Crear cuenta | Público | Nombre, correo, contraseña y confirmación. |
| `/Citas/Mias` | Mis citas | Usuario autenticado | Lista de citas propias, cancelación y acceso para pedir otra. |
| `/Tramites` | Administración de trámites | Admin | Alta, edición, duración y visibilidad de trámites. |
| `/Citas/Admin` | Todas las citas | Admin | Agenda en tabla, filtro por fecha y cancelación. |
| `/Eventos` | Registro de eventos | Admin | Eventos recientes con filtro por tipo. |

## Flujo para pedir cita

1. **Elegir trámite.** La portada muestra los trámites activos y su duración.
2. **Elegir día.** El calendario mensual señala los días con huecos para ese trámite.
3. **Elegir hora.** La lista muestra los tramos disponibles; los ocupados o que no caben aparecen deshabilitados.
4. **Introducir datos.** Un modal pide nombre y permite añadir correo.
5. **Confirmación.** La página muestra la cita reservada y deja iniciar otra solicitud.

El registro es opcional según `Reservas:RequiereRegistro`. Si se reserva sin iniciar sesión, la app actualmente no ofrece una pantalla para consultar o cancelar esa cita.

## Navegación principal

- **Público:** Pedir cita, Iniciar sesión, Crear cuenta.
- **Usuario autenticado:** Pedir cita, Mis citas, menú de cuenta y Cerrar sesión.
- **Administrador:** Pedir cita, Mis citas (si inició sesión), y Administración con Trámites, Todas las citas y Registro de eventos.
- El modo administrador también aparece como interruptor dentro del calendario para editar las franjas horarias del día seleccionado.

## API que alimenta las pantallas

| Uso | Rutas principales |
|---|---|
| Cargar trámites | `GET /api/tramites` |
| Consultar días y franjas | `GET /api/horarios/disponibilidad`, `GET /api/horarios/{fecha}` |
| Consultar horas libres | `GET /api/citas/disponibilidad` |
| Crear y consultar citas | `POST /api/citas`, `GET /api/citas/mias`, `GET /api/citas?fecha=...` |
| Cancelar cita | `DELETE /api/citas/{id}` |
| Administrar horario | `PUT /api/horarios/{fecha}` |
| Administrar trámites y eventos | `/api/tramites`, `/api/eventos` |

## Huecos funcionales reflejados en el mapa

- No existe una pantalla de detalle o confirmación imprimible: el resultado de reserva es una vista final dentro del asistente.
- No existe recuperación de contraseña ni perfil para editar datos de usuario.
- Las citas anónimas no tienen una ruta de gestión/cancelación.
- El administrador edita horarios desde el mismo calendario de reserva, no desde una pantalla independiente de calendario laboral.
- No hay vistas específicas para reprogramar citas o gestionar festivos.
