# PUESTA_EN_MARCHA_PRODUCCION.md — Guía de Transición a Producción

Esta guía detalla el plan técnico para evolucionar el MVP de la **Plataforma de Gestión de Vacaciones (LFT México)** hacia un entorno productivo seguro, auditable y escalable, reutilizando la arquitectura de capas (`Domain/`, `Application/`, `Infrastructure/`, `Presentation/`) ya implementada.

---

## 1. Arquitectura Productiva (Clean Architecture)

En el MVP, la interfaz `IVacationRepository` se implementa con `LocalStorageVacationRepository` y la lógica de negocio vive desacoplada en `Domain/` y `Application/`. Para pasar a producción:

1. **Separar proyectos en la solución:**
   - `ModuloDeVacaciones.Domain` (Class Library): Entidades, enums y motor `LftVacationCalculator`, `VacationRulesEngine`, `PriorityScoringService` (compartido entre Frontend y Backend para validación en cliente y servidor).
   - `ModuloDeVacaciones.Application` (Class Library): Interfaces (`IVacationRepository`, `IEmailNotificationService`, `IAuthService`), DTOs y casos de uso.
   - `ModuloDeVacaciones.Api` (ASP.NET Core Web API): Endpoints REST (`/api/auth`, `/api/vacaciones`, `/api/incidencias`, `/api/capacidad`, `/api/reportes/csv`), autorización basada en roles (`[Authorize(Roles = "TeamLeader,Supervisor")]`) y revalidación obligatoria en servidor.
   - `ModuloDeVacaciones.Infrastructure.EfCore` (Class Library): Implementación de `IVacationRepository` usando **Entity Framework Core + PostgreSQL** (o **SQL Server**) con transacciones `SERIALIZABLE` o bloqueo optimista (`RowVersion`/índice de exclusión) para evitar condiciones de carrera cuando dos personas solicitan o aprueban la misma semana simultáneamente.
   - `ModuloDeVacaciones.Web` (Blazor WebAssembly): Reemplaza `LocalStorageVacationRepository` por `HttpApiVacationRepository` usando `HttpClient` autenticado con JWT Bearer.

### Flujo de Reemplazo en Inyección de Dependencias (`Program.cs`)
```csharp
// MVP (Actual)
// builder.Services.AddScoped<IVacationRepository, LocalStorageVacationRepository>();

// Producción (Frontend Blazor WASM)
builder.Services.AddScoped<IVacationRepository, HttpApiVacationRepository>();
builder.Services.AddScoped<IAuthService, JwtAuthService>();
```

---

## 2. Script DDL Base (PostgreSQL) y Migración de Datos (ETL)

### 2.1 Script DDL Base (PostgreSQL 16+)

```sql
CREATE EXTENSION IF NOT EXISTS "pgcrypto";

CREATE TABLE areas (
    area_id SERIAL PRIMARY KEY,
    nombre VARCHAR(80) NOT NULL UNIQUE,
    max_ausentes_simultaneos INT NOT NULL DEFAULT 1 CHECK (max_ausentes_simultaneos >= 1),
    activo BOOLEAN NOT NULL DEFAULT TRUE
);

CREATE TABLE empleados (
    wind_id VARCHAR(30) PRIMARY KEY,
    nombre_completo VARCHAR(160) NOT NULL,
    correo VARCHAR(160) NOT NULL UNIQUE,
    area_id INT NOT NULL REFERENCES areas(area_id),
    rol VARCHAR(20) NOT NULL CHECK (rol IN ('Empleado', 'TeamLeader', 'Supervisor')),
    team_leader_id VARCHAR(30) NULL REFERENCES empleados(wind_id),
    fecha_ingreso_efectiva DATE NOT NULL,
    es_reingreso BOOLEAN NOT NULL DEFAULT FALSE,
    fecha_ingreso_original DATE NULL,
    estatus VARCHAR(15) NOT NULL DEFAULT 'Activo' CHECK (estatus IN ('Activo', 'Baja')),
    fecha_baja DATE NULL,
    password_hash TEXT NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT chk_baja_fecha CHECK (
        (estatus = 'Activo' AND fecha_baja IS NULL)
        OR (estatus = 'Baja' AND fecha_baja IS NOT NULL)
    )
);

CREATE TABLE team_leader_areas (
    team_leader_id VARCHAR(30) NOT NULL REFERENCES empleados(wind_id),
    area_id INT NOT NULL REFERENCES areas(area_id),
    PRIMARY KEY (team_leader_id, area_id)
);

CREATE TABLE incidencias (
    incidencia_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    wind_id VARCHAR(30) NOT NULL REFERENCES empleados(wind_id),
    tipo VARCHAR(40) NOT NULL CHECK (tipo IN ('Falta', 'IncumplimientoProduccion', 'Disciplinaria')),
    peso_penalizacion INT NOT NULL CHECK (peso_penalizacion BETWEEN 1 AND 100),
    fecha_incidencia DATE NOT NULL,
    observaciones TEXT NOT NULL,
    registrado_por VARCHAR(30) NOT NULL REFERENCES empleados(wind_id),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_incidencias_wind_fecha ON incidencias (wind_id, fecha_incidencia DESC);

CREATE TABLE solicitudes_vacaciones (
    solicitud_id VARCHAR(25) PRIMARY KEY,
    wind_id VARCHAR(30) NOT NULL REFERENCES empleados(wind_id),
    fecha_solicitud DATE NOT NULL,
    fecha_inicio DATE NOT NULL,
    fecha_fin DATE NOT NULL,
    dias_solicitados INT NOT NULL CHECK (dias_solicitados BETWEEN 1 AND 7),
    fecha_limite_uso DATE NOT NULL,
    estatus VARCHAR(20) NOT NULL CHECK (estatus IN ('PendienteTL', 'PreAprobada', 'Aprobada', 'Rechazada', 'Expirada')),
    puntaje_prioridad INT NOT NULL DEFAULT 100,
    notificado_tress_at TIMESTAMPTZ NULL,
    comentarios TEXT NULL,
    row_version INT NOT NULL DEFAULT 1,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT chk_fechas_validas CHECK (fecha_fin >= fecha_inicio)
);

CREATE INDEX idx_solicitudes_wind_estatus ON solicitudes_vacaciones (wind_id, estatus);
CREATE INDEX idx_solicitudes_rango ON solicitudes_vacaciones (fecha_inicio, fecha_fin);

CREATE TABLE bitacora_aprobaciones (
    log_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    solicitud_id VARCHAR(25) NOT NULL REFERENCES solicitudes_vacaciones(solicitud_id),
    actor_wind_id VARCHAR(30) NOT NULL,
    accion VARCHAR(50) NOT NULL,
    comentario TEXT NOT NULL,
    fecha_hora TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_bitacora_solicitud ON bitacora_aprobaciones (solicitud_id, fecha_hora DESC);
```

> **Nota para SQL Server:** Reemplazar `SERIAL` por `INT IDENTITY(1,1)`, `UUID` por `UNIQUEIDENTIFIER`, `TIMESTAMPTZ` por `DATETIMEOFFSET`, `BOOLEAN` por `BIT` y usar `ROWVERSION` nativo para control de concurrencia.

### 2.2 Checklist de Limpieza y Migración ETL del Excel Real de Empleados

Antes de cargar la plantilla real de Recursos Humanos a producción, ejecutar un script ETL (Python/pandas o C# ClosedXML/CsvHelper) verificando:

- [ ] **Normalización de `WindId`:** Aplicar `TRIM()`, eliminar espacios internos y estandarizar a mayúsculas; validar unicidad sin duplicados.
- [ ] **Limpieza de Áreas (`TRIM()` y catálogo cerrado):** Aplicar `TRIM()` y unificar variantes ortográficas (ej. `"Ops Support"`, `"Ops.  Support "` → `"Ops. Support"`), mapeando contra el catálogo oficial de `areas`.
- [ ] **Normalización de Fechas:** Convertir formatos mixtos (`DD/MM/YYYY`, `MM/DD/YY`, seriales numéricos de Excel) a estándar ISO `YYYY-MM-DD` sin ambigüedad de zona horaria.
- [ ] **Separación estricta de `Estatus` y `FechaBaja`:** Cuando el Excel combine texto como `"Baja 14/03/2026"` en una misma columna, dividir en `estatus = 'Baja'` y `fecha_baja = '2026-03-14'`; asegurar que todo `Activo` tenga `fecha_baja = NULL`.
- [ ] **Manejo de Reingresos y Antigüedad LFT:** Identificar colaboradores con múltiples filas o columna de reingreso. Guardar la fecha de último reingreso en `fecha_ingreso_efectiva` (base legal para cálculo Art. 76 LFT), marcar `es_reingreso = TRUE` y conservar la fecha histórica en `fecha_ingreso_original`.
- [ ] **Validación de Correos Faltantes o Inválidos:** Detectar celdas vacías, espacios o dominios mal escritos; definir regla de negocio (completar desde Directorio Activo / Azure AD o marcar en cola de revisión antes de activar el usuario).
- [ ] **Asignación de Jerarquía (`TeamLeaderId`):** Validar que cada `Empleado` apunte a un `WindId` existente con rol `TeamLeader` y que no existan ciclos jerárquicos.
- [ ] **Carga de Saldo Inicial Histórico:** Importar los días ya gozados en el ciclo laboral en curso desde Tress para que el saldo disponible refleje la realidad desde el Día 1.

---

## 3. Despliegue en Cloudflare (Pages + DNS + Zero Trust / WAF)

### 3.1 Frontend en Cloudflare Pages
1. Conectar el repositorio GitHub en **Cloudflare Dashboard → Workers & Pages → Create → Pages**.
2. Configurar el comando de compilación:
   - **Build command:**
     ```bash
     dotnet publish src/ModuloDeVacaciones.Web/ModuloDeVacaciones.Web.csproj -c Release -o release && cp release/wwwroot/index.html release/wwwroot/404.html
     ```
   - **Build output directory:** `release/wwwroot`
   - **Base href:** En Cloudflare Pages con dominio propio (`vacaciones.tuempresa.com`), mantener `<base href="/" />`.
3. Añadir archivo `_headers` en `wwwroot/` con cabeceras de seguridad (`Content-Security-Policy`, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`).

### 3.2 DNS, SSL/TLS y Seguridad Perimetral
- **DNS:** Crear registros `CNAME` proxied (nube naranja) para:
  - `vacaciones.tuempresa.com` → `<proyecto>.pages.dev`
  - `api-vacaciones.tuempresa.com` → origen de ASP.NET Core API (Azure App Service / Container Apps / VPS Linux).
- **SSL/TLS:** Configurar modo **Full (Strict)** con certificado Origin CA de Cloudflare en el servidor backend y activar **Always Use HTTPS** + **HSTS**.
- **Cloudflare WAF:** Activar **Managed Rulesets (OWASP Core Ruleset)** y reglas de Rate Limiting en `/api/auth/login` (ej. máx. 5 intentos por minuto por IP) para mitigar fuerza bruta.
- **Cloudflare Zero Trust (Access / Tunnel):**
  - Exponer la API interna mediante **Cloudflare Tunnel (`cloudflared`)** sin abrir puertos públicos de entrada en el firewall corporativo.
  - Configurar una política de **Cloudflare Access** (integrada con Microsoft Entra ID / Okta) restringiendo el acceso a la API y panel administrativo a usuarios autenticados del dominio corporativo o rangos IP de oficina/VPN.

---

## 4. Integración Real de Correo a Tress (`TressAdmin@conduent.com`)

Reemplazar `SimulatedTressEmailService` en el backend (`ModuloDeVacaciones.Api`) por un servicio real que implemente `IEmailNotificationService` y ejecute envíos asíncronos con reintentos (ej. Outbox Pattern + Hangfire/Worker Service):

### Opción A: Microsoft Graph API (Recomendada en entornos Microsoft 365)
- Registrar una aplicación en **Microsoft Entra ID** con permiso `Mail.Send` limitado mediante Application Access Policy al buzón `vacaciones.operaciones@conduent.com`.
- Variables de entorno (nunca en código ni Git):
  ```env
  TRESS_RECIPIENT_EMAIL=TressAdmin@conduent.com
  MAIL_PROVIDER=MicrosoftGraph
  AZURE_TENANT_ID=<tenant-guid>
  AZURE_CLIENT_ID=<client-guid>
  AZURE_CLIENT_SECRET=<secret-en-keyvault>
  MAIL_SENDER_UPN=vacaciones.operaciones@conduent.com
  ```

### Opción B: SMTP Corporativo o Resend
```env
TRESS_RECIPIENT_EMAIL=TressAdmin@conduent.com
MAIL_PROVIDER=Smtp
SMTP_HOST=smtp.office365.com
SMTP_PORT=587
SMTP_USE_STARTTLS=true
SMTP_USERNAME=vacaciones.operaciones@conduent.com
SMTP_PASSWORD=<secret-en-vault>
# O alternativa Resend:
# MAIL_PROVIDER=Resend
# RESEND_API_KEY=<re_live_...>
```

- Registrar el `Message-Id` y resultado SMTP/HTTP en una tabla `notificaciones_correo` junto con `notificado_tress_at` para auditoría y reenvío automático ante fallos temporales.

---

## 5. Seguridad y Checklist de Salida a Producción (Go-Live)

### Seguridad y Autenticación
- [ ] **Contraseñas / SSO:** Reemplazar el hash demostrativo SHA-256 por **ASP.NET Core Identity (PBKDF2/Argon2id)** o **BCrypt (work factor ≥ 12)**, o preferentemente **SSO Corporativo (OIDC / Microsoft Entra ID)** vinculado a `WindId`.
- [ ] **JWT + Refresh Tokens:** Emitir Access Tokens JWT de corta duración (15 min) con firma RS256/HS256 + Refresh Tokens rotatorios almacenados en cookies `HttpOnly`, `Secure`, `SameSite=Strict` con revocación en base de datos.
- [ ] **Autorización estricta en Backend:** Validar que un `Empleado` solo consulte/cree sus propias solicitudes, que un `TeamLeader` solo gestione sus áreas asignadas y que solo un `Supervisor` ejecute la aprobación final y exportación CSV.
- [ ] **Concurrencia en Aprobación:** Ejecutar la verificación de traslape por área y cambio de estatus dentro de una transacción con bloqueo por `area_id` (`SELECT ... FOR UPDATE` en PostgreSQL) para garantizar estrictamente `MaxAusentesSimultaneos`.
- [ ] **Gestión de Secretos:** Almacenar cadenas de conexión, claves JWT y credenciales SMTP/Graph en Azure Key Vault, AWS Secrets Manager o Doppler (cero secretos en `appsettings.json`).

### Operación, Respaldos y Monitoreo
- [ ] **Respaldos automatizados de BD:** Snapshots diarios con retención mínima de 30 días + Point-In-Time Recovery (PITR) y prueba trimestral de restauración.
- [ ] **Logs estructurados y observabilidad:** Configurar **Serilog + OpenTelemetry** enviando métricas, trazas y alertas de error 5xx / fallos de correo a Application Insights, Datadog o Grafana Cloud.
- [ ] **Job diario de expiraciones:** Tarea programada diaria (00:05 hora Ciudad de México) que marque como `Expirada` toda solicitud no aprobada que supere `FechaLimiteUso` o `FechaInicio`.

### Pruebas de Aceptación de Usuario (UAT) Pre-Go-Live
- [ ] Verificar tabla LFT (1 a 25 años de antigüedad) y casos de reingreso contra nómina Tress.
- [ ] Probar escenarios borde: 14 vs. 15 días de anticipación, día límite de vigencia de 2 meses, solicitud de 7 vs. 8 días, traslape exacto de 1 día en la misma área.
- [ ] Verificar privacidad en calendario del empleado (nunca mostrar nombres de compañeros).
- [ ] Confirmar recepción real del correo oficial en un buzón de pruebas espejo de `TressAdmin@conduent.com`.
- [ ] Validar exportación CSV con acentos (UTF-8 BOM) abriéndola en Microsoft Excel en español.
- [ ] Firma de Vo.Bo. de Operaciones, Recursos Humanos (Tress) y Seguridad de la Información.
