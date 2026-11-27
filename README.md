# Microservicios de gestión veterinaria

Proyecto del Laboratorio 15 de Desarrollo de Aplicaciones Empresariales Avanzadas. Implementa dos microservicios independientes y un API Gateway con Ocelot para centralizar las solicitudes, validar autenticación y demostrar el comportamiento ante fallos parciales.

## Arquitectura

```text
Cliente / Postman
        |
        v
GatewayApi (Ocelot + JWT)
        |
        +--> VeterinariaApi --> SQL Server / Azure SQL
        |
        +--> ServiciosVeterinariosApi --> Catálogo en memoria
```

| Aplicación | Responsabilidad | Puerto local |
|---|---|---:|
| GatewayApi | Enrutamiento y validación JWT en rutas protegidas | 5100 |
| VeterinariaApi | Propietarios, mascotas, registro, login y permisos por rol | 5055 |
| ServiciosVeterinariosApi | Listado y detalle de servicios veterinarios | 5056 |

VeterinariaApi reutiliza la solución de cuatro capas del laboratorio anterior:

- **Entidades:** modelos y DTOs de entrada/salida.
- **Datos:** DbContext y repositorios con Entity Framework Core.
- **Negocio:** servicios, reglas de negocio, AutoMapper y autenticación.
- **API:** controladores y configuración de dependencias.

Un propietario puede tener varias mascotas. Se impiden los DNI duplicados y la eliminación de propietarios con mascotas. El catálogo independiente incluye consulta general, vacunación y desparasitación; no comparte la base de datos ni clases de la API veterinaria.

## Tecnologías

.NET 10, ASP.NET Core, EF Core 10 con SQL Server, Ocelot 25.x, JWT Bearer 10.x, BCrypt.Net-Next, AutoMapper y Docker. Las aplicaciones se publican en Render y los datos persistentes se almacenan en Azure SQL Database.

## Estructura

```text
microservicios-lab15/
├── GatewayApi/
│   ├── Program.cs
│   ├── ocelot.json
│   ├── ocelot.Production.json
│   └── Dockerfile
├── ServiciosVeterinariosApi/
│   ├── Models/
│   ├── Program.cs
│   └── Dockerfile
├── VeterinariaApi/
│   ├── Veterinaria.Api/
│   ├── Veterinaria.Datos/
│   ├── Veterinaria.Negocio/
│   ├── Veterinaria.Entidades/
│   ├── database/
│   └── Dockerfile
└── MicroserviciosLab15.slnx
```

## Requisitos y base de datos

- SDK .NET 10.
- SQL Server para ejecución local.
- Docker Desktop con contenedores Linux para construir las imágenes (opcional al ejecutar con dotnet).
- Postman u otro cliente HTTP para probar por el gateway.

Ejecutar en SQL Server el script [veterinaria_db.sql](VeterinariaApi/database/veterinaria_db.sql). Revisar previamente el destino y sus datos de demostración. Para actualizar la base Azure existente se incluye [azure_actualizar_lab15.sql](VeterinariaApi/database/azure_actualizar_lab15.sql), que agrega Usuarios sin reemplazar propietarios ni mascotas y comprueba el nombre de la base.

Los datos y cuentas del script local son exclusivamente de demostración. En nube se registran cuentas con contraseñas propias mediante la API y se asigna el rol Veterinario con una operación administrativa controlada.

## Configuración local

La clave JWT debe ser la misma en las tres aplicaciones, con al menos 32 caracteres. No se carga un archivo .env automáticamente. Usar User Secrets en desarrollo.

Desde la raíz, configurar la conexión privada:

```powershell
dotnet user-secrets set "ConnectionStrings:Veterinaria" "<CADENA_SQL_LOCAL>" --project VeterinariaApi/Veterinaria.Api
```

Generar una clave aleatoria y guardarla en los tres proyectos sin imprimirla:

```powershell
$jwtBytes = New-Object byte[] 48
$jwtGenerator = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$jwtGenerator.GetBytes($jwtBytes)
$jwtSecret = [Convert]::ToBase64String($jwtBytes)

dotnet user-secrets set "Jwt:Clave" "$jwtSecret" --project VeterinariaApi/Veterinaria.Api
dotnet user-secrets set "Jwt:Clave" "$jwtSecret" --project ServiciosVeterinariosApi
dotnet user-secrets set "Jwt:Clave" "$jwtSecret" --project GatewayApi

$jwtGenerator.Dispose()
Remove-Variable jwtGenerator, jwtBytes, jwtSecret
```

Los valores de emisor y audiencia incluidos en appsettings son Veterinaria.Api y Veterinaria.Cliente. Si se cambian, deben coincidir en las tres aplicaciones.

## Compilación y ejecución

```powershell
dotnet restore MicroserviciosLab15.slnx
dotnet build MicroserviciosLab15.slnx -c Release
```

Abrir tres terminales en la raíz y ejecutar un comando por terminal:

```powershell
dotnet run --project VeterinariaApi/Veterinaria.Api --launch-profile http
dotnet run --project ServiciosVeterinariosApi --launch-profile http
dotnet run --project GatewayApi --launch-profile http
```

El cliente debe utilizar http://localhost:5100/gateway. La raíz / no tiene página configurada y devuelve 404. Swagger permanece en la API veterinaria, en http://localhost:5055/swagger; para demostrar el gateway, las solicitudes se realizan por el puerto 5100.

## Rutas y autorización

Los siguientes paths se añaden a la dirección base del gateway:

| Upstream | Método | Downstream | Token |
|---|---|---|---|
| /gateway/auth/{everything} | POST | VeterinariaApi /api/auth/{everything} | No |
| /gateway/auth/perfil | GET | VeterinariaApi /api/auth/perfil | Sí |
| /gateway/mascotas{everything} | GET | VeterinariaApi /api/mascotas{everything} | Lista pública; detalle protegido en API |
| /gateway/mascotas{everything} | POST, PUT, DELETE | VeterinariaApi /api/mascotas{everything} | Sí |
| /gateway/propietarios{everything} | GET | VeterinariaApi /api/propietarios{everything} | Sí en API |
| /gateway/propietarios{everything} | POST, PUT, DELETE | VeterinariaApi /api/propietarios{everything} | Sí |
| /gateway/servicios{everything} | GET | ServiciosVeterinariosApi /api/servicios{everything} | Sí |

El gateway valida el token en rutas protegidas; cada servicio mantiene su propia validación. La API veterinaria exige además los roles:

- **Recepcionista:** administra propietarios y mascotas.
- **Veterinario:** consulta propietarios y mascotas y actualiza mascotas; no elimina propietarios.

El registro asigna Recepcionista desde el servidor. El cliente no elige su rol.

## Prueba rápida

1. GET /gateway/mascotas sin token: 200.
2. POST /gateway/auth/login con correo y clave propios: 200 y token.
3. GET /gateway/servicios sin token: 401.
4. Repetir con Authorization: Bearer TOKEN: 200.
5. GET /gateway/servicios/9999 con token: 404.
6. DELETE /gateway/propietarios/999999 con token Veterinario: 403.

El CRUD correcto devuelve 201 al crear y 204 al actualizar o eliminar. Los DTOs inválidos devuelven 400 y las reglas de negocio incumplidas 409. Al detener localmente el catálogo, sus solicitudes por el gateway devuelven 502 mientras el listado de mascotas continúa disponible.

## Docker y Render

Construir desde la raíz del repositorio:

```powershell
docker build -f VeterinariaApi/Dockerfile -t lab15-veterinaria .
docker build -f ServiciosVeterinariosApi/Dockerfile -t lab15-servicios .
docker build -f GatewayApi/Dockerfile -t lab15-gateway .
```

En Render, crear tres Web Services con Docker, rama main, Root Directory vacío y Docker Build Context ".". Seleccionar el Dockerfile correspondiente de cada aplicación. El puerto se toma de PORT y los contenedores se ejecutan en Production.

| Variable de entorno | Aplicación | Uso |
|---|---|---|
| Jwt__Clave | Las tres | Misma clave privada de firma y validación |
| Jwt__Emisor | Las tres | Veterinaria.Api |
| Jwt__Audiencia | Las tres | Veterinaria.Cliente |
| Jwt__Minutos | VeterinariaApi | Vigencia del token; predeterminado 60 |
| ConnectionStrings__Veterinaria | VeterinariaApi | Cadena privada de Azure SQL |
| Downstream__VeterinariaUrl | GatewayApi | URL HTTPS base de VeterinariaApi |
| Downstream__ServiciosUrl | GatewayApi | URL HTTPS base del catálogo |
| GlobalConfiguration__BaseUrl | GatewayApi | URL pública del gateway |

Publicar primero las API y después el gateway. Autorizar en Azure SQL las direcciones de salida necesarias de la API veterinaria. Configurar cifrado de la conexión con Encrypt=True y TrustServerCertificate=False.

El gateway carga ocelot.json, la variante ocelot.Production.json cuando corresponde y finalmente las variables de entorno. Las variables Downstream sustituyen los destinos efectivos y permiten ajustar los hosts sin recompilar.

## Aplicaciones publicadas

| Aplicación | URL |
|---|---|
| Gateway | https://gateway-veterinaria-lab15.onrender.com |
| API veterinaria | https://veterinaria-api-t7cl.onrender.com |
| Catálogo | https://servicios-veterinaria-api.onrender.com |

Para consultar mascotas: https://gateway-veterinaria-lab15.onrender.com/gateway/mascotas

La disponibilidad depende de los proveedores. Una aplicación o base serverless inactiva puede requerir tiempo para reactivarse. Un timeout SQL debe investigarse en los logs de VeterinariaApi; no significa por sí solo que Ocelot tenga una ruta incorrecta. El catálogo no tiene Swagger ni página inicial.

## Seguridad

No versionar contraseñas, tokens, claves JWT, cadenas privadas ni archivos .env. User Secrets se usa para desarrollo y las variables del proveedor para nube. La compilación Docker no requiere credenciales de SQL ni la clave JWT. El .gitignore y .dockerignore excluyen secretos locales y artefactos de compilación.

## Autor y propósito

Ronaldo Meza. Proyecto académico de microservicios, API Gateway y autenticación distribuida para el Laboratorio 15.
