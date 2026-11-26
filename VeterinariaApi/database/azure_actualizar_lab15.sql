-- Ejecutar conectado directamente a free-sql-db-1820708 en Azure SQL.
-- No crea bases de datos ni modifica propietarios, mascotas o usuarios existentes.
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'free-sql-db-1820708'
    THROW 50001, 'Seleccione free-sql-db-1820708 antes de ejecutar.', 1;

IF OBJECT_ID(N'dbo.Propietarios', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Mascotas', N'U') IS NULL
    THROW 50002, 'No se encontraron las tablas del laboratorio anterior.', 1;

BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.Usuarios', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Usuarios
    (
        IdUsuario INT IDENTITY(1,1) NOT NULL,
        Correo NVARCHAR(120) NOT NULL,
        ClaveHash VARCHAR(100) NOT NULL,
        Rol NVARCHAR(30) NOT NULL,
        CONSTRAINT PK_Usuarios PRIMARY KEY (IdUsuario),
        CONSTRAINT UQ_Usuarios_Correo UNIQUE (Correo),
        CONSTRAINT CK_Usuarios_Rol CHECK (Rol IN (N'Recepcionista', N'Veterinario'))
    );
END;

COMMIT TRANSACTION;

-- Los usuarios de nube se registrarán por la API para generar BCrypt
-- con contraseñas privadas elegidas para este entorno.
-- Después se asignará Veterinario mediante un UPDATE controlado.
-- No se copian las contraseñas públicas de demostración del script local.
SELECT DB_NAME() AS BaseActual;
SELECT COUNT(*) AS TotalPropietarios FROM dbo.Propietarios;
SELECT COUNT(*) AS TotalMascotas FROM dbo.Mascotas;
SELECT IdUsuario, Correo, Rol FROM dbo.Usuarios ORDER BY IdUsuario;
