# Informe de calidad de SeguraLib

**Universidad Privada del Norte (UPN) · Calidad y Pruebas de Software · Grupo 5**

SeguraLib permite registrar un incidente de forma anónima o identificada. El formulario solicita tipo, zona, descripción, ubicación y entre una y cinco fotografías JPEG capturadas con la cámara. Al guardar el incidente, la aplicación muestra un código que permite consultar el estado del reporte.

## Cómo se evaluó

| Prueba | Cobertura |
| --- | --- |
| xUnit | Validación de campos y coordenadas, reglas de evidencia JPEG y comportamiento de los controladores en un servidor de pruebas con EF Core InMemory. |
| Selenium | Registro anónimo con cámara y GPS simulados, emisión del código de seguimiento, validación de contacto para reportes identificados y respuesta ante un código inexistente. |
| SQL Server | Generación del código, disponibilidad de los catálogos y relación entre el incidente de demostración, su fotografía y la trazabilidad. |
| k6 | Hasta 50 usuarios virtuales consultando la portada, el formulario y la confirmación. Umbrales de p95 menor de 3 000 ms y tasa de errores HTTP inferior al 1 %. |

La [matriz académica](matriz-casos.csv) conserva el resultado de los 160 casos del equipo. Registra 148 casos con estado «Pasó» y 12 con estado «No pasó». El resultado de la matriz comprende más escenarios que las suites automatizadas aquí incluidas.

## Demostración

1. Preparar la base de datos de demostración y abrir la portada siguiendo la [guía de ejecución](../README.md#ejecutar-la-web-en-windows).
2. Abrir **Reportar un incidente**, completar el formulario con datos ficticios y capturar una foto de prueba.
3. Enviar el reporte y consultar la confirmación. El estado inicial es `EnEspera`.
4. Revisar los [reportes y capturas](../evidencias/README.md) del mismo flujo automatizado.
