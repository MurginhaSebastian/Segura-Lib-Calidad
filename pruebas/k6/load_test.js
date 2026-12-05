import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
  stages: [
    { duration: '10s', target: 50 }, 
    { duration: '20s', target: 50 }, 
    { duration: '5s', target: 0 },
  ],
  thresholds: {
    http_req_duration: ['p(95)<3000'],
    http_req_failed: ['rate<0.01'],
  },
};

const BASE_URL = 'http://localhost:5133';
const TOKEN_VALIDO = (__ENV.SEGURALIB_TEST_TOKEN || '').trim();

export function setup() {
  if (!/^SGL-\d{6}-\d{6}$/.test(TOKEN_VALIDO)) {
    throw new Error('Ejecuta Selenium y carga SEGURALIB_TEST_TOKEN según el README.');
  }
  const confirmacion = http.get(`${BASE_URL}/Incidentes/Confirmacion?token=${TOKEN_VALIDO}`);
  if (confirmacion.status !== 200) {
    throw new Error(`El código de demostración devolvió HTTP ${confirmacion.status}. Ejecuta Selenium contra la base actual.`);
  }
}

export default function () {
  const resHome = http.get(`${BASE_URL}/`);
  check(resHome, {
    'Inicio status 200': (r) => r.status === 200,
  });

  const resCrear = http.get(`${BASE_URL}/Incidentes/Crear`);
  check(resCrear, {
    'Crear incidente status 200': (r) => r.status === 200,
  });

  const resConfirmacion = http.get(`${BASE_URL}/Incidentes/Confirmacion?token=${TOKEN_VALIDO}`);
  check(resConfirmacion, {
    'Consulta token status 200': (r) => r.status === 200,
  });

  sleep(0.5);
}

export function handleSummary(data) {
  const m = data.metrics;
  const reqs = m.http_reqs?.values?.count ?? 0;
  const rps = (m.http_reqs?.values?.rate ?? 0).toFixed(2);
  const failRate = ((m.http_req_failed?.values?.rate ?? 0) * 100).toFixed(2);
  const avgMs = (m.http_req_duration?.values?.avg ?? 0).toFixed(2);
  const medMs = (m.http_req_duration?.values?.med ?? 0).toFixed(2);
  const p95Ms = (m.http_req_duration?.values['p(95)'] ?? 0).toFixed(2);
  const maxMs = (m.http_req_duration?.values?.max ?? 0).toFixed(2);
  const iters = m.iterations?.values?.count ?? 0;
  const vusMax = m.vus_max?.values?.max ?? 50;

  const checks = Object.values(data.root_group?.checks ?? {});
  const checkRows = checks
    .map((c) => {
      const total = (c.passes ?? 0) + (c.fails ?? 0);
      const ok = (c.fails ?? 0) === 0;
      return `
        <tr>
          <td>${c.name}</td>
          <td>${c.passes ?? 0} / ${total}</td>
          <td style="color:${ok ? '#15803d' : '#b91c1c'};font-weight:600;">${ok ? 'Aprobado' : 'Fallido'}</td>
        </tr>`;
    })
    .join('');

  const html = `<!DOCTYPE html>
<html lang="es">
<head>
  <meta charset="UTF-8" />
  <title>Resumen de Carga - SeguraLib (k6)</title>
  <style>
    body { font-family: Segoe UI, Arial, sans-serif; background: #f8fafc; color: #0f172a; margin: 32px; }
    .wrap { max-width: 860px; margin: 0 auto; background: #ffffff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 24px; }
    h1 { margin: 0 0 6px; font-size: 22px; }
    p.sub { margin: 0 0 20px; color: #475569; font-size: 14px; }
    .grid { display: grid; grid-template-columns: repeat(4, 1fr); gap: 12px; margin-bottom: 22px; }
    .card { background: #f1f5f9; border-radius: 10px; padding: 14px; }
    .card .lbl { font-size: 12px; color: #475569; }
    .card .val { font-size: 20px; font-weight: 700; margin-top: 4px; color: #0f172a; }
    table { width: 100%; border-collapse: collapse; margin-top: 8px; }
    th, td { text-align: left; padding: 10px 12px; border-bottom: 1px solid #e2e8f0; font-size: 14px; }
    th { background: #f8fafc; color: #334155; font-weight: 600; }
    .meta { margin-top: 16px; font-size: 13px; color: #475569; }
  </style>
</head>
<body>
  <div class="wrap">
    <h1>Reporte Resumen de Carga — SeguraLib</h1>
    <p class="sub">Escenario: hasta ${vusMax} VUs en 3 etapas (35 s) · Objetivo: ${BASE_URL}</p>

    <div class="grid">
      <div class="card"><div class="lbl">Peticiones HTTP</div><div class="val">${reqs}</div></div>
      <div class="card"><div class="lbl">Tasa de Error</div><div class="val">${failRate}%</div></div>
      <div class="card"><div class="lbl">Latencia Promedio</div><div class="val">${avgMs} ms</div></div>
      <div class="card"><div class="lbl">Percentil p(95)</div><div class="val">${p95Ms} ms</div></div>
    </div>

    <table>
      <thead>
        <tr><th>Verificación / Endpoint</th><th>Aprobadas</th><th>Estado</th></tr>
      </thead>
      <tbody>${checkRows}</tbody>
    </table>

    <div class="meta">
      <strong>Iteraciones:</strong> ${iters} · <strong>Rendimiento:</strong> ${rps} req/s ·
      <strong>Mediana:</strong> ${medMs} ms · <strong>Máximo:</strong> ${maxMs} ms ·
      <strong>Umbral p(95):</strong> &lt; 3000 ms
    </div>
  </div>
</body>
</html>`;

  return {
    'resultados-locales/reporte_carga_k6.html': html,
  };
}
