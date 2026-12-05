import re
import time
from pathlib import Path

import pytest
from selenium import webdriver
from selenium.webdriver.edge.options import Options
from selenium.webdriver.common.by import By
from selenium.webdriver.support.ui import WebDriverWait, Select
from selenium.webdriver.support import expected_conditions as EC

BASE_URL = "http://localhost:5133"
CARPETA_EVIDENCIAS = Path(__file__).resolve().parents[2] / "resultados-locales" / "selenium"
ARCHIVO_TOKEN = CARPETA_EVIDENCIAS / "token-demo.txt"
CARPETA_EVIDENCIAS.mkdir(parents=True, exist_ok=True)


def clic_seguro(driver, elemento):
    """Desplaza el elemento al centro de la pantalla antes de hacer clic."""
    driver.execute_script(
        "arguments[0].scrollIntoView({behavior: 'instant', block: 'center'});",
        elemento,
    )
    time.sleep(0.3)
    elemento.click()


@pytest.fixture
def driver():
    """Configura Edge con permisos concedidos, cámara virtual y GPS simulado en Trujillo."""
    options = Options()
    options.add_argument("--use-fake-ui-for-media-stream")
    options.add_argument("--use-fake-device-for-media-stream")
    options.add_argument("--window-size=1280,920")
    options.add_argument("--headless=new")

    browser = webdriver.Edge(options=options)

    browser.execute_cdp_cmd(
        "Browser.grantPermissions",
        {
            "origin": BASE_URL,
            "permissions": ["geolocation", "videoCapture"],
        },
    )
    browser.execute_cdp_cmd(
        "Emulation.setGeolocationOverride",
        {"latitude": -8.1116, "longitude": -79.0287, "accuracy": 15},
    )
    yield browser
    browser.quit()


def test_e2e_registro_anonimo_y_confirmacion(driver):
    """HU-01, HU-03, HU-04, HU-05, HU-06, HU-07, HU-08: Flujo completo con capturas."""
    ARCHIVO_TOKEN.unlink(missing_ok=True)
    wait = WebDriverWait(driver, 15)
    driver.get(f"{BASE_URL}/Incidentes/Crear")

    # HU-01, HU-04, HU-06
    Select(wait.until(EC.presence_of_element_located((By.ID, "TipoIncidenteId")))).select_by_index(1)
    Select(driver.find_element(By.ID, "ZonaId")).select_by_index(1)

    driver.find_element(By.ID, "Titulo").send_keys("Prueba E2E Selenium - Robo al paso")
    driver.find_element(By.ID, "Descripcion").send_keys(
        "Registro automatizado mediante Selenium WebDriver validando cámara en vivo y GPS."
    )

    wait.until(EC.text_to_be_present_in_element((By.ID, "estadoUbicacion"), "Ubicación detectada"))
    btn_enviar = driver.find_element(By.ID, "btnEnviar")
    assert btn_enviar.is_enabled()

    time.sleep(1.0)
    driver.save_screenshot(f"{CARPETA_EVIDENCIAS}/01_HU01_HU04_HU06_formulario_gps.png")

    # HU-03
    clic_seguro(driver, driver.find_element(By.ID, "btnCamara"))
    btn_capturar = wait.until(EC.element_to_be_clickable((By.ID, "btnCapturar")))
    time.sleep(1.2)
    clic_seguro(driver, btn_capturar)

    wait.until(EC.text_to_be_present_in_element((By.ID, "contadorFotos"), "1 / 5"))
    time.sleep(1.2)
    driver.save_screenshot(f"{CARPETA_EVIDENCIAS}/02_HU03_camara_y_evidencia_capturada.png")

    # HU-05, HU-07, HU-08
    assert driver.find_element(By.ID, "chkAnonimo").is_selected()
    clic_seguro(driver, btn_enviar)

    wait.until(EC.url_contains("/Incidentes/Confirmacion"))
    cuerpo = driver.find_element(By.TAG_NAME, "body").text
    match = re.search(r"SGL-\d{6}-\d{6}", cuerpo)
    assert match is not None

    time.sleep(1.5)
    driver.save_screenshot(f"{CARPETA_EVIDENCIAS}/03_HU02_HU07_HU08_confirmacion_token.png")
    ARCHIVO_TOKEN.write_text(match.group(), encoding="utf-8")


def test_e2e_validacion_no_anonimo_sin_contacto(driver):
    """HU-05: Rechaza reporte identificado si no se ingresa correo ni teléfono."""
    wait = WebDriverWait(driver, 15)
    driver.get(f"{BASE_URL}/Incidentes/Crear")

    Select(wait.until(EC.presence_of_element_located((By.ID, "TipoIncidenteId")))).select_by_index(1)
    Select(driver.find_element(By.ID, "ZonaId")).select_by_index(1)
    driver.find_element(By.ID, "Titulo").send_keys("Prueba validación contacto")
    driver.find_element(By.ID, "Descripcion").send_keys("Validando regla de denuncia identificada.")

    wait.until(EC.text_to_be_present_in_element((By.ID, "estadoUbicacion"), "Ubicación detectada"))

    clic_seguro(driver, driver.find_element(By.ID, "btnCamara"))
    btn_capturar = wait.until(EC.element_to_be_clickable((By.ID, "btnCapturar")))
    time.sleep(1.0)
    clic_seguro(driver, btn_capturar)
    wait.until(EC.text_to_be_present_in_element((By.ID, "contadorFotos"), "1 / 5"))

    clic_seguro(driver, driver.find_element(By.ID, "chkAnonimo"))
    wait.until(EC.visibility_of_element_located((By.ID, "datosDenunciante")))
    clic_seguro(driver, driver.find_element(By.ID, "btnEnviar"))

    alerta = wait.until(EC.visibility_of_element_located((By.CSS_SELECTOR, ".validation-summary-errors")))
    assert "correo o un teléfono" in alerta.text

    driver.execute_script("window.scrollTo(0, 0);")
    time.sleep(1.2)
    driver.save_screenshot(f"{CARPETA_EVIDENCIAS}/04_HU05_validacion_no_anonimo.png")


def test_e2e_consulta_token_inexistente(driver):
    """HU-02: Verifica respuesta controlada ante un token de seguimiento inexistente."""
    driver.get(f"{BASE_URL}/Incidentes/Confirmacion?token=SGL-202611-000000")
    assert "Confirmación" not in driver.title
    time.sleep(1.0)
    driver.save_screenshot(f"{CARPETA_EVIDENCIAS}/05_HU02_token_inexistente.png")
