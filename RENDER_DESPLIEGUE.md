# Render — tres Web Services Docker

Crear los tres servicios desde el mismo repositorio del LAB15, rama main.
En TODOS: Language Docker, Root Directory vacío y Docker Build Context Directory ".".
Los Dockerfiles usan la raíz del repositorio como contexto para resolver las cuatro capas.
No establecer Docker Command ni Build/Start Command personalizados.

| Servicio | Dockerfile Path |
|---|---|
| API veterinaria | VeterinariaApi/Dockerfile |
| Catálogo | ServiciosVeterinariosApi/Dockerfile |
| Gateway | GatewayApi/Dockerfile |

## Variables

En los tres servicios:
- Jwt__Clave: exactamente el mismo secreto privado, aleatorio y de al menos 32 caracteres.
- Jwt__Emisor: Veterinaria.Api
- Jwt__Audiencia: Veterinaria.Cliente

Solo API veterinaria:
- ConnectionStrings__Veterinaria: cadena privada Azure SQL de free-sql-db-1820708, con Encrypt=True y TrustServerCertificate=False.
- Jwt__Minutos: 60 (también existe como valor predeterminado en appsettings).

Solo gateway:
- Downstream__VeterinariaUrl: https://NOMBRE-REAL-API.onrender.com
- Downstream__ServiciosUrl: https://NOMBRE-REAL-CATALOGO.onrender.com
- GlobalConfiguration__BaseUrl: https://NOMBRE-REAL-GATEWAY.onrender.com

Las URL deben ser las reales de Render, sin rutas añadidas. No configurar destinos localhost en producción.
Estas variables sustituyen los destinos efectivos de ocelot.json al iniciar el gateway; el archivo local conserva los puertos locales.
Para la captura del ocelot.json publicado solicitada por el profesor, generar la versión con hosts definitivos cuando estén disponibles.

Production está definido en los Dockerfiles. PORT lo proporciona Render.
No pasar secretos como argumentos de compilación, no crear archivos .env versionados.

## Orden
1. Publicar repositorio cuando el usuario lo indique.
2. Crear API veterinaria y catálogo. Guardar sus URL.
3. Autorizar las IP de salida reales de la API veterinaria en el firewall de Azure SQL.
4. Crear gateway con las dos URL y el secreto compartido.
5. Registrar cuentas propias por /gateway/auth/registro y asignar un rol Veterinario en SQL.
6. Repetir pruebas por el gateway público y capturar evidencias.

## Verificación de Docker local
Desde la raíz:

```powershell
docker build -f VeterinariaApi/Dockerfile -t lab15-veterinaria .
docker build -f ServiciosVeterinariosApi/Dockerfile -t lab15-servicios .
docker build -f GatewayApi/Dockerfile -t lab15-gateway .
```

La solución compila Release sin errores ni advertencias. El 26/11/2026 se construyeron correctamente las tres imágenes Docker y se verificaron sus DLL de ejecución y el archivo ocelot.json dentro del gateway. La conexión real a Azure SQL desde Render se verificará después del despliegue.
