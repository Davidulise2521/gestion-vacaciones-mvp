# Plataforma de Gestión de Vacaciones (Normativa Mexicana - LFT) · MVP

MVP interactivo desarrollado en **Blazor WebAssembly Standalone (100% C#)** para la gestión de vacaciones bajo la **Ley Federal del Trabajo de México (Art. 76 — Reforma "Vacaciones Dignas")**, diseñado para demostración ejecutiva en **GitHub Pages** (`https://github.com/Davidulise2521`) y listo para escalar a Clean Architecture en producción.

---

## 1. Reglas de Negocio Implementadas (`Domain/`)

Todas las validaciones se ejecutan estrictamente en C# dentro de la capa `Domain`:

1. **Cálculo LFT — Reforma "Vacaciones Dignas":**
   - Año 1: `12` días | Año 2: `14` días | Año 3: `16` días | Año 4: `18` días | Año 5: `20` días | Años 6–10: `22` días | `+2` días por cada 5 años adicionales.
   - Los casos de **reingreso** reinician la antigüedad utilizando `FechaIngresoEfectiva`.
   - Cálculo automático de saldo: `DiasDisponibles = DiasLeyLFT - DiasAprobadosOTomados`.
2. **Anticipación mínima:** La fecha de inicio debe ser al menos **15 días naturales** posterior a la fecha actual.
3. **Vigencia máxima de 2 meses:** Las fechas solicitadas deben quedar dentro de `FechaSolicitud + 2 meses`. Las solicitudes vencidas pasan automáticamente a estatus `Expirada`.
4. **Tope de días continuos:** Máximo **1 semana continua** (1 a 7 días naturales; presets de 5 y 7 días) por solicitud.
5. **Capacidad operativa por área (`MaxAusentesSimultaneos = 1`):** No se permite solicitar, pre-aprobar ni aprobar fechas que se traslapen con otra solicitud `PreAprobada` o `Aprobada` dentro del mismo `AreaId`. En la vista de Empleado, los días ocupados muestran únicamente `"Cupo de área lleno"` sin exponer datos privados de otros colaboradores.
6. **Priorización por incidencias (NO bloqueo):** Las incidencias de los últimos **90 días** (`Falta`, `IncumplimientoProduccion`, `Disciplinaria`) **nunca niegan** el derecho a solicitar vacaciones; calculan un `PuntajePrioridad` (0–100), muestran advertencia informativa y ordenan automáticamente la bandeja del Team Leader de menor a mayor número de incidencias con semáforo visual (Verde: 0, Ámbar: 1–2, Rojo: 3+).
7. **Flujo de aprobación y notificación a Tress:** `PendienteTL` → `PreAprobada` → `Aprobada` (con registro de `NotificadoTressAt`, vista previa oficial para `TressAdmin@conduent.com`, copia al portapapeles, descarga `.eml` y exportación CSV de aprobadas).

---

## 2. Arquitectura del Proyecto

```text
ModuloDeVacaciones/
├── ModuloDeVacaciones.sln
├── PLAN_MVP.md
├── README.md
├── PUESTA_EN_MARCHA_PRODUCCION.md
├── .github/workflows/deploy.yml
├── src/ModuloDeVacaciones.Web/
│   ├── Domain/          # Entidades, enums y motor de reglas LFT (sin dependencias externas)
│   ├── Application/     # Interfaces de servicios/repositorios, DTOs, flujo y exportador CSV
│   ├── Infrastructure/  # LocalStorage, SeedDataFactory (27 empleados, 7 áreas), Auth y correo Tress
│   ├── Presentation/    # Vistas por rol (Login, Empleado, TeamLeader, Supervisor) y componentes
│   └── wwwroot/         # index.html, css/app.css, js/interop.js
└── tests/ModuloDeVacaciones.Tests/
    ├── LftVacationCalculatorTests.cs
    ├── VacationRulesEngineTests.cs
    └── SeedAndServicesTests.cs
```

---

## 3. Ejecución Local

### Prerrequisitos
- **.NET 10 SDK** (el código C# es estándar y compatible con .NET 8/9/10; este proyecto apunta a `net10.0` para alinearse con el SDK LTS local).
  - Verifica tu instalación con: `dotnet --version`

### Comandos para compilar, probar y ejecutar

```bash
# 1. Restaurar dependencias
dotnet restore

# 2. Ejecutar pruebas unitarias del motor de reglas LFT
dotnet test

# 3. Ejecutar la aplicación Blazor WebAssembly localmente
dotnet run --project src/ModuloDeVacaciones.Web
```

### URL Local
Al iniciar el servidor de desarrollo, abre en tu navegador:
- **HTTP:** `http://localhost:5150`
- **HTTPS (perfil `https`):** `https://localhost:7150`

> **Nota sobre datos de demostración:** Los cambios se guardan en `LocalStorage` del navegador. En cualquier momento puedes pulsar **"Restablecer datos demo"** en la barra superior para volver al estado semilla inicial.

---

## 4. Perfiles y Contraseñas de Prueba (Uso Exclusivo en Documentación)

> Por política de seguridad de interfaz, **ninguna credencial, usuario de prueba ni botón de autocompletado aparece en la pantalla de inicio de sesión**. Utiliza la siguiente tabla para probar todos los roles durante la demostración.

### Cuentas Principales Recomendadas para Demostración

| Wind ID | Nombre Completo | Rol | Área | Contraseña | Escenario Destacado en Demo |
|---|---|---|---|---|---|
| `W10001` | Roberto Carlos Mendoza Vega | `Supervisor` | `Ops. Support` (Todas) | `SupVac2026!` | Tablero global 7 áreas, cola `PreAprobada` (3 solicitudes listas), aprobación + modal `.eml` para `TressAdmin@conduent.com` y exportación CSV. |
| `W10002` | Mariana Guadalupe Torres Aguilar | `TeamLeader` | `Dictamen RV`, `TC GMM` | `TlVac2026!` | Bandeja priorizada con **conflicto real en Dictamen RV** (`W10005` Verde vs. `W10007` Rojo), mapa de calor y registro de incidencias. |
| `W10003` | Alejandro Ramírez Castillo | `TeamLeader` | `PaP`, `Mailroom`, `RV Retiro` | `TlVac2026!` | Bandeja con perfiles Ámbar (`W10013`) y Rojo (`W10016`) + cobertura en Mailroom. |
| `W10004` | Sofía Elena Navarro Morales | `TeamLeader` | `Prod Ctrl`, `Ops. Support` | `TlVac2026!` | Bandeja con caso de reingreso (`W10022`) y perfil limpio (`W10025`). |
| `W10005` | Carlos Eduardo Hernández López | `Empleado` | `Dictamen RV` | `EmpVac2026!` | 3 años (16 días LFT), 5 tomados, 0 incidencias (Verde), calendario con días en rojo (`Cupo de área lleno`). |
| `W10007` | Diego Armando Flores Ortega | `Empleado` | `Dictamen RV` | `EmpVac2026!` | 2 años (14 días LFT), 3 incidencias (Rojo): demuestra advertencia informativa **sin bloqueo** de solicitud. |
| `W10008` | Fernanda Isabel Soto Ríos | `Empleado` | `Dictamen RV` | `EmpVac2026!` | **Caso de Reingreso** (antigüedad reiniciada a 1 año = 12 días LFT) + solicitud histórica rechazada en rastreador. |
| `W10012` | Gabriela Monserrat Reyes Castro | `Empleado` | `PaP` | `EmpVac2026!` | 7 años (22 días LFT), solicitud `PreAprobada` de 7 días continuos visible en rastreador. |
| `W10022` | Mariana Lucía Ibarra Márquez | `Empleado` | `Prod Ctrl` | `EmpVac2026!` | **Caso de Reingreso** (1 año efectivo = 12 días LFT) + 1 incidencia (Ámbar). |

### Catálogo Completo de Empleados Semilla (27 registros)

Todos los empleados activos con rol `Empleado` (`W10005` a `W10026`) utilizan la contraseña de prueba `EmpVac2026!`. El registro `W10027` (Iván Arturo Cabrera Sandoval) está en estatus **`Baja`** para demostrar el bloqueo de acceso a bajas.

| Wind ID | Nombre | Rol | Área | Antigüedad Efectiva | Estatus |
|---|---|---|---|---|---|
| `W10001` | Roberto Carlos Mendoza Vega | Supervisor | Ops. Support | 8 años (22 d) | Activo |
| `W10002` | Mariana Guadalupe Torres Aguilar | TeamLeader | Dictamen RV / TC GMM | 6 años (22 d) | Activo |
| `W10003` | Alejandro Ramírez Castillo | TeamLeader | PaP / Mailroom / RV Retiro | 5 años (20 d) | Activo |
| `W10004` | Sofía Elena Navarro Morales | TeamLeader | Prod Ctrl / Ops. Support | 4 años (18 d) | Activo |
| `W10005` | Carlos Eduardo Hernández López | Empleado | Dictamen RV | 3 años (16 d) | Activo |
| `W10006` | Valeria Patricia Cruz Domínguez | Empleado | Dictamen RV | 5 años (20 d) | Activo |
| `W10007` | Diego Armando Flores Ortega | Empleado | Dictamen RV | 2 años (14 d) | Activo |
| `W10008` | Fernanda Isabel Soto Ríos | Empleado | Dictamen RV | 1 año · Reingreso (12 d) | Activo |
| `W10009` | Luis Ángel Morales Herrera | Empleado | TC GMM | 4 años (18 d) | Activo |
| `W10010` | Andrea Paola Vargas Medina | Empleado | TC GMM | 6 años (22 d) | Activo |
| `W10011` | Jorge Alberto Salazar Peña | Empleado | TC GMM | 1 año (12 d) | Activo |
| `W10012` | Gabriela Monserrat Reyes Castro | Empleado | PaP | 7 años (22 d) | Activo |
| `W10013` | Héctor Manuel Guerrero Silva | Empleado | PaP | 3 años (16 d) | Activo |
| `W10014` | Daniela Alejandra Jiménez Ponce | Empleado | PaP | 2 años (14 d) | Activo |
| `W10015` | Ricardo Iván Delgado Lozano | Empleado | Mailroom | 4 años (18 d) | Activo |
| `W10016` | Paola Estefanía Méndez Chávez | Empleado | Mailroom | 1 año (12 d) | Activo |
| `W10017` | Óscar Oswaldo Bautista Luna | Empleado | Mailroom | 5 años (20 d) | Activo |
| `W10018` | Ximena Carolina Paredes Rojas | Empleado | RV Retiro | 8 años (22 d) | Activo |
| `W10019` | Miguel Ángel Vázquez Fuentes | Empleado | RV Retiro | 2 años (14 d) | Activo |
| `W10020` | Claudia Verónica Estrada Núñez | Empleado | RV Retiro | 3 años (16 d) | Activo |
| `W10021` | Eduardo Javier Campos Aguilar | Empleado | Prod Ctrl | 6 años (22 d) | Activo |
| `W10022` | Mariana Lucía Ibarra Márquez | Empleado | Prod Ctrl | 1 año · Reingreso (12 d) | Activo |
| `W10023` | Fernando Josué Medina Solís | Empleado | Prod Ctrl | 4 años (18 d) | Activo |
| `W10024` | Ana Karen Carrillo Acosta | Empleado | Ops. Support | 5 años (20 d) | Activo |
| `W10025` | Raúl Sebastián Ochoa Romero | Empleado | Ops. Support | 2 años (14 d) | Activo |
| `W10026` | Brenda Lizeth Domínguez Pineda | Empleado | Ops. Support | 3 años (16 d) | Activo |
| `W10027` | Iván Arturo Cabrera Sandoval | Empleado | Mailroom | 2 años (Baja) | Baja |

---

## 5. Guía de Publicación en GitHub Pages (`https://github.com/Davidulise2521`)

El repositorio incluye el workflow automatizado [`.github/workflows/deploy.yml`](.github/workflows/deploy.yml), el cual compila el proyecto, ejecuta pruebas unitarias, ajusta automáticamente `<base href="/${{ github.event.repository.name }}/" />` en `wwwroot/index.html`, genera `404.html` para soporte de rutas SPA y crea `.nojekyll`.

### Paso 1: Crear el repositorio vacío en GitHub
1. Inicia sesión en **`https://github.com/Davidulise2521`**.
2. Crea un nuevo repositorio llamado **`gestion-vacaciones-mvp`** (público o privado según tu plan de GitHub Pages), **sin** inicializar README ni `.gitignore`.

### Paso 2: Inicializar Git y subir el código desde la raíz del proyecto

```bash
git init
git add .
git commit -m "feat: MVP Plataforma de Gestión de Vacaciones (LFT México)"
git branch -M main
git remote add origin https://github.com/Davidulise2521/gestion-vacaciones-mvp.git
git push -u origin main
```

### Paso 3: Activar GitHub Pages con GitHub Actions
1. En GitHub, abre `https://github.com/Davidulise2521/gestion-vacaciones-mvp`.
2. Ve a **Settings → Pages**.
3. En **Build and deployment → Source**, selecciona **GitHub Actions**.
4. Ve a la pestaña **Actions** y espera a que el workflow **Deploy Blazor WASM to GitHub Pages** termine en verde (si ya hiciste push antes de cambiar Source, haz clic en **Re-run all jobs**).

### Paso 4: URL final del demo en vivo
Una vez completado el despliegue, la plataforma quedará disponible en:

**`https://davidulise2521.github.io/gestion-vacaciones-mvp/`**

---

## 6. Documentación Adicional
- [`PLAN_MVP.md`](PLAN_MVP.md): Bitácora de fases, estado de módulos y decisiones de arquitectura.
- [`PUESTA_EN_MARCHA_PRODUCCION.md`](PUESTA_EN_MARCHA_PRODUCCION.md): Guía técnica para migrar de `LocalStorage` a ASP.NET Core Web API + PostgreSQL/SQL Server, ETL del Excel real, Cloudflare Pages + Zero Trust y envío real a `TressAdmin@conduent.com`.
