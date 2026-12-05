:ON ERROR EXIT
USE master;
GO

IF DB_ID(N'SeguraLib_Publica') IS NOT NULL
    THROW 50001, 'SeguraLib_Publica ya existe. Puedes usarla sin ejecutar de nuevo este script.', 1;

CREATE DATABASE SeguraLib_Publica;
GO

USE SeguraLib_Publica;
GO

CREATE TABLE dbo.TiposIncidente (
    TipoIncidenteId int IDENTITY PRIMARY KEY,
    Nombre nvarchar(100) NOT NULL,
    Descripcion nvarchar(500) NULL,
    Icono nvarchar(50) NULL,
    Color nvarchar(20) NULL,
    Activo bit NOT NULL DEFAULT (1),
    FechaCreacion datetime NOT NULL DEFAULT (GETDATE())
);

CREATE TABLE dbo.Zonas (
    ZonaId int IDENTITY PRIMARY KEY,
    Nombre nvarchar(100) NOT NULL,
    Latitud decimal(10,8) NOT NULL,
    Longitud decimal(11,8) NOT NULL,
    Descripcion nvarchar(500) NULL,
    Activo bit NOT NULL DEFAULT (1),
    FechaCreacion datetime NOT NULL DEFAULT (GETDATE())
);

CREATE TABLE dbo.Denunciantes (
    DenuncianteId int IDENTITY PRIMARY KEY,
    Nombre nvarchar(200) NULL,
    Email nvarchar(100) NULL,
    Telefono nvarchar(20) NULL,
    EsAnonimo bit NOT NULL DEFAULT (1),
    FechaRegistro datetime NOT NULL DEFAULT (GETDATE())
);

CREATE TABLE dbo.Incidentes (
    IncidenteId int IDENTITY PRIMARY KEY,
    TokenSeguimiento nvarchar(50) NOT NULL UNIQUE,
    TipoIncidenteId int NOT NULL REFERENCES dbo.TiposIncidente(TipoIncidenteId),
    DenuncianteId int NULL REFERENCES dbo.Denunciantes(DenuncianteId),
    ZonaId int NOT NULL REFERENCES dbo.Zonas(ZonaId),
    Titulo nvarchar(200) NOT NULL,
    Descripcion nvarchar(max) NOT NULL,
    Latitud decimal(10,8) NOT NULL,
    Longitud decimal(11,8) NOT NULL,
    FechaHoraIncidente datetime NOT NULL,
    FechaHoraRegistro datetime NOT NULL DEFAULT (GETDATE()),
    Estado nvarchar(50) NOT NULL DEFAULT (N'EnEspera'),
    Activo bit NOT NULL DEFAULT (1),
    CONSTRAINT CHK_Estado CHECK (Estado IN (N'EnEspera', N'EnRevision', N'EnAtencion', N'Resuelto', N'Rechazado'))
);

CREATE TABLE dbo.EvidenciasIncidente (
    EvidenciaId int IDENTITY PRIMARY KEY,
    IncidenteId int NOT NULL REFERENCES dbo.Incidentes(IncidenteId) ON DELETE CASCADE,
    NombreArchivo nvarchar(255) NOT NULL,
    RutaArchivo nvarchar(500) NOT NULL,
    TipoArchivo nvarchar(50) NOT NULL,
    TamanoBytes bigint NULL,
    FechaCaptura datetime NOT NULL DEFAULT (GETDATE())
);

CREATE TABLE dbo.Trazabilidad (
    TrazabilidadId int IDENTITY PRIMARY KEY,
    IncidenteId int NOT NULL REFERENCES dbo.Incidentes(IncidenteId) ON DELETE CASCADE,
    EstadoAnterior nvarchar(50) NULL,
    EstadoNuevo nvarchar(50) NULL,
    Accion nvarchar(100) NOT NULL,
    Descripcion nvarchar(max) NULL,
    FechaHora datetime NOT NULL DEFAULT (GETDATE())
);

CREATE INDEX IX_Incidentes_Estado ON dbo.Incidentes(Estado, FechaHoraRegistro);
CREATE INDEX IX_Incidentes_Ubicacion ON dbo.Incidentes(Latitud, Longitud);
GO

CREATE PROCEDURE dbo.sp_GenerarTokenSeguimiento
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @token nvarchar(50);
    WHILE @token IS NULL OR EXISTS (SELECT 1 FROM dbo.Incidentes WHERE TokenSeguimiento = @token)
    BEGIN
        SET @token = N'SGL-' + CONVERT(char(6), GETDATE(), 112) + N'-' +
            RIGHT(N'000000' + CONVERT(nvarchar(6), ABS(CONVERT(bigint, CHECKSUM(NEWID()))) % 1000000), 6);
    END;
    SELECT @token AS TokenSeguimiento;
END;
GO

INSERT dbo.TiposIncidente (Nombre) VALUES
    (N'Extorsión'), (N'Robo'), (N'Asalto'), (N'Hurto'), (N'Vandalismo'),
    (N'Violencia Familiar'), (N'Drogas'), (N'Robo de Vehículo'), (N'Secuestro'), (N'Otros');

-- Coordenadas aproximadas de referencia para el catálogo de demostración.
INSERT dbo.Zonas (Nombre, Latitud, Longitud) VALUES
    (N'Centro Histórico', -8.11, -79.03), (N'La Esperanza', -8.08, -79.05),
    (N'El Porvenir', -8.08, -79.00), (N'Florencia de Mora', -8.08, -79.03),
    (N'Víctor Larco', -8.13, -79.05), (N'Huanchaco', -8.08, -79.12),
    (N'Moche', -8.17, -79.01), (N'Trujillo', -8.11, -79.03),
    (N'Laredo', -8.09, -78.96), (N'Salaverry', -8.22, -78.98);

SELECT name, state_desc FROM sys.databases WHERE name = N'SeguraLib_Publica';
