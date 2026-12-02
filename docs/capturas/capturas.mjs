// Capturas de pantalla de la demo pública para el README.
// Uso: SALIDA=docs/capturas URL_DEMO=https://castilfootball.pablosrv.com node docs/capturas/capturas.mjs
// Lo ejecuta el workflow .github/workflows/capturas.yml.
import { chromium } from 'playwright';

const URL = process.env.URL_DEMO ?? 'https://castilfootball.pablosrv.com';
const SALIDA = process.env.SALIDA ?? 'docs/capturas';
const ID_CUENTA_DEMO = '64d000000000000000000001';
const espera = (ms) => new Promise((r) => setTimeout(r, ms));

const navegador = await chromium.launch();
const contexto = await navegador.newContext({
  viewport: { width: 1440, height: 900 },
  locale: 'es-ES',
  timezoneId: 'Europe/Madrid',
});
const pagina = await contexto.newPage();

async function ir(ruta) {
  await pagina.goto(URL + ruta, { waitUntil: 'networkidle' });
}

async function captura(nombre) {
  await pagina.waitForLoadState('networkidle').catch(() => {});
  await espera(1500);
  await pagina.screenshot({ path: `${SALIDA}/${nombre}.png` });
  console.log('captura', nombre, pagina.url());
}

// sin sesión
await ir('/');
await captura('inicio');
await ir('/login');
await captura('login');

// entrar con la cuenta de prueba
await pagina.getByRole('button', { name: /Visitante Demo/ }).click();
await pagina.getByRole('button', { name: /Iniciar Sesión/i }).click();
await pagina.waitForURL('**/dashboard', { timeout: 20000 });
await captura('dashboard');

await ir('/la-jornada');
await captura('jornada');
const botonPorra = pagina.getByRole('button', { name: /Hacer mi Porra/i }).first();
if (await botonPorra.count()) {
  await botonPorra.click();
  await espera(1200);
  await captura('porra');
  await pagina.keyboard.press('Escape');
}

await ir('/mis-porras');
await captura('mis-porras');
await ir('/ranking');
await captura('ranking');
await ir('/clasificacion');
await captura('clasificacion');

// el partido más reciente con comentarios entre las porras de la cuenta demo
const token = await pagina.evaluate(() => {
  for (const clave of Object.keys(sessionStorage)) {
    const valor = sessionStorage.getItem(clave) ?? '';
    if (valor.startsWith('eyJ')) return valor;
    try {
      const objeto = JSON.parse(valor);
      if (objeto?.token) return objeto.token;
    } catch {
      // no es JSON
    }
  }
  return null;
});
const respuesta = await pagina.request.get(`${URL}/api/porras/usuario/${ID_CUENTA_DEMO}`, {
  headers: token ? { Authorization: `Bearer ${token}` } : {},
});
const porras = respuesta.ok() ? await respuesta.json() : [];
for (const porra of porras.slice(0, 6)) {
  const r = await pagina.request.get(`${URL}/api/mensajes/partido/${porra.partidoId}`);
  if (r.ok() && (await r.json()).length > 0) {
    await ir(`/partido/${porra.partidoId}`);
    await captura('partido');
    break;
  }
}

await ir('/perfil');
await captura('perfil');

// móvil
const movil = await navegador.newContext({
  viewport: { width: 390, height: 844 },
  deviceScaleFactor: 2,
  isMobile: true,
  hasTouch: true,
  locale: 'es-ES',
});
const paginaMovil = await movil.newPage();
await paginaMovil.goto(URL + '/', { waitUntil: 'networkidle' });
await espera(1500);
await paginaMovil.screenshot({ path: `${SALIDA}/movil.png` });
console.log('captura movil');

await navegador.close();
