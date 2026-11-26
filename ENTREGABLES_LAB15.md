# Laboratorio 15 — Microservicios y Ocelot

## Arquitectura
VeterinariaApi conserva las cuatro capas del LAB14: propietarios, mascotas, usuarios, BCrypt, JWT y SQL Server. ServiciosVeterinariosApi publica un catálogo independiente de consulta general, vacunación y desparasitación en memoria. GatewayApi utiliza Ocelot como punto de entrada y valida JWT antes de reenviar rutas protegidas. Cada servicio valida también los tokens y la API veterinaria aplica roles.

## Direcciones y rutas
Repositorio: https://github.com/RonaldoMeza/microservicios-lab15
Direcciones públicas de gateway, API veterinaria y catálogo: pendientes del despliegue final.
Base local para todas las pruebas: http://localhost:5100

| Upstream | Método | Downstream local | Token | Dirección pública |
|---|---|---|---|---|
| /gateway/auth/{everything} | POST | localhost:5055/api/auth/{everything} | No | Pendiente |
| /gateway/auth/perfil | GET | localhost:5055/api/auth/perfil | Sí | Pendiente |
| /gateway/mascotas{everything} | GET | localhost:5055/api/mascotas{everything} | Ocelot no exige; detalle sí exige en API | Pendiente |
| /gateway/mascotas{everything} | POST, PUT, DELETE | localhost:5055/api/mascotas{everything} | Sí | Pendiente |
| /gateway/propietarios{everything} | GET | localhost:5055/api/propietarios{everything} | Ocelot no exige; API sí exige | Pendiente |
| /gateway/propietarios{everything} | POST, PUT, DELETE | localhost:5055/api/propietarios{everything} | Sí | Pendiente |
| /gateway/servicios{everything} | GET | localhost:5056/api/servicios{everything} | Sí | Pendiente |

Las rutas GET públicas en Ocelot no anulan los atributos Authorize del LAB14. Se conserva ese comportamiento deliberadamente.

## Ejecución y capturas
Desde la raíz abrir tres terminales, ejecutando una aplicación por terminal:

```powershell
dotnet run --project VeterinariaApi/Veterinaria.Api --launch-profile http
dotnet run --project ServiciosVeterinariosApi --launch-profile http
dotnet run --project GatewayApi --launch-profile http
```

Capturar las tres terminales mostrando los puertos 5055, 5056 y 5100. Capturar GatewayApi/ocelot.json completo; la versión pública se capturará después de actualizar los hosts HTTPS y BaseUrl. Usar Postman, Bruno o un cliente HTTP para enviar todas las solicitudes al puerto 5100.

## Pruebas mínimas
Estado: compilación y pruebas HTTP locales verificadas el 25/11/2026. Todas las solicitudes se realizaron por el gateway (puerto 5100). Se comprobaron 200, 201, 204, 401, 403, 404 y 502. El propietario temporal ID 8 fue creado, actualizado y eliminado; no se modificaron registros existentes. El catálogo se reinició tras verificar la caída. Las capturas manuales y las pruebas en nube siguen pendientes.
Login Recepcionista: correo recepcionista@veterinaria.com, clave académica Admin123!
Login Veterinario: correo veterinario@veterinaria.com, misma clave académica.
Enviar tokens mediante Authorization: Bearer TOKEN.

| Orden | Solicitud por gateway | Resultado esperado |
|---|---|---|
| 1 | GET /gateway/mascotas sin token | 200 |
| 2 | GET /gateway/servicios sin token | 401 |
| 3 | POST /gateway/auth/login con Recepcionista | 200; guardar token |
| 4 | GET /gateway/servicios con token | 200 lista |
| 5 | GET /gateway/servicios/1 con token | 200 detalle |
| 6 | GET /gateway/servicios/9999 con token | 404 |
| 7 | POST /gateway/propietarios con token Recepcionista | 201; guardar id temporal |
| 8 | PUT /gateway/propietarios/ID con token y cuerpo actualizado | 204 |
| 9 | Login Veterinario, luego DELETE /gateway/propietarios/ID con ese token | 403 |
| 10 | DELETE del mismo propietario con Recepcionista | 204 |
| 11 | Detener SOLO ServiciosVeterinariosApi con Ctrl+C; GET /gateway/servicios con token vigente | 502 |
| 12 | Con catálogo detenido, GET /gateway/mascotas | 200; muestra aislamiento |

JSON para crear propietario temporal (usar DNI nuevo si ya existe):
```json
{"nombres":"Prueba","apellidos":"Gateway","dni":"91234567","telefono":"999111222","correo":"gateway@example.com","direccion":"Av. Pruebas 100"}
```
Para actualizar, añadir idPropietario con el id devuelto y cambiar telefono a 999333444. Borrar únicamente el registro temporal. Tras prueba 12, reiniciar el catálogo.
Capturas: URL completa, método, código y cuerpo cuando exista; nombrar local-01.png a local-12.png. Repetir la secuencia en nube con prefijo nube y URL pública del gateway. No capturar secretos.

## Sustentación
1. El cliente utiliza una única dirección y un prefijo uniforme. Los destinos internos se administran en Ocelot y pueden cambiar sin modificar al cliente.
2. /gateway/servicios/1 es el upstream; Ocelot lo transforma en http://localhost:5056/api/servicios/1, el downstream. Cambian host, puerto y prefijo porque el gateway traduce el contrato público a la ruta interna.
3. JWT se valida en el gateway y en ambos microservicios. El gateway rechaza pronto peticiones inválidas y cada servicio protege su propio acceso. Repetir validación aumenta configuración, consumo y coordinación de claves.
4. Al detener el catálogo, observé 502 al consultar sus servicios y 200 al listar mascotas a través del mismo gateway. Después reinicié el catálogo. La complejidad operativa aumenta al coordinar tres procesos, rutas, puertos y configuración JWT.

## Guion de video (11 minutos, cámara siempre encendida)
- 0:00–1:00: tema veterinario y objetivo.
- 1:00–2:30: dos microservicios, datos independientes, cuatro capas y gateway.
- 2:30–4:00: ocelot.json publicado; upstream, downstream, métodos y prefijos.
- 4:00–5:30: emisión y validación JWT en tres aplicaciones; roles y secretos.
- 5:30–7:30: pruebas por gateway PUBLICADO: login, lista, creación, actualización y borrado temporal.
- 7:30–9:00: demostrar 401, 403, 404 y 502; mostrar que el otro servicio continúa.
- 9:00–11:00: responder cuatro preguntas, observaciones y conclusiones.
Subir video como no listado o con acceso por enlace y comprobar reproducción completa en ventana privada. Enlace: pendiente.

## Observaciones
1. Conservé la API del LAB14 y organicé el gateway y catálogo como aplicaciones independientes.
2. Configuré rutas por método para distinguir lectura pública en Ocelot y escritura protegida.
3. Identifiqué que compartir parámetros JWT requiere coordinar la configuración de los tres procesos.

## Conclusiones
1. Comprendí cómo un gateway traduce rutas públicas a destinos internos.
2. Implementé un catálogo en memoria que conserva independencia de SQL Server.
3. Comprobé que una caída del catálogo no impide consultar mascotas, aunque el gateway devuelve 502 para el servicio detenido.

## Checklist
- [x] Estructura y catálogo independiente.
- [x] Ocelot 25.x y JwtBearer 10.x.
- [x] Rutas y puertos configurados.
- [x] Clave compartida configurada en nuevos proyectos.
- [x] Pruebas locales verificadas por el gateway.
- [ ] Capturas locales realizadas manualmente.
- [ ] Repositorio nuevo publicado al recibir indicación.
- [ ] Investigar proveedores gratuitos vigentes y justificar elección.
- [ ] Desplegar tres aplicaciones y BD al recibir confirmación.
- [ ] Actualizar hosts públicos en rutas y tabla.
- [ ] Capturas locales y públicas, ocelot completo y terminales.
- [ ] Video mínimo 10 minutos con cámara, enlace accesible y agregado al Word.
