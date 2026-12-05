# SeguraLib

**Universidad Privada del Norte (UPN) · Calidad y Pruebas de Software · Grupo 5**

Aplicación web de reporte ciudadano de incidentes hecha con ASP.NET Core MVC (.NET 10) y SQL Server. Permite registrar reportes anónimos o identificados con geolocalización y fotografías capturadas en el formulario. Al registrar un incidente, la aplicación entrega un código de seguimiento.

## Documentación y evidencias

| Material | Ubicación |
| --- | --- |
| Informe de calidad | [Word (.docx)](documentacion/informe-de-calidad.docx) · [Resumen técnico](documentacion/informe-de-calidad.md) |
| Matriz de casos de prueba | [Excel (.xlsx)](documentacion/matriz-casos.xlsx) · [CSV](documentacion/matriz-casos.csv) |
| Exposición final | [PowerPoint (.pptx)](documentacion/exposicion-seguralib.pptx) |
| Preparación de la base | [Esquema y catálogos SQL](base-de-datos/preparar.sql) |
| Capturas de prueba | [Selenium con datos simulados](evidencias/imagenes/) |
| Reportes de las pruebas | [Evidencias de ejecución](evidencias/) |

## Ejecutar la web en Windows

Necesitas el SDK de .NET 10, PowerShell, SQL Server 2022 o posterior (Express sirve) y `sqlcmd` disponible en `PATH`. La instancia de SQL Server debe estar iniciada y tu usuario de Windows debe tener permisos para crear una base. La primera compilación descarga paquetes de NuGet.

Abre PowerShell en la raíz del repositorio, donde está `SeguraLib.sln`. Usa el nombre de **tu** instancia. Para la instancia predeterminada, cambia `'.\SQLEXPRESS'` por `'.'`.

```powershell
$instancia = '.\SQLEXPRESS'
sqlcmd -S $instancia -E -C -b -f 65001 -i .\base-de-datos\preparar.sql
```

Al terminar, `SeguraLib_Publica` debe aparecer como `ONLINE`. Esta base comienza con catálogos de demostración y sin denuncias. Si ya la creaste en esa instancia, continúa con el arranque.

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=$instancia;Database=SeguraLib_Publica;Trusted_Connection=yes;TrustServerCertificate=yes;"
dotnet run --project .\src\SeguraLib\SeguraLib.csproj --launch-profile http
```

Abre [http://localhost:5133](http://localhost:5133/) y selecciona **Reportar un incidente**. Para enviar un reporte manual, concede permisos de ubicación y cámara en el navegador y captura entre 1 y 5 fotos JPEG. Usa datos ficticios durante la evaluación.

## Repetir las pruebas

### xUnit

Ejecuta desde la raíz. Las pruebas de integración de esta suite arrancan la aplicación dentro del proceso de pruebas y usan EF Core InMemory, así que esta parte también funciona sin SQL Server y con la web apagada.

```powershell
dotnet test .\SeguraLib.sln --logger 'trx;LogFileName=xunit.trx' --results-directory .\resultados-locales
```

### Selenium, SQL Server y k6

Mantén la web abierta. En una segunda terminal, desde la raíz, prepara Python 3.12. Selenium requiere Microsoft Edge y acceso al controlador Edge WebDriver. Selenium Manager resuelve el controlador en la primera ejecución. Las pruebas de SQL requieren el controlador **ODBC Driver 17 for SQL Server**. Si tienes el 18, define `$env:SEGURALIB_ODBC_DRIVER = 'ODBC Driver 18 for SQL Server'`. Para la carga, instala `k6` y comprueba que esté disponible en `PATH`.

```powershell
py -3.12 -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r .\pruebas\requirements.txt

$instancia = '.\SQLEXPRESS'
$env:ConnectionStrings__DefaultConnection = "Server=$instancia;Database=SeguraLib_Publica;Trusted_Connection=yes;TrustServerCertificate=yes;"
```

1. **Selenium** prueba el formulario con cámara y GPS simulados. Una de las pruebas registra un incidente ficticio y guarda su código de seguimiento.

    ```powershell
    .\.venv\Scripts\python.exe -m pytest .\pruebas\selenium -q --junitxml=resultados-locales/selenium.xml
    ```

2. **SQL Server** comprueba el procedimiento de generación de códigos, los catálogos y que el reporte recién creado tenga evidencia JPEG y trazabilidad. Ejecuta este bloque cuando Selenium haya terminado correctamente.

    ```powershell
    $env:SEGURALIB_TEST_TOKEN = (Get-Content .\resultados-locales\selenium\token-demo.txt -Raw).Trim()
    .\.venv\Scripts\python.exe -m pytest .\pruebas\sql -q --junitxml=resultados-locales/sql.xml
    ```

3. **k6** consulta la portada, el formulario y la confirmación del reporte con ese código. El escenario llega a 50 usuarios virtuales durante una ejecución de 35 segundos. Sus umbrales son p95 menor de 3 000 ms y menos de 1 % de errores HTTP.

    ```powershell
    k6 run .\pruebas\k6\load_test.js
    ```

Los reportes nuevos y las capturas se guardan en `resultados-locales/`. Las fotos que registra la web se guardan en `src/SeguraLib/wwwroot/uploads/`. Ambas rutas están excluidas de Git.

## Estructura del repositorio

```text
SeguraLib.sln            Solución de la aplicación y pruebas xUnit
src/SeguraLib/           Aplicación MVC, vistas y recursos web
base-de-datos/           Script de SQL Server con esquema y catálogos de demostración
pruebas/                xUnit, Selenium, SQL Server y k6
documentacion/          Informe en Word, matriz en Excel y exposición en PowerPoint
evidencias/imagenes/    Capturas de Selenium con datos simulados
evidencias/reportes/    Resultados públicos de las pruebas
```

## Resultados de la entrega

| Comprobación | Resultado |
| --- | --- |
| Matriz académica | 160 casos registrados: 148 con estado «Pasó» y 12 con estado «No pasó». |
| xUnit | 59 de 59 pruebas aprobadas. |
| Selenium | 3 de 3 pruebas aprobadas. |
| SQL Server | 3 de 3 pruebas aprobadas con el incidente generado por Selenium. |
| k6 | 8 212 peticiones, 0,00 % de errores y p95 de 8,11 ms en el equipo de verificación. |

[Consultar los reportes y las capturas de la entrega](evidencias/README.md#reportes)

La versión pública incluye un esquema con catálogos de demostración, documentos sin datos identificables y evidencias generadas con datos simulados. Los archivos originales del equipo se conservan localmente.
