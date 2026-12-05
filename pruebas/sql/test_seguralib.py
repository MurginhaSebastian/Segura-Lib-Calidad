import os

import pyodbc
import pytest

@pytest.fixture
def db_connection():
    """Fixture para gestionar el ciclo de vida de la conexión."""
    cadena = os.environ.get("ConnectionStrings__DefaultConnection")
    if not cadena:
        pytest.fail("Define ConnectionStrings__DefaultConnection según el README.")
    driver = os.environ.get("SEGURALIB_ODBC_DRIVER", "ODBC Driver 17 for SQL Server")
    conn = pyodbc.connect(f"DRIVER={{{driver}}};{cadena}")
    try:
        yield conn
    finally:
        conn.close()

def test_cp01_generacion_token_sp(db_connection):
    """CP-01: Validar ejecución de sp_GenerarTokenSeguimiento y nomenclatura SGL-."""
    cursor = db_connection.cursor()
    cursor.execute("EXEC sp_GenerarTokenSeguimiento")
    row = cursor.fetchone()
    assert row is not None, "El procedimiento no retornó resultados."
    token = row[0]
    assert token.startswith("SGL-"), f"Formato de token no válido: {token}"

def test_cp02_casos_limite_catalogos(db_connection):
    """CP-02 / Caso Límite: Verificación de integridad en catálogos base de datos."""
    cursor = db_connection.cursor()
    cursor.execute("SELECT COUNT(*) FROM Zonas WHERE Activo = 1")
    cant_zonas = cursor.fetchone()[0]
    
    cursor.execute("SELECT COUNT(*) FROM TiposIncidente WHERE Activo = 1")
    cant_tipos = cursor.fetchone()[0]
    
    assert cant_zonas >= 8, "Menos de 8 zonas activas encontradas."
    assert cant_tipos >= 8, "Menos de 8 tipos de incidentes activos encontrados."

def test_cp03_integridad_relacional_incidente(db_connection):
    """CP-03 y CP-05: Validación de JOINs relacionales, evidencia fotográfica y trazabilidad."""
    token = os.environ.get("SEGURALIB_TEST_TOKEN")
    assert token, "Ejecuta Selenium y carga SEGURALIB_TEST_TOKEN según el README."
    query = """
        SELECT i.TokenSeguimiento, i.Estado, e.NombreArchivo, t.Accion
        FROM Incidentes i
        INNER JOIN EvidenciasIncidente e ON i.IncidenteId = e.IncidenteId
        INNER JOIN Trazabilidad t ON i.IncidenteId = t.IncidenteId
        WHERE i.TokenSeguimiento = ? AND t.Accion = 'Registro'
    """
    cursor = db_connection.cursor()
    cursor.execute(query, token)
    row = cursor.fetchone()

    assert row is not None, "El incidente de demostración debe tener evidencia y trazabilidad vinculadas."
    assert row.TokenSeguimiento.startswith("SGL-"), f"Formato de token inválido: {row.TokenSeguimiento}"
    assert row.Estado == "EnEspera", f"Estado inicial inesperado: {row.Estado}"
    assert row.NombreArchivo.lower().endswith(".jpg"), f"Formato de evidencia no permitido: {row.NombreArchivo}"
    assert row.Accion == "Registro", f"Acción de trazabilidad inesperada: {row.Accion}"
