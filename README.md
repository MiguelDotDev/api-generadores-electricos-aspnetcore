# API ASP.NET Core MVC para Consulta de Generadores Eléctricos

API REST desarrollada con ASP.NET Core MVC para consultar información operativa de generadores eléctricos de emergencia instalados en una bodega de Liverpool. El sistema administra el catálogo de subestaciones y generadores, recibe lecturas de los equipos y expone la lectura más reciente registrada para cada generador, incluyendo parámetros eléctricos y de operación como voltajes, corrientes, frecuencia, potencia, temperatura, presión de aceite, nivel de combustible, voltaje de batería, número de arranques y velocidad.

La API está construida sobre .NET 9, utiliza Entity Framework Core con SQL Server como mecanismo de persistencia y expone sus endpoints mediante controladores MVC con respuestas JSON.

> **Alcance de la lectura de los equipos.** El repositorio no contiene un driver industrial, un cliente HTTP, un protocolo de comunicación ni una tarea periódica que consulte directamente los generadores. Las lecturas se reciben mediante `POST /api/DatosGeneradores` y se almacenan en la base de datos; la API las devuelve bajo demanda. La captura o adquisición de los datos en campo corresponde a un sistema externo que no forma parte de este repositorio.

## Contenido

- [Características de esta API](#características-de-esta-api)
- [Estructura del proyecto](#estructura-del-proyecto)
- [Flujo de funcionamiento](#flujo-de-funcionamiento)
- [Lectura y procesamiento de la información de los generadores](#lectura-y-procesamiento-de-la-información-de-los-generadores)
- [Base de datos o fuente de datos](#base-de-datos-o-fuente-de-datos)
- [Tecnologías utilizadas](#tecnologías-utilizadas)
- [Endpoints principales](#endpoints-principales)
- [¿Cómo probar el proyecto?](#cómo-probar-el-proyecto)
- [Configuración](#configuración)
- [Limitaciones y dependencias](#limitaciones-y-dependencias)

## Características de esta API

### Arquitectura MVC por capas

El proyecto sigue el patrón **MVC** de ASP.NET Core para la exposición de la API y organiza el código en capas con responsabilidades diferenciadas:

| Capa | Componentes | Responsabilidad |
| --- | --- | --- |
| Presentación / HTTP | `Controllers/` | Recibir solicitudes, enlazar parámetros, invocar servicios y devolver respuestas HTTP con `Ok(...)`. |
| Contratos de servicio | `Infraestructure/` | Declarar las interfaces `ISubestacionService`, `IGeneradoresService` e `IDatosGeneradorService`. |
| Lógica de aplicación y acceso a datos | `Services/` | Implementar las operaciones, consultar y escribir en la base de datos mediante `ApplicationDbContext`. |
| Persistencia y modelo de datos | `Data/` | Definir el `DbContext` y las entidades `Subestaciones`, `Generadores` y `DatosGeneradores`. |
| Transporte de datos | `Models/` | Definir los DTO `GeneradorDTO` y `DatosGeneradorDTO`. |

No se utilizan vistas Razor ni respuestas HTML: los controladores heredan de `ControllerBase`, están decorados con `[ApiController]` y `[Route("api/[controller]")]`, y devuelven objetos serializados como JSON.

`Program.cs` actúa como **composition root**: registra los controladores, el contexto de EF Core, Swagger, la política CORS y las implementaciones de los servicios. Los controladores reciben sus dependencias por constructor y solo conocen las interfaces, no las clases concretas.

#### Flujo de una petición

1. La solicitud llega a un controlador (`SubestacionesController`, `GeneradoresController` o `DatosGeneradoresController`) según la ruta `api/[controller]`.
2. El model binding de ASP.NET Core enlaza los parámetros de consulta (`SubId`, `Id`) o el cuerpo JSON (`GeneradorDTO`, `DatosGeneradorDTO`).
3. El controlador delega la operación al servicio inyectado (`ISubestacionService`, `IGeneradoresService` o `IDatosGeneradorService`).
4. El servicio utiliza `ApplicationDbContext` para consultar o escribir en SQL Server mediante EF Core.
5. El servicio devuelve entidades, DTO o un valor booleano; el controlador responde con `Ok(resultado)` (HTTP 200) o deja propagar la excepción si la base de datos no está disponible.

### Patrones de diseño y mecanismos confirmados

| Patrón o mecanismo | Dónde se observa | Función |
| --- | --- | --- |
| **MVC** | `Controllers/*Controller.cs` | Separa la recepción de solicitudes HTTP de la lógica de consulta y persistencia. |
| **Service Layer** | `Infraestructure/` y `Services/` | Encapsula las operaciones de la aplicación detrás de interfaces y evita que los controladores accedan directamente a EF Core. |
| **Inyección de dependencias** | `Program.cs` | Registra `AddDbContext<ApplicationDbContext>`, `AddScoped<ISubestacionService, SubestacionServices>()`, `AddScoped<IGeneradoresService, GeneradoresService>()` y `AddScoped<IDatosGeneradorService, DatosGeneradorService>()`. Las dependencias se reciben por constructor. |
| **DTO** | `Models/GeneradorDTO.cs`, `Models/DatosGeneradorDTO.cs` | Definen la forma de los datos de entrada y salida de generadores y lecturas. El mapeo entre DTO y entidades es manual, dentro de los servicios. |
| **Programación asíncrona** | Servicios y controladores | Se usan `Task<T>`, `async`/`await`, `SaveChangesAsync`, `ToListAsync`, `CommitAsync` y `RollbackAsync` para las operaciones de base de datos. |
| **Transacciones explícitas** | `GeneradoresService.Create` y `DatosGeneradorService.Create` | Abren una transacción con `Database.BeginTransaction()`, confirman con `CommitAsync()` y revierten con `RollbackAsync()` según el resultado. |

**Patrones que no están implementados en este repositorio:** no existe una capa de repositorios (`Repository`) ni una abstracción de unidad de trabajo; los servicios usan `ApplicationDbContext` directamente. Tampoco se encontraron implementaciones de `Factory`, `Strategy`, `Singleton`, `Adapter`, CQRS/MediatR, AutoMapper, FluentValidation, tareas en segundo plano (`BackgroundService`/`IHostedService`), SignalR ni WebSockets. El uso de interfaces e inyección de dependencias corresponde al contenedor nativo de ASP.NET Core y al patrón Service Layer, no a una implementación de Repository.

### Persistencia con Entity Framework Core

`ApplicationDbContext` expone tres `DbSet`:

- `Subestaciones`
- `Generadores`
- `DatosGeneradores`

La aplicación utiliza el proveedor `Microsoft.EntityFrameworkCore.SqlServer` y la cadena de conexión `DefaultConnection`. El esquema se generó con migraciones de EF Core; la migración `InitialCreate` crea las tres tablas, sus claves primarias, las claves foráneas y los índices `IX_Generadores_SubestacionId` e `IX_DatosGeneradores_GeneradorId`, con borrado en cascada.

En `SubestacionesController` se devuelve directamente la entidad `Subestaciones`; en los demás casos se proyectan DTO. No hay repositorios ni consultas en los controladores.

### Consulta de la última lectura

`DatosGeneradorService.ObtenerDatosGenerador` filtra `DatosGeneradores` por `GeneradorId`, ordena de forma descendente por `HoraFechaConsulta` y devuelve el primer registro mediante `FirstOrDefault`. Es decir, la API expone **solo la lectura más reciente** de un generador; no existe un endpoint de histórico, paginación ni consulta por rango de fechas.

La marca temporal `HoraFechaConsulta` se toma del valor enviado por el cliente en el `POST`; el servidor no la genera ni la sobrescribe.

### Ejecución asíncrona y manejo de errores

- Los métodos de servicio devuelven `Task<bool>` o `Task<T>` y usan operaciones asíncronas de EF Core.
- `GeneradoresService.ObtenerGeneradoresConSubestacionId` está declarado como `async`, pero ejecuta la consulta con `ToList()` síncrono al final de la proyección, por lo que no libera el hilo durante la materialización.
- `SubestacionServices.ObtenerSubestaciones` sí usa `ToListAsync`.
- En los métodos `Create`, la transacción se abre antes del bloque `try`; si falla la conexión en ese punto, la excepción se propaga.
- Dentro del `try`, cualquier excepción se descarta (`_ = ex;`), se revierte la transacción y se devuelve `false`. El controlador responde `200 OK` con el valor booleano; no se registra el error ni se devuelve un código HTTP de error.
- Las consultas `GET` no tienen manejo de excepciones: si SQL Server no está disponible, la excepción se propaga y ASP.NET Core devuelve un error HTTP 500.
- No hay validación explícita de los DTO, filtros globales de excepción, `ProblemDetails` ni middleware personalizado de errores.

### Documentación OpenAPI y CORS

- Swagger está habilitado con `AddSwaggerGen()`, `UseSwagger()` y `UseSwaggerUI()` para **todos los entornos** en los que se ejecute la aplicación. La interfaz está disponible en `/swagger` y el documento OpenAPI en `/swagger/v1/swagger.json`.
- Se registra y aplica la política CORS `MiPoliticaCors`, que permite cualquier origen, método y encabezado (`AllowAnyOrigin`, `AllowAnyMethod`, `AllowAnyHeader`).
- No se configuró autenticación ni autorización. Aunque `Program.cs` llama a `UseAuthorization()`, no existe `AddAuthorization()` con políticas ni atributos `[Authorize]`; los endpoints son públicos.

### Otras características

- Redirección HTTPS mediante `app.UseHttpsRedirection()`.
- Serialización JSON con el formateador de ASP.NET Core y nombres de propiedad en formato camelCase por convención.
- Soporte de contenedores: `Dockerfile` multi-etapa y `docker-compose.yml` con la API y SQL Server 2022.

## Estructura del proyecto

```text
api-generadores-electricos-aspnetcore/
├── APIGeneradoresLiverpool.slnx
├── README.md
├── .dockerignore
├── .gitignore
└── APIGeneradoresLiverpool/
    ├── Controllers/
    │   ├── SubestacionesController.cs
    │   ├── GeneradoresController.cs
    │   └── DatosGeneradoresController.cs
    ├── Infraestructure/
    │   ├── ISubestacionService.cs
    │   ├── IGeneradoresService.cs
    │   └── IDatosGeneradorService.cs
    ├── Services/
    │   ├── SubestacionServices.cs
    │   ├── GeneradoresService.cs
    │   └── DatosGeneradorService.cs
    ├── Data/
    │   ├── ApplicationDbContext.cs
    │   └── Modelos/
    │       ├── Subestaciones.cs
    │       ├── Generadores.cs
    │       └── DatosGeneradores.cs
    ├── Models/
    │   ├── GeneradorDTO.cs
    │   └── DatosGeneradorDTO.cs
    ├── Migrations/
    │   ├── 20260825023121_InitialCreate.cs
    │   ├── 20260825023121_InitialCreate.Designer.cs
    │   └── ApplicationDbContextModelSnapshot.cs
    ├── Wrapper/
    │   └── ResponseWrapper.cs
    ├── Properties/
    │   └── launchSettings.json
    ├── Program.cs
    ├── appsettings.json
    ├── appsettings.Development.json
    ├── APIGeneradoresLiverpool.csproj
    ├── APIGeneradoresLiverpool.http
    ├── Dockerfile
    └── docker-compose.yml
```

Responsabilidades de los componentes principales:

- **`Controllers/`**: define los cinco endpoints de la API. No contiene lógica de negocio ni acceso a datos.
- **`Infraestructure/`**: contiene las interfaces que abstraen los servicios y que son inyectadas en los controladores.
- **`Services/`**: implementa las consultas y altas de subestaciones, generadores y lecturas. Es la capa que conoce EF Core.
- **`Data/`**: contiene `ApplicationDbContext` y las entidades del modelo relacional.
- **`Models/`**: contiene los DTO usados en las solicitudes y respuestas de generadores y datos de generadores.
- **`Migrations/`**: contiene la migración inicial y el snapshot del modelo que definen el esquema de SQL Server.
- **`Program.cs`**: configura servicios, middleware y el pipeline HTTP.
- **`appsettings.json`**: configura el logging y la cadena de conexión `DefaultConnection`, que se distribuye vacía.
- **`Dockerfile` y `docker-compose.yml`**: definen la imagen de la API y el entorno con SQL Server.

Archivos presentes pero no utilizados por la aplicación:

- `Wrapper/ResponseWrapper.cs`: define un envoltorio genérico de respuesta que no se referencia en ningún controlador ni servicio.
- `WeatherForecast.cs`: modelo de ejemplo de la plantilla original, sin uso.
- `APIGeneradoresLiverpool.http`: archivo de pruebas de Visual Studio que apunta a `/weatherforecast`, una ruta que no existe en esta API.

## Flujo de funcionamiento

El origen real de las lecturas es una aplicación o sistema externo que envía los datos a la API. Ese componente de adquisición no está incluido en el repositorio.

```mermaid
flowchart LR
    A["Sistema externo de adquisición<br/>(no incluido en el repositorio)"] -->|"POST /api/DatosGeneradores"| B["DatosGeneradoresController"]
    B --> C["DatosGeneradorService"]
    C --> D["ApplicationDbContext<br/>(EF Core)"]
    D --> E[("SQL Server")]

    F["Cliente / aplicación consumidora"] -->|"GET /api/DatosGeneradores?Id=..."| B
    F -->|"GET /api/Subestaciones"| G["SubestacionesController"]
    F -->|"GET /api/Generadores?SubId=..."| H["GeneradoresController"]

    G --> I["SubestacionServices"]
    H --> J["GeneradoresService"]
    I --> D
    J --> D
    E --> D
```

1. Un sistema externo envía una lectura con todos sus parámetros mediante `POST /api/DatosGeneradores`.
2. `DatosGeneradoresController.Crear` recibe el `DatosGeneradorDTO` y llama a `IDatosGeneradorService.Create`.
3. `DatosGeneradorService` abre una transacción, agrega una entidad `DatosGeneradores`, guarda con `SaveChangesAsync` y confirma o revierte la transacción.
4. La lectura queda almacenada en la tabla `DatosGeneradores`, asociada a un generador existente.
5. Un cliente consulta `GET /api/DatosGeneradores?Id={generadorId}`; el servicio obtiene el registro con la `HoraFechaConsulta` más reciente y lo proyecta a `DatosGeneradorDTO`.
6. El controlador responde `200 OK` con el DTO. Si no hay lecturas para ese generador, el cuerpo de la respuesta es `null`.
7. Las consultas de catálogo (`GET /api/Subestaciones` y `GET /api/Generadores?SubId={id}`) leen las tablas correspondientes y devuelven, respectivamente, entidades `Subestaciones` y una lista de `GeneradorDTO`.

No existen procesos de sondeo, temporizadores, colas, WebSockets ni notificaciones push. La "actualización" de la información ocurre únicamente cuando un cliente externo invoca el `POST`; la API no programa ni verifica esa frecuencia.

## Lectura y procesamiento de la información de los generadores

### Propósito funcional

La API permite consultar el estado operativo registrado de los generadores eléctricos de emergencia de la instalación: su ubicación lógica dentro de una subestación, sus datos de identificación y la última lectura disponible de variables eléctricas y mecánicas. Está orientada a la consulta de información, no al control de los equipos.

### Origen de los datos

En el código, el único origen de las lecturas es el endpoint `POST /api/DatosGeneradores`, que persiste el cuerpo recibido. No se encontró:

- comunicación directa con generadores, PLC, controladores o pasarelas;
- uso de protocolos industriales (Modbus, OPC UA, SNMP u otros);
- clientes HTTP hacia un servicio externo;
- librerías de fabricantes ni modelos de equipos;
- tareas programadas o servicios en segundo plano que consulten los equipos.

Por lo tanto, el protocolo, el fabricante, el modelo y el mecanismo de adquisición **no están documentados en este repositorio**.

### Datos que registra

`DatosGeneradores` y `DatosGeneradorDTO` contienen los siguientes campos:

| Grupo | Campos | Descripción |
| --- | --- | --- |
| Identificación y tiempo | `GeneradorId` / `Generador_Id`, `HoraFechaConsulta` | Generador asociado y fecha/hora de la consulta reportada por el cliente. |
| Operación | `NumArranques`, `Velocidad`, `Temperatura`, `PresionAceite` | Número de arranques, velocidad, temperatura y presión de aceite. |
| Eléctricas | `Frequencia`, `VoltajeAV`, `VoltajeVC`, `VoltajeCA`, `CorrienteA`, `CorrienteB`, `CorrienteC`, `KW`, `KVA`, `FP` | Frecuencia, voltajes, corrientes por fase, potencia activa, potencia aparente y factor de potencia. |
| Alimentación | `VoltajeBateria`, `NivelCombustible` | Voltaje de la batería y nivel de combustible. |

El código no define unidades de medida, escalas, rangos válidos ni interpretación de los nombres `VoltajeAV`, `VoltajeVC` y `VoltajeCA`; esos aspectos no están documentados en el repositorio.

### Cómo se procesan los datos

El procesamiento es mínimo:

1. ASP.NET Core deserializa el JSON en `DatosGeneradorDTO`.
2. `DatosGeneradorService.Create` copia cada propiedad a una nueva entidad `DatosGeneradores`, incluyendo `GeneradorId` y `HoraFechaConsulta` tal como llegan.
3. No hay conversión de unidades, cálculo de valores derivados, validación de rangos, deduplicación ni agregación.
4. La lectura se guarda en SQL Server.
5. En la consulta, el DTO se construye proyectando las columnas de la entidad; tampoco se transforman los valores.

### Actualización de la información

No hay una frecuencia de actualización definida por la API. Cada `POST` agrega un nuevo registro, y el `GET` devuelve el de mayor `HoraFechaConsulta`. La cadencia depende completamente del sistema que invoca el `POST`; no está documentada en el repositorio.

### Comportamiento ante indisponibilidad de la fuente

- **Sin datos para un generador:** `ObtenerDatosGenerador` devuelve `null` y el controlador responde `200 OK` con cuerpo `null`. No se devuelve `404`.
- **Base de datos no disponible en una consulta `GET`:** la excepción se propaga y la respuesta es HTTP 500.
- **Base de datos no disponible en un `POST`:** si el fallo ocurre al abrir la transacción, la excepción se propaga (HTTP 500); si ocurre dentro del bloque `try`, se revierte la transacción, se descarta la excepción y se responde `200 OK` con `false`.
- **Generador inexistente en un `POST` de lectura:** la clave foránea de la base de datos rechaza la inserción; el error se captura dentro del `try` y la respuesta es `200 OK` con `false`.
- **Fuente de adquisición caída:** la API no lo detecta ni lo notifica; simplemente deja de recibir lecturas nuevas y seguirá devolviendo la última almacenada.

## Base de datos o fuente de datos

La API no se conecta a los generadores: su fuente de datos efectiva es una base de datos **SQL Server** accedida mediante **Entity Framework Core 9** (`Microsoft.EntityFrameworkCore.SqlServer`). El nombre de la base de datos configurado en los ejemplos del repositorio es `GeneradoresLiverpoolDB`.

### Modelo de datos

```mermaid
erDiagram
    Subestaciones ||--o{ Generadores : contiene
    Generadores ||--o{ DatosGeneradores : registra

    Subestaciones {
        int Id PK
        string Nombre
        string Fotografia
    }
    Generadores {
        int Id PK
        string Fotografia
        int SubestacionId FK
        string NombreSAP
        string Nombre
    }
    DatosGeneradores {
        int Id PK
        int GeneradorId FK
        int NumArranques
        float Temperatura
        float VoltajeBateria
        float NivelCombustible
        float PresionAceite
        float Frequencia
        float VoltajeAV
        float VoltajeVC
        float VoltajeCA
        float CorrienteA
        float CorrienteB
        float CorrienteC
        float KW
        float KVA
        float FP
        float Velocidad
        datetime HoraFechaConsulta
    }
```

- `Subestaciones` 1:N `Generadores` mediante `Generadores.SubestacionId` (obligatoria, borrado en cascada).
- `Generadores` 1:N `DatosGeneradores` mediante `DatosGeneradores.GeneradorId` (obligatoria, borrado en cascada).
- `DatosGeneradores` almacena el histórico de lecturas; la API solo expone la más reciente por generador.
- La tabla `DatosGeneradores` no tiene un índice específico sobre `HoraFechaConsulta`; el índice existente es el de la clave foránea `GeneradorId`.
- No hay otras tablas, procedimientos almacenados ni repositorios en el código.

## Tecnologías utilizadas

| Tecnología / dependencia | Versión / evidencia | Uso |
| --- | --- | --- |
| .NET | `net9.0` en el `.csproj` | Framework objetivo de la aplicación. |
| ASP.NET Core MVC | `Microsoft.NET.Sdk.Web`, `AddControllers`, `ControllerBase` | Exposición de la API REST con controladores. |
| Entity Framework Core | `Microsoft.EntityFrameworkCore.SqlServer` 9.0.16 | Acceso a datos y mapeo objeto-relacional. |
| SQL Server | Proveedor SqlServer y `mcr.microsoft.com/mssql/server:2022-latest` en Compose | Motor de base de datos. |
| Swashbuckle.AspNetCore | 9.0.1 | Generación de Swagger UI y del documento OpenAPI. |
| Microsoft.AspNetCore.OpenApi | 9.0.16 | Paquete referenciado; la llamada `AddOpenApi()` está comentada en `Program.cs`. |
| Microsoft.EntityFrameworkCore.Tools | 9.0.16 | Herramientas de migraciones en tiempo de diseño. |
| Docker | `Dockerfile` multi-etapa, imágenes `aspnet:9.0` y `sdk:9.0` | Contenerización de la API. |
| Docker Compose | `docker-compose.yml` | Orquestación de la API y SQL Server 2022. |
| C# | `Nullable` e `ImplicitUsings` habilitados | Lenguaje de implementación. |

No se utilizan librerías de mensajería, protocolos industriales, autenticación, mapeo automático ni pruebas automatizadas.

## Endpoints principales

Todas las rutas se derivan de `[Route("api/[controller]")]`. Los parámetros marcados como query string son obligatorios en la práctica para obtener resultados; si se omiten, toman el valor predeterminado `0` del tipo `int`.

| Método | Ruta | Propósito | Parámetros |
| --- | --- | --- | --- |
| `GET` | `/api/Subestaciones` | Devuelve todas las subestaciones registradas. | Ninguno. |
| `GET` | `/api/Generadores` | Devuelve los generadores de una subestación. | `SubId` (query, `int`): identificador de la subestación. |
| `POST` | `/api/Generadores` | Registra un generador. | Cuerpo JSON con `GeneradorDTO`. |
| `GET` | `/api/DatosGeneradores` | Devuelve la lectura más reciente de un generador. | `Id` (query, `int`): identificador del generador. |
| `POST` | `/api/DatosGeneradores` | Registra una nueva lectura de un generador. | Cuerpo JSON con `DatosGeneradorDTO`. |

### Cuerpo de `POST /api/Generadores`

```json
{
  "fotografia": "referencia-de-fotografia",
  "subestacionId": 1,
  "nombreSAP": "GEN-EJEMPLO-01",
  "nombre": "Generador de ejemplo"
}
```

`Id` es opcional en el DTO y no se utiliza al crear; lo asigna la base de datos.

### Cuerpo de `POST /api/DatosGeneradores`

```json
{
  "generador_Id": 1,
  "numArranques": 0,
  "temperatura": 0,
  "voltajeBateria": 0,
  "nivelCombustible": 0,
  "presionAceite": 0,
  "frequencia": 0,
  "voltajeAV": 0,
  "voltajeVC": 0,
  "voltajeCA": 0,
  "corrienteA": 0,
  "corrienteB": 0,
  "corrienteC": 0,
  "kw": 0,
  "kva": 0,
  "fp": 0,
  "velocidad": 0,
  "horaFechaConsulta": "2026-01-01T00:00:00"
}
```

Los valores anteriores son un ejemplo de estructura, no una lectura real. El enlace JSON no distingue mayúsculas de minúsculas, por lo que también se aceptan los nombres tal como están declarados en el DTO (`Generador_Id`, `NumArranques`, etc.).

### Respuestas

- `POST /api/Generadores` y `POST /api/DatosGeneradores`: `200 OK` con `true` si la operación se guardó y se confirmó, o con `false` si falló dentro de la transacción.
- `GET /api/Subestaciones`: arreglo JSON de entidades `Subestaciones`. La colección de navegación `generadores` se serializa vacía porque no se carga con `Include`.
- `GET /api/Generadores?SubId=...`: arreglo de `GeneradorDTO`; si no hay coincidencias, arreglo vacío. El campo `datos` existe en el DTO, pero la consulta no lo rellena, por lo que se devuelve `null`.
- `GET /api/DatosGeneradores?Id=...`: objeto `DatosGeneradorDTO` o `null` si no hay lecturas para ese generador.

Ejemplo ilustrativo de respuesta de una lectura:

```json
{
  "generador_Id": 1,
  "numArranques": 0,
  "temperatura": 0,
  "voltajeBateria": 0,
  "nivelCombustible": 0,
  "presionAceite": 0,
  "frequencia": 0,
  "voltajeAV": 0,
  "voltajeVC": 0,
  "voltajeCA": 0,
  "corrienteA": 0,
  "corrienteB": 0,
  "corrienteC": 0,
  "kw": 0,
  "kva": 0,
  "fp": 0,
  "velocidad": 0,
  "horaFechaConsulta": "2026-01-01T00:00:00"
}
```

No se definieron requisitos de autenticación, roles ni encabezados especiales para consumir estos endpoints.

## ¿Cómo probar el proyecto?

### Requisitos previos

- **SDK de .NET 9** (el proyecto tiene como objetivo `net9.0`). Tener únicamente un SDK superior no garantiza poder ejecutar la aplicación si no está instalado el runtime de .NET 9 correspondiente.
- **SQL Server** accesible (instancia local, remota o el contenedor definido en `docker-compose.yml`).
- **Docker y Docker Compose** (opcionales, solo para la ejecución con contenedores).
- **Herramienta `dotnet-ef`** (opcional, necesaria para aplicar las migraciones a una base nueva).
- Acceso de red a la base de datos configurada.

No se necesita acceso a los generadores físicos para levantar la API, compilarla ni consultar Swagger. Para obtener lecturas reales sí se requiere que un sistema externo envíe los datos mediante `POST`, o bien insertar registros de prueba en la base de datos. La API no genera lecturas simuladas.

### 1. Configurar la cadena de conexión

`appsettings.json` define `ConnectionStrings:DefaultConnection` vacía. Antes de ejecutar, configura el valor localmente. Puedes usar user secrets, ya que el proyecto incluye un `UserSecretsId`:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<cadena-de-conexion-a-sql-server>" \
  --project APIGeneradoresLiverpool/APIGeneradoresLiverpool.csproj
```

También puedes usar una variable de entorno, sin escribir el valor en el repositorio:

```bash
export ConnectionStrings__DefaultConnection="<cadena-de-conexion-a-sql-server>"
```

La cadena debe apuntar a una base de datos SQL Server válida. No se reproducen aquí credenciales ni valores concretos.

### 2. Crear el esquema con migraciones

En una base de datos nueva es necesario aplicar la migración `InitialCreate`:

```bash
dotnet tool install --global dotnet-ef --version 9.*
dotnet ef database update \
  --project APIGeneradoresLiverpool/APIGeneradoresLiverpool.csproj
```

El comando utiliza la cadena de conexión configurada en el paso anterior. Si la base de datos ya contiene el esquema, este paso puede omitirse.

### 3. Opción A: ejecutar con Docker Compose

El archivo `docker-compose.yml` se encuentra dentro de `APIGeneradoresLiverpool/`; los comandos deben ejecutarse desde ese directorio:

```bash
cd APIGeneradoresLiverpool
docker compose up -d --build
```

El compose levanta dos servicios:

- `api`: construye la imagen con el `Dockerfile` del proyecto y publica los puertos **8080** y **8081**.
- `sqlserver`: contenedor SQL Server 2022, publica el puerto **1433** y conserva los datos en el volumen `sqlserver_data`.

La API escucha por HTTP en `http://localhost:8080`; Swagger queda disponible en `http://localhost:8080/swagger`. El compose **no aplica migraciones automáticamente** y no define *healthchecks*; si la base está recién creada, aplica la migración del paso 2 (con una cadena que apunte a `localhost,1433`) antes de consumir los endpoints de datos. SQL Server puede tardar unos segundos en aceptar conexiones después de iniciar.

Para detener el entorno:

```bash
docker compose down
```

Para eliminar también los datos persistidos:

```bash
docker compose down -v
```

### 4. Opción B: ejecutar directamente con .NET

Desde la raíz del repositorio:

```bash
dotnet restore APIGeneradoresLiverpool/APIGeneradoresLiverpool.csproj
dotnet build APIGeneradoresLiverpool/APIGeneradoresLiverpool.csproj
dotnet run --project APIGeneradoresLiverpool/APIGeneradoresLiverpool.csproj
```

`dotnet run` toma el perfil `http` de `Properties/launchSettings.json`, por lo que la aplicación queda disponible en:

- API: `http://localhost:5120`
- Swagger: `http://localhost:5120/swagger`

Para usar HTTPS, ejecuta el perfil correspondiente:

```bash
dotnet run --project APIGeneradoresLiverpool/APIGeneradoresLiverpool.csproj --launch-profile https
```

En ese caso las direcciones son `https://localhost:7205` y `http://localhost:5120`.

### 5. Probar con Swagger, Postman o `curl`

Swagger está habilitado en todos los entornos. Abre `http://localhost:5120/swagger` (o `http://localhost:8080/swagger` si usas Docker) y prueba los endpoints desde la interfaz. El documento OpenAPI está en `/swagger/v1/swagger.json`.

También puedes usar `curl`:

```bash
# Listar subestaciones
curl http://localhost:5120/api/Subestaciones

# Listar generadores de una subestación
curl "http://localhost:5120/api/Generadores?SubId=1"

# Consultar la última lectura de un generador
curl "http://localhost:5120/api/DatosGeneradores?Id=1"

# Registrar un generador
curl -X POST http://localhost:5120/api/Generadores \
  -H "Content-Type: application/json" \
  -d '{"subestacionId":1,"nombreSAP":"GEN-EJEMPLO-01","nombre":"Generador de ejemplo","fotografia":"referencia"}'

# Registrar una lectura de ejemplo
curl -X POST http://localhost:5120/api/DatosGeneradores \
  -H "Content-Type: application/json" \
  -d '{"generador_Id":1,"numArranques":0,"temperatura":0,"voltajeBateria":0,"nivelCombustible":0,"presionAceite":0,"frequencia":0,"voltajeAV":0,"voltajeVC":0,"voltajeCA":0,"corrienteA":0,"corrienteB":0,"corrienteC":0,"kw":0,"kva":0,"fp":0,"velocidad":0,"horaFechaConsulta":"2026-01-01T00:00:00"}'
```

Los registros enviados con estos ejemplos son datos de prueba, no lecturas de los equipos. Para que el `POST` de una lectura funcione, el `generador_Id` debe existir previamente en la tabla `Generadores`.

### Pruebas automatizadas

El repositorio no incluye proyectos de pruebas unitarias, de integración ni archivos de configuración para ejecutarlas. No existe un comando de `dotnet test` aplicable.

## Configuración

| Clave / parámetro | Ubicación | Uso |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | `appsettings.json` (vacía) / user secrets / variable `ConnectionStrings__DefaultConnection` | Cadena de conexión a SQL Server. Es necesaria para todas las operaciones de datos. |
| `Logging:LogLevel:Default` | `appsettings.json` | Nivel de logging general (`Information`). |
| `Logging:LogLevel:Microsoft.AspNetCore` | `appsettings.json` | Nivel de logging de ASP.NET Core (`Warning`). |
| `ASPNETCORE_ENVIRONMENT` | `Properties/launchSettings.json` | Los perfiles locales establecen `Development`. |
| `applicationUrl` | `Properties/launchSettings.json` | `http://localhost:5120` y `https://localhost:7205` en los perfiles locales. |
| Puertos `8080` / `8081` | `Dockerfile`, `docker-compose.yml`, `launchSettings.json` | Puertos publicados/expuestos para la ejecución en contenedor. |
| `ConnectionStrings__DefaultConnection` | `docker-compose.yml` | Variable de entorno que sobrescribe la cadena de conexión dentro del contenedor de la API. |
| Política CORS `MiPoliticaCors` | `Program.cs` | Definida en código; no es configurable desde `appsettings.json`. |

Notas de seguridad y confidencialidad:

- El repositorio incluye valores de conexión y credenciales de ejemplo en archivos de configuración y en el compose. No se reproducen en este documento y deben sustituirse por secretos locales (user secrets o variables de entorno) antes de cualquier despliegue.
- La API no tiene autenticación ni autorización, y CORS permite cualquier origen. Cualquier cliente con acceso de red puede leer y escribir información; no debe exponerse públicamente sin añadir controles de acceso.
- `appsettings.json` y `docker-compose.yml` no están excluidos por `.gitignore`; si se utilizan credenciales reales, deben mantenerse fuera del control de versiones mediante configuración local.

## Limitaciones y dependencias

- **No hay comunicación directa con los generadores.** El repositorio no implementa protocolos, drivers, clientes ni sondeo. No es posible determinar a partir del código el fabricante, modelo, protocolo ni forma de adquisición de las lecturas.
- **No hay actualización en tiempo real.** La API no usa SignalR, WebSockets, colas ni tareas periódicas. Solo devuelve la última lectura almacenada; la frecuencia depende del sistema externo que invoca el `POST`.
- **Dependencia de SQL Server.** Sin una instancia accesible y el esquema migrado, los endpoints de datos fallan. Swagger y la aplicación pueden iniciarse, pero las consultas devuelven HTTP 500.
- **La cadena de conexión no viene configurada.** Debe establecerse localmente; el valor de `appsettings.json` está vacío.
- **Docker Compose no aplica migraciones.** Hay que ejecutar `dotnet ef database update` (o crear el esquema por otro medio) y esperar a que SQL Server esté listo. Tampoco hay *healthchecks* ni reinicio automático.
- **Sin autenticación ni autorización.** Los cinco endpoints son públicos y CORS está abierto a cualquier origen.
- **Solo se expone la última lectura.** No hay endpoint de histórico, filtros por fecha, paginación ni consultas agregadas.
- **Sin validación de entrada.** No hay anotaciones de validación ni comprobaciones explícitas de rangos o unidades; los errores de base de datos se convierten en `false` o se propagan como HTTP 500.
- **Semántica y unidades no documentadas.** El código no especifica unidades, escalas ni el significado exacto de campos como `VoltajeAV`, `VoltajeVC` y `VoltajeCA`.
- **DTO incompleto en la consulta de generadores.** `GeneradorDTO.Datos` nunca se rellena en `ObtenerGeneradoresConSubestacionId`; siempre se devuelve `null`.
- **Sin pruebas automatizadas.** No hay proyectos ni configuración de pruebas en el repositorio.
- **Elementos heredados de la plantilla.** `WeatherForecast.cs`, `Wrapper/ResponseWrapper.cs` y el archivo `.http` no se utilizan; este último apunta a una ruta inexistente.

Para obtener información real de los equipos se requiere acceso al entorno de la instalación y a la base de datos corporativa, además del sistema externo que alimenta las lecturas. El repositorio, por sí solo, permite compilar, iniciar la API, explorar Swagger y probar los endpoints contra una base de datos propia con datos de prueba.
