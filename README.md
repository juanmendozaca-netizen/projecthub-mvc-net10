<div align="center">
# ProjectHub
 
### Sistema web de gestión de proyectos y tareas
 
Organiza proyectos, asigna tareas, clasifícalas con etiquetas y sigue el avance del equipo en tiempo real.
 
![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4?logo=dotnet&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL%20Server-Azure%20SQL-CC2927?logo=microsoftsqlserver&logoColor=white)
![EF Core](https://img.shields.io/badge/EF%20Core-10.0.12-6DB33F)
![AutoMapper](https://img.shields.io/badge/AutoMapper-15.1.4-BE161D)
![Bootstrap](https://img.shields.io/badge/Bootstrap-5.3.3-7952B3?logo=bootstrap&logoColor=white)
![xUnit](https://img.shields.io/badge/Tests-xUnit-5E1F87)
![Azure](https://img.shields.io/badge/Deploy-Azure%20App%20Service-0078D4)
 
**[🌐 Ver la aplicación desplegada](https://projecthub-jc-a7cqdgd3hnfqbhew.westus3-01.azurewebsites.net)**
 
</div>
-----
##  Descripción general
 
**ProjectHub** es una aplicación web desarrollada con **ASP.NET Core MVC sobre .NET 10** y **SQL Server**. Permite:
 
- 📁 Organizar **proyectos** y seguir su porcentaje de avance.
- ✅ Administrar **tareas** con prioridad, estado y fechas límite.
- 👤 **Asignar responsables** a cada tarea.
- 🏷️ Clasificar tareas con **etiquetas** personalizadas.
- 🔐 Gestionar **usuarios por roles** (`Administrador` y `Usuario`).
- 📊 Ver métricas de avance en tiempo real en un **Dashboard**.
---
 

## 1. Módulos del Sistema

### 1.1. Autenticación, Perfil y Usuarios
- Registro de nuevos usuarios (asignación automática del rol `Usuario` mediante transacción).
- Inicio y cierre de sesión con autenticación basada en cookies seguras.
- Gestión de perfil de usuario con actualización de contraseña (`/Account/Profile`).
- Control de acceso y vista de acceso denegado (`/Account/AccessDenied`).
- Política de contraseñas: mínimo 6 caracteres con al menos una mayúscula, una minúscula, un número y un símbolo. Tras 5 intentos fallidos la cuenta se bloquea temporalmente.

### 1.2. Gestión de Roles y Administración
- Sembrado automático al inicio de la aplicación (`IdentityRoleSeeder`) de los dos roles del sistema:
  - **`Administrador`**: Acceso al módulo administrativo (`/Administration/Users`) para consultar usuarios registrados y gestionar sus roles, con reglas de negocio que impiden revocar el propio rol de administrador o dejar al sistema sin al menos un administrador activo. Al cambiar el rol de un usuario, sus sesiones abiertas se invalidan de inmediato y debe volver a iniciar sesión.
  - **`Usuario`**: Gestión completa de sus propios proyectos, tareas, etiquetas y actualización de estado en las tareas que le hayan sido asignadas.

### 1.3. Gestión de Proyectos
- Creación, consulta, edición y eliminación (CRUD) de proyectos aislados por propietario (`OwnerId`).
- Búsqueda por nombre y filtrado por estado (`Activo`, `Completado`, `Archivado`).
- Cálculo automático del porcentaje de progreso y conteo de tareas completadas vs. totales.

### 1.4. Gestión de Tareas
- CRUD completo de tareas asociadas a proyectos del usuario.
- Asignación de responsables (`Assignee`) escribiendo el **correo exacto** de un usuario registrado (no se muestra la lista de usuarios); el campo vacío deja la tarea sin asignar.
- Niveles de prioridad (`Baja`, `Media`, `Alta`) y estados (`Pendiente`, `En progreso`, `Completada` con registro automático de `CompletedAtUtc`).
- Control de fechas de inicio y fechas límite (`StartDate` y `DueDate`).
- Filtros combinados por proyecto, etiqueta, estado, prioridad y búsqueda por texto.
- Bandeja dedicada **"Mis tareas"** (`/Tasks/MyAssigned`) para que cualquier usuario consulte las tareas asignadas a su cuenta y actualice su estado de avance.

### 1.5. Gestión de Etiquetas
- CRUD de etiquetas personalizadas por usuario con restricción e índice único `(OwnerId, Name)` para evitar duplicados.
- Clasificación de tareas mediante relación muchos a muchos (`TaskTag`) y filtrado de tareas por etiqueta.

### 1.6. Dashboard
- Panel principal (`/Home/Index`) con indicadores en tiempo real:
  - Total de proyectos y proyectos activos.
  - Total de tareas, tareas pendientes, en progreso, completadas y **tareas vencidas**.
  - Barra de progreso global de tareas completadas.
  - Lista de las próximas 5 tareas por vencer.
  - Tarjetas de progreso individual por cada proyecto.

---

## 2. Stack Tecnológico

| Componente | Tecnología / Versión |
| :--- | :--- |
| **IDE recomendado** | Visual Studio 2022 / 2026 |
| **Framework Backend** | .NET 10 (`net10.0`) |
| **Arquitectura** | ASP.NET Core MVC (Controladores, Servicios, Modelos/DTOs y Vistas Razor) |
| **Motor de Base de Datos** | Microsoft SQL Server (Local / SSMS 2022 / Azure SQL Database) |
| **ORM** | Entity Framework Core 10 (`10.0.12`) |
| **Enfoque y Versionado de BD** | Code First + EF Core Migrations (`Data/Configurations` y `Data/Migrations`) |
| **Mapeo de Objetos** | AutoMapper (`15.1.4`) con perfiles y proyecciones `.ProjectTo<TDto>()` |
| **Validaciones** | Data Annotations + validaciones personalizadas con `IValidatableObject` |
| **Seguridad y Autenticación** | ASP.NET Core Identity + Roles (`Administrador`, `Usuario`) + Cookies HTTP-Only |
| **Motor de Vistas** | Razor Views (`.cshtml`) y vistas parciales reutilizables |
| **Frontend** | HTML5, CSS3, JavaScript, Bootstrap `5.3.3` y jQuery `3.7.1` |
| **Consultas de Datos** | LINQ (Language Integrated Query) sobre EF Core |
| **Pruebas Automatizadas** | xUnit `2.9.3`, EF Core InMemory y `Microsoft.AspNetCore.Mvc.Testing` (SQLite E2E) |
| **Nube (Despliegue)** | Microsoft Azure (Azure App Service + Azure SQL Database) |

---

## 3. Arquitectura del Sistema y Buenas Prácticas Aplicadas

La solución está organizada en dos proyectos principales dentro de `ProjectHub.slnx`:

```text
ProjectHub/
├── ProjectHub.Web/                 # Aplicación principal ASP.NET Core MVC (.NET 10)
│   ├── Controllers/                # Controladores MVC (Account, Administration, Home, Projects, Tasks, Tags)
│   ├── Data/
│   │   ├── ApplicationDbContext.cs # Contexto EF Core + ASP.NET Core Identity
│   │   ├── Configurations/         # Configuraciones Fluent API (IEntityTypeConfiguration)
│   │   └── Migrations/             # Migraciones Code First de Identity y entidades de negocio
│   ├── Mapping/                    # Perfiles de AutoMapper (Project, Task, Tag)
│   ├── Models/
│   │   ├── Entities/               # Entidades de dominio (Project, TaskItem, Tag, TaskTag y Enums)
│   │   ├── DTOs/                   # Objetos de transferencia de datos por módulo
│   │   ├── ProgressCalculator.cs   # Cálculo centralizado de porcentaje de avance
│   │   └── *ViewModel.cs           # Modelos de vista para autenticación, perfil y errores
│   ├── Presentation/               # Extensiones de visualización y estilos de enums (EnumDisplayExtensions)
│   ├── Security/                   # Roles, seeder inicial, PasswordRules, SecurityHeaders, RequestLimits y errores en español
│   ├── Services/                   # Capa de lógica de negocio y consultas LINQ por módulo
│   ├── Time/                       # Reloj de aplicación con zona horaria America/Lima (AppClock)
│   ├── Views/                      # Vistas Razor (.cshtml) por controlador y páginas de estado HTTP
│   └── wwwroot/                    # Recursos estáticos (Bootstrap, CSS, JS y validation-es.js)
│
└── ProjectHub.Tests/               # Suite de pruebas automatizadas (Models, Services y EndToEnd HTTP)
```

### Modelo de Base de Datos (Tablas y Relaciones)

La base de datos en **SQL Server** se genera mediante **EF Core Code First** y combina las tablas estándar de **ASP.NET Core Identity** (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, etc.) con 4 tablas de negocio:

```mermaid
erDiagram
    AspNetUsers ||--o{ Projects : "es propietario (OwnerId)"
    AspNetUsers ||--o{ Tasks : "responsable (AssigneeId)"
    AspNetUsers ||--o{ Tags : "crea (OwnerId)"
    Projects ||--o{ Tasks : "contiene (ProjectId)"
    Tasks ||--o{ TaskTags : "tiene"
    Tags ||--o{ TaskTags : "clasifica"

    AspNetUsers {
        nvarchar Id PK
        nvarchar UserName
        nvarchar Email
    }

    Projects {
        int Id PK
        nvarchar Name
        nvarchar Description
        date StartDate
        date DueDate
        int Status
        datetimeoffset CreatedAtUtc
        nvarchar OwnerId FK
    }

    Tasks {
        int Id PK
        nvarchar Title
        nvarchar Description
        date StartDate
        date DueDate
        int Status
        int Priority
        datetimeoffset CreatedAtUtc
        datetimeoffset CompletedAtUtc
        int ProjectId FK
        nvarchar AssigneeId FK
    }

    Tags {
        int Id PK
        nvarchar Name
        nvarchar OwnerId FK
        datetimeoffset CreatedAtUtc
    }

    TaskTags {
        int TaskId PK,FK
        int TagId PK,FK
    }
```

- **Proyectos (`Projects`) -> Tareas (`Tasks`):** relación **1:N** con borrado en cascada (`Cascade`). Si se elimina un proyecto, se eliminan sus tareas asociadas.
- **Usuarios (`AspNetUsers`) -> Proyectos / Etiquetas:** relación **1:N** con borrado restringido (`Restrict`) mediante `OwnerId` para aislar los datos por propietario.
- **Usuarios (`AspNetUsers`) -> Tareas (`Tasks`):** relación **1:N opcional** mediante `AssigneeId` con comportamiento `SetNull` (una tarea puede quedar sin asignar).
- **Tareas (`Tasks`) <-> Etiquetas (`Tags`):** relación **N:M** resuelta mediante la tabla intermedia `TaskTags` con clave primaria compuesta `(TaskId, TagId)` y borrado en cascada (`Cascade`).
- **Índices y restricciones clave:** índice único `(OwnerId, Name)` en `Tags` para impedir etiquetas duplicadas por usuario, además de índices compuestos en `Projects` (`OwnerId, Status`, `DueDate`) y `Tasks` (`ProjectId, Status`, `ProjectId, DueDate`, `AssigneeId, Status`).

### Conceptos Técnicos Clave
1. **Entity Framework Core (Code First) y Consultas LINQ:** Definición de entidades en C#, relaciones con borrado controlado (`Restrict`, `Cascade`, `SetNull`), índices compuestos para optimizar búsquedas y consultas LINQ asíncronas con `AsNoTracking()` para lecturas de alto rendimiento.
2. **DTOs y AutoMapper:** Los controladores y las vistas no exponen directamente las entidades de base de datos; trabajan con DTOs (`ProjectFormDto`, `ProjectListDto`, `TaskFormDto`, `TaskListDto`, `TagFormDto`, `DashboardDto`, etc.) transformados mediante AutoMapper.
3. **Data Annotations:** Validaciones declarativas (`[Required]`, `[StringLength]`, `[Range]`, `[EmailAddress]`, `[Compare]`, `[EnumDataType]`) complementadas con validación cruzada de fechas (`DueDate >= StartDate`) mediante `IValidatableObject`.
4. **Autenticación, Roles y Seguridad:** Protección de rutas mediante `[Authorize]` y `[Authorize(Roles = "Administrador")]`, tokens `[ValidateAntiForgeryToken]` en todos los formularios `POST`, y aislamiento estricto de datos por usuario (`OwnerId` / `AssigneeId`).
5. **Variables de Entorno y Secretos:** Los archivos `appsettings.json` no contienen credenciales ni cadenas de conexión expuestas. Se utiliza **User Secrets** en desarrollo local y variables de entorno en el servidor de despliegue (ver [Variables de entorno](#variables-de-entorno)).
6. **Endurecimiento:** cabeceras de seguridad (CSP, `X-Frame-Options`, `X-Content-Type-Options`, `Referrer-Policy`), hosts permitidos y límite de peticiones por minuto: 20 por dirección IP en inicio de sesión, registro y cambio de contraseña, y 30 por usuario al crear o editar tareas. Si agregas scripts, ponlos en archivos de `wwwroot`: la CSP bloquea los scripts en línea.
7. **Fechas, errores y registro:** "hoy" (fechas por defecto y tareas vencidas) se calcula en la zona horaria `America/Lima`; las marcas de tiempo se guardan en UTC. Las páginas 404, 400 y 429 se muestran en español. El log registra registros de cuenta, accesos rechazados, cambios de contraseña y de rol (con identificadores, sin correos ni contraseñas) y los fallos de base de datos al arrancar. La conexión a SQL Server reintenta ante fallos transitorios.

---

## 4. Guía Rápida para Desarrolladores (Ejecución en Local)

Sigue estos pasos breves para levantar el proyecto en tu máquina local:

### Requisitos previos
- **.NET 10 SDK** instalado (`dotnet --version`).
- **SQL Server** (Express, Developer o LocalDB) y opcionalmente **SQL Server Management Studio (SSMS 2022)**.
- **Visual Studio 2022 / 2026** (con la carga de trabajo de *ASP.NET y desarrollo web*).

### Paso 1: Clonar el repositorio
```bash
git clone <URL_DEL_REPOSITORIO>
cd ProjectHub
```

### Paso 2: Configurar la cadena de conexión local (User Secrets)
El proyecto lee la cadena `DefaultConnection` desde **User Secrets** para no subir contraseñas ni nombres de servidor locales a GitHub. Ejecuta este comando dentro de la carpeta del proyecto (ajustando `Server=` al nombre de tu instancia de SQL Server en SSMS 2022, por ejemplo `localhost`, `.\SQLEXPRESS` o `(localdb)\mssqllocaldb`):

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=ProjectHubDb;Trusted_Connection=True;TrustServerCertificate=True" --project ProjectHub.Web
```

### Variables de entorno
ASP.NET Core lee las variables de entorno automáticamente; en sus nombres, el doble guion bajo (`__`) equivale a `:`. En local no necesitas definirlas si usas User Secrets. Si defines una, tiene prioridad sobre User Secrets. El proyecto **no** lee archivos `.env`.

| Variable | ¿Obligatoria? | Descripción |
| :--- | :--- | :--- |
| `ConnectionStrings__DefaultConnection` | Sí en el servidor | Cadena de conexión a SQL Server. En local equivale al User Secret del paso 2. |
| `ASPNETCORE_ENVIRONMENT` | No | `Development` en local (lo define `launchSettings.json`). Si no se define, se asume `Production`, donde User Secrets no se carga. |
| `AutoMapper__LicenseKey` | No | Clave de licencia de AutoMapper, solo si el equipo tiene una. |
| `AllowedHosts` | Sí en el servidor | Dominios que acepta la aplicación, separados por `;`. Por defecto solo `localhost;127.0.0.1;[::1]`; sin configurar el dominio público, el servidor responde 400. |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | Recomendada detrás de un proxy | Con `true`, la aplicación recibe la IP y el protocolo reales del visitante. Sin ello, el límite por IP se compartiría entre todos los visitantes. Úsala solo si la aplicación está detrás de un proxy de confianza. |
| `App__TimeZone` | No | Zona horaria para calcular "hoy". Por defecto `America/Lima`. |
| `RateLimiting__AuthenticationPerMinute` | No | Límite por IP en las acciones de cuenta (20). |
| `RateLimiting__TaskWritesPerMinute` | No | Límite por usuario al crear o editar tareas (30). |

No subas a Git valores reales de cadenas de conexión ni claves.

### Paso 3: Crear la base de datos y las tablas (Migraciones)
Como el proyecto utiliza **Code First con Migraciones**, **no necesitas crear las tablas manualmente**. Ejecuta el siguiente comando para que Entity Framework Core cree la base de datos `ProjectHubDb` y todas sus tablas automáticamente en tu SQL Server:

```bash
dotnet ef database update --project ProjectHub.Web
```
*(O desde la **Consola del Administrador de Paquetes** en Visual Studio ejecutando: `Update-Database`)*.

### Paso 4: Ejecutar la aplicación
Puedes presionar **F5** en Visual Studio o ejecutar por terminal:

```bash
dotnet run --project ProjectHub.Web
```
Al arrancar por primera vez, el sistema creará automáticamente los roles `Administrador` y `Usuario` en la tabla `AspNetRoles`.

### Paso 5 (Opcional): Asignarte el rol de Administrador en SSMS 2022
Todo usuario que se registra desde la web (`/Account/Register`) recibe por defecto el rol `Usuario`. Si necesitas probar el módulo de **Administración** (`/Administration/Users`) en tu entorno local:
1. Regístrate normalmente en la aplicación web con tu correo.
2. Abre **SQL Server Management Studio 2022 (SSMS)**, conéctate a tu base de datos `ProjectHubDb` y ejecuta este script reemplazando tu correo:

```sql
USE ProjectHubDb;
GO

DECLARE @UserId NVARCHAR(450) = (SELECT Id FROM AspNetUsers WHERE Email = 'tu-correo@ejemplo.com');
DECLARE @AdminRoleId NVARCHAR(450) = (SELECT Id FROM AspNetRoles WHERE Name = 'Administrador');
DECLARE @UserRoleId NVARCHAR(450) = (SELECT Id FROM AspNetRoles WHERE Name = 'Usuario');

DELETE FROM AspNetUserRoles WHERE UserId = @UserId AND RoleId = @UserRoleId;
INSERT INTO AspNetUserRoles (UserId, RoleId) VALUES (@UserId, @AdminRoleId);
GO
```
*(Cierra sesión y vuelve a iniciar sesión en la web para que se actualice tu cookie con el rol de **Administrador**).*

### Ejecutar las pruebas automatizadas (Opcional)
Para verificar que todos los módulos y pruebas End-to-End funcionan correctamente:
```bash
dotnet test
```

