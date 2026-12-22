# PLAN_MVP.md — Plataforma de Gestión de Vacaciones (LFT México)

Documento de control de progreso, arquitectura y decisiones técnicas del MVP **Plataforma de Gestión de Vacaciones** conforme a la Reforma "Vacaciones Dignas" (Art. 76 LFT, México).

---

## 1. Decisiones Técnicas Clave

| Aspecto | Decisión | Justificación |
|---|---|---|
| **Framework** | .NET 10 (LTS) — Blazor WebAssembly Standalone | 100% C# sin backend externo para el MVP; alineado al SDK instalado (`10.0.115`) y totalmente compatible con despliegue estático en GitHub Pages y Cloudflare Pages (código estándar C# portátil a .NET 8/9/10). |
| **UI / Diseño** | Sistema de diseño corporativo en CSS moderno (`wwwroot/css/app.css`) + SVG inline | Carga instantánea, sin dependencias de CDNs externos, diseño responsivo con paleta corporativa azul, gris pizarra, verde, ámbar y rojo. |
| **Arquitectura** | Capas desacopladas (`Domain/`, `Application/`, `Infrastructure/`, `Presentation/`) | Permite sustituir `LocalStorageVacationRepository` por ASP.NET Core Web API + PostgreSQL/SQL Server implementando las mismas interfaces de `Application/`. |
| **Persistencia MVP** | `window.localStorage` vía JS Interop + botón de restablecimiento | Mantiene estado entre recargas y permite reiniciar los datos semilla en un clic durante demostraciones. |
| **Seguridad UI** | Autenticación por `WindId` y contraseña con hash SHA-256; cero credenciales visibles en UI | Cumple estrictamente la regla de no mostrar usuarios, contraseñas, pistas ni botones de autocompletado en la interfaz gráfica; accesos documentados exclusivamente en `README.md`. |
| **Datos Semilla** | 27 empleados ficticios en 7 áreas operativas reales con fechas dinámicas relativas a `Hoy` | Garantiza que el calendario, el mapa de calor, conflictos TL y cola del Supervisor siempre estén vivos sin importar la fecha en que se abra la demo. |
| **Pruebas Unitarias** | xUnit sobre el motor de reglas de negocio (`Domain/`) y servicios clave | Valida tabla LFT Art. 76, reingresos, anticipación de 15 días, vigencia de 2 meses, tope de 7 días, cupo por área, priorización sin bloqueo, correo `.eml` y exportación CSV. |

---

## 2. Estado de Fases de Ejecución

| Fase | Descripción | Estado | Resultado |
|---|---|---|---|
| **Fase 1** | Estructura Blazor WASM, modelos de `Domain`, motor de reglas LFT y pruebas unitarias | ✅ Completada | Entidades, enums, `LftVacationCalculator`, `VacationRulesEngine`, `PriorityScoringService` y pruebas xUnit pasando |
| **Fase 2** | Persistencia en `LocalStorage`, datos semilla (27 empleados, 7 áreas) y servicio de autenticación por roles | ✅ Completada | `LocalStorageVacationRepository`, `SeedDataFactory`, `LocalStorageAuthService`, `VacationWorkflowService` y `CsvExportService` |
| **Fase 3** | Vistas interactivas (Empleado, Team Leader, Supervisor), calendario, mapa de calor, exportación CSV y simulador de correo a `TressAdmin@conduent.com` | ✅ Completada | `Login`, `EmpleadoDashboard`, `TeamLeaderDashboard`, `SupervisorDashboard`, `AreaCalendar`, `RequestStepper`, `HeatmapTimeline`, `TressEmailModal`, `IncidenciaModal`, `DecisionModal` |
| **Fase 4** | Workflow `.github/workflows/deploy.yml`, `README.md`, `PUESTA_EN_MARCHA_PRODUCCION.md` y verificación final (`dotnet build` y `dotnet test` con 0 errores) | ✅ Completada | CI/CD para `Davidulise2521` listo, documentación completa y build/tests verificados |

---

## 3. Seguimiento por Módulo

- [x] Solución `.sln` y proyecto Blazor WebAssembly Standalone (`src/ModuloDeVacaciones.Web`)
- [x] Entidades y enums de `Domain/` (`Area`, `Empleado`, `Incidencia`, `SolicitudVacaciones`, `BitacoraAprobaciones`, `CorreoNotificacionTress`)
- [x] Motor de reglas LFT (`LftVacationCalculator`, `VacationRulesEngine`, `PriorityScoringService`)
- [x] Suite de pruebas unitarias (`tests/ModuloDeVacaciones.Tests`)
- [x] Interfaces y servicios de `Application/` (`IVacationRepository`, `IAuthService`, `IVacationWorkflowService`, `CsvExportService`)
- [x] Persistencia `LocalStorage`, `SeedDataFactory` (27 empleados, 7 áreas, reingresos, conflictos) y autenticación sin pistas en UI (`Infrastructure/`)
- [x] Simulador de notificación oficial a `TressAdmin@conduent.com` con vista previa, copia y descarga `.eml`
- [x] Vista de Empleado (KPIs, calendario interactivo con privacidad, formulario con validación en tiempo real, rastreador de 4 pasos)
- [x] Vista de Team Leader (bandeja priorizada con semáforo, alertas de conflicto, mapa de calor/timeline, modal de incidencias, pre-aprobación y rechazo con comentario obligatorio)
- [x] Vista de Supervisor (tablero global de capacidad operativa por área, cola de aprobación final, revalidación + modal Tress, exportación CSV UTF-8 BOM y bitácora de auditoría)
- [x] GitHub Actions (`.github/workflows/deploy.yml`) con `<base href>` dinámico, `404.html` y `.nojekyll`
- [x] Documentación completa (`README.md` vinculado a `https://github.com/Davidulise2521` y `PUESTA_EN_MARCHA_PRODUCCION.md`)
