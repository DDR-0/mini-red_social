# Evaluación Mini red social: autenticación, permisos y documentación API

EVIDENCIAS EN REPOSITORIO

Este proyecto usa ASP.NET Core MVC (.NET 9), por lo que los equivalentes de la
evaluación Django son autenticación mediante cookie de sesión, políticas de
autorización, grupos basados en la tabla `Roles`, Swagger y ReDoc.

## Configurar el entorno

1. Copiar `.env.example` como `.env` en la raíz del repositorio. La aplicación busca
   el archivo en la carpeta actual y en su carpeta padre.
2. Completar `BootstrapAdmin__Email` y `BootstrapAdmin__Password` con credenciales
   propias; la contraseña debe tener al menos 12 caracteres. Configurar también
   `ConnectionStrings__DefaultConnection` si la instancia SQL Server no coincide
   con la conexión local de `appsettings.json`.
3. Las claves de protección de cookies se guardan en la ruta `DataProtection__KeysPath`
   (por defecto `.keys`). Mantener esa ruta privada y no subir `.env` ni esas claves.
4. Iniciar el proyecto con `dotnet run --launch-profile https`.

Con la base de datos ya creada, al iniciar la app se crea el grupo `Administrador` y
el usuario inicial si las credenciales se configuraron y esa cuenta aún no existe.
Luego se puede iniciar sesión en `/Account/Login` y crear otras cuentas en
**Usuario → Create**. Las contraseñas nuevas se guardan como hashes.

## Autenticación y permisos

Las vistas y la API requieren autenticación. La tabla `Roles` funciona como grupos
y guarda sus permisos: consulta de módulos, escritura, gestión de usuarios, gestión
de grupos y permisos, y acceso a auditoría/historial/snapshots. Se asignan desde
**Grupos y roles → Create/Edit**. La cuenta inicial `Administrador` recibe todos
los permisos; los permisos de cualquier otro grupo se pueden configurar desde esa
pantalla. El permiso de escritura permite también consultar los módulos. Los
cambios de permisos se aplican cuando sus usuarios vuelven a iniciar sesión.

Las solicitudes API no autenticadas reciben HTTP 401 y las no autorizadas HTTP 403.
En MVC, las cuentas sin permiso de escritura solo ven opciones de consulta; las
acciones de crear, editar y eliminar también se protegen en el servidor. Las cuentas
sin permisos administrativos no pueden abrir las rutas de usuarios, grupos,
auditoría, historial ni snapshots, aunque escriban la dirección directamente.
Swagger UI está en `/swagger`, ReDoc en `/redoc` y el documento OpenAPI en
`/swagger/v1/swagger.json`. La documentación describe cada operación CRUD, el
permiso requerido y sus respuestas principales. Inicia sesión en la misma dirección
antes de probar endpoints protegidos desde Swagger.

## Actualizar permisos de grupos en la base de datos

Para una base ya creada, ejecutar `mini-red social1/scripts/04_role_permissions.sql`
en SQL Server Management Studio. El script agrega los permisos a `Roles` y conserva
los accesos anteriores para los grupos Administrador y Editor. No modifica datos de
usuarios ni requiere volver a crear la base.

En .NET, `mini-red social1/mini-red social1.csproj` es el manifiesto equivalente a
`requirements.txt`; incluye DotNetEnv, Swashbuckle y ReDoc. Los scripts SQL existentes
siguen siendo la referencia para crear y conceder permisos en la base de datos.

## Evidencias de la evaluación

Con la base configurada, tomar capturas mostrando la URL y la consola del servidor:
login, logout, acceso protegido, denegación por permisos, administración de grupos,
Swagger y ReDoc. Exportar las capturas a un PDF para la entrega.

# Preparar la base de datos local

Los scripts están separados para que la base se cree primero y el esquema se aplique
después. El segundo archivo fue generado desde las migraciones de Entity Framework
Core y registra las migraciones aplicadas en `__EFMigrationsHistory`.

## Crear la base y las tablas

1. Abrir SQL Server Management Studio o la extensión **SQL Server (mssql)** de VS Code
   y conectarse a la instancia local con una cuenta que pueda crear bases de datos.
2. Ejecutar `mini-red social1/scripts/01_create_database.sql`.
3. Ejecutar `mini-red social1/scripts/02_schema_migrations.sql`. El script selecciona `MiniRedSocialDb` y crea
   las nueve tablas, claves foráneas e índices de las migraciones actuales.
4. Ejecutar `mini-red social1/scripts/04_role_permissions.sql` para agregar los permisos configurables por grupo.
5. Opcionalmente, editar el nombre de cuenta en `mini-red social1/scripts/03_grant_windows_access.sql` y
   ejecutarlo como administrador de SQL Server para crear un login de Windows con
   permisos de lectura y escritura sobre la base.

## Conectar la aplicación desde VS Code

Abrir una terminal de PowerShell en esta carpeta (`mini-red social1`) y configurar
la cadena de conexión local como User Secrets:

```powershell
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost\SQLEXPRESS;Database=MiniRedSocialDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
```

Cambiar `localhost\SQLEXPRESS` por el nombre real de su instancia.
Ejemplos habituales son `localhost` para la instancia predeterminada y
`localhost\MSSQLSERVER03` para una instancia con ese nombre. User Secrets se guarda
fuera del repositorio y reemplaza la conexión local predeterminada de `appsettings.json`
en el entorno Development.

Luego ejecutar:

```powershell
dotnet run --launch-profile https
```

La API y las vistas MVC usan la misma base de datos. En VS Code se puede
inspeccionar la base con la extensión **SQL Server (mssql)** y probar la API con
**REST Client**, Postman o Insomnia. El perfil `https` escucha en `https://localhost:7123` y
`http://localhost:7001`; el perfil `http` escucha en `http://localhost:5000`.
Por ejemplo: `GET https://localhost:7123/api/recursos`.

Los endpoints de escritura necesitan que la aplicación se conecte con permisos de
lectura y escritura. Para aplicar futuras migraciones desde la aplicación o EF Core,
la cuenta también necesita permisos de DDL; se pueden ejecutar las
migraciones con una cuenta administradora en vez de conceder esos permisos a la
cuenta normal de la aplicación.

## Instalar y compilar en otro equipo

### Requisitos

- Windows 10/11.
- .NET 9 SDK (`9.0.x`).
- SQL Server local (por ejemplo, Express o Developer).
- VS Code es opcional. Se recomiendan las extensiones **C# Dev Kit** y **SQL Server (mssql)**.
- Postman, Insomnia o la extensión **REST Client** para probar solicitudes que escriben datos.

Verificar el SDK instalado:

```powershell
dotnet --list-sdks
```

Clonar el repositorio y entrar a la carpeta que contiene el archivo `.csproj`:

```powershell
git clone https://github.com/DDR-0/mini-red_social.git
cd ".\mini-red_social\mini-red social1"
```

Restaurar los paquetes NuGet y compilar:

```powershell
dotnet restore ".\mini-red social1.csproj"
dotnet build ".\mini-red social1.csproj"
```

No es necesario instalar las librerías una por una: `dotnet restore` las descarga desde el proyecto. Las dependencias directas actuales son:

| Paquete | Versión |
|---|---:|
| `DotNetEnv` | 3.1.1 |
| `Aspire.Microsoft.EntityFrameworkCore.SqlServer` | 9.1.0 |
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | 9.0.0 |
| `Microsoft.EntityFrameworkCore.Design` | 9.0.20 |
| `Microsoft.EntityFrameworkCore.Sqlite` | 9.0.20 |
| `Microsoft.EntityFrameworkCore.SqlServer` | 9.0.20 |
| `Microsoft.EntityFrameworkCore.Tools` | 9.0.20 |
| `Microsoft.VisualStudio.Web.CodeGeneration.Design` | 9.0.0 |
| `Swashbuckle.AspNetCore` | 6.6.2 |
| `Swashbuckle.AspNetCore.ReDoc` | 6.6.2 |

ASP.NET Core viene incluido con el SDK y no se instala aparte. Después de crear la base de datos con los scripts anteriores, configurar User Secrets desde la carpeta del proyecto y ejecutar:

```powershell
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost\SQLEXPRESS;Database=MiniRedSocialDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
dotnet run --launch-profile https
```

Reemplazar `localhost\SQLEXPRESS` por el nombre de la instancia SQL Server del
equipo. Con el perfil `https`, la aplicación queda disponible en
`https://localhost:7123` y `http://localhost:7001`.

### Herramienta opcional para migraciones

No hace falta instalar EF CLI para ejecutar la aplicación ni para preparar la base usando los scripts SQL incluidos. Solo si se van a crear o administrar migraciones desde la terminal:

```powershell
dotnet tool install --global dotnet-ef --version 9.0.20
```

Si `dotnet-ef` ya está instalado, actualizarlo a esa versión:

```powershell
dotnet tool update --global dotnet-ef --version 9.0.20
```
