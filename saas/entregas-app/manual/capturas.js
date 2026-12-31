const { chromium } = require('playwright');
const B = process.env.APP_URL || 'http://127.0.0.1:5080', OUT = __dirname + '/img/';
// El navegador sin interfaz muestra "Choose File" en inglés: para las capturas se pinta como en un celular en español.
const ES = p => p.evaluate(() => document.querySelectorAll('input[type=file]').forEach(i => {
  if (i.dataset.es) return; i.dataset.es = 1;
  const cam = i.hasAttribute('capture');
  const s = document.createElement('div');
  s.textContent = cam ? '📷  Sacar foto' : '📄  Elegir archivo';
  s.style.cssText = 'padding:12px 14px;border:1px dashed #b9c6d2;border-radius:10px;color:#14202b;font-weight:600;background:#fff';
  i.style.display = 'none'; i.after(s);
}));
async function login(ctx, email) {
  const p = await ctx.newPage();
  await p.goto(B + '/'); await p.fill('#login [name=email]', email); await p.fill('#login [name=password]', 'demo1234');
  await p.click('#login button[type=submit], #login .btn'); await p.waitForLoadState('networkidle'); await p.waitForTimeout(800);
  return p;
}
(async () => {
  const br = await chromium.launch({ args: ['--lang=es-419'] });
  // Foto de ejemplo para el cierre
  const tmp = await br.newPage({ viewport: { width: 640, height: 480 } });
  await tmp.setContent('<div style="width:640px;height:480px;background:linear-gradient(135deg,#c9d6df,#52616b);display:flex;align-items:center;justify-content:center;font:bold 40px sans-serif;color:#fff">Equipo</div>');
  await tmp.screenshot({ path: OUT + '_foto.jpg', type: 'jpeg' }); await tmp.close();

  // Login (celular)
  const mov = await br.newContext({ viewport: { width: 390, height: 760 }, deviceScaleFactor: 2, isMobile: true, hasTouch: true, locale: 'es-UY' });
  const pl = await mov.newPage(); await pl.goto(B + '/'); await pl.waitForTimeout(500);
  await pl.fill('#login [name=email]', 'pablo@demo.uy'); await pl.fill('#login [name=password]', '••••••••');
  await pl.evaluate(() => { document.querySelector('.demo')?.remove();
    document.querySelectorAll('button').forEach(b => { if (/Crear empresa/.test(b.textContent) && !b.closest('form')) b.parentElement.style.display = 'none'; }); });
  await pl.screenshot({ path: OUT + '01-ingresar.png' }); await pl.close();

  // Oficina (PC)
  const pc = await br.newContext({ viewport: { width: 1280, height: 800 }, deviceScaleFactor: 2, locale: 'es-UY' });
  const of = await login(pc, 'service@demo.uy');
  await of.screenshot({ path: OUT + '02-panel.png' });
  await of.click('#btnNueva'); await of.waitForTimeout(400);
  await of.locator('#dlgNueva').screenshot({ path: OUT + '03-nueva.png' });
  await of.keyboard.press('Escape'); await of.waitForTimeout(300);
  await of.locator('#clientes button, #clientes [data-cliente]').first().click(); await of.waitForTimeout(700);
  await of.locator('#dlgFichaCliente').screenshot({ path: OUT + '04-ficha-cliente.png' });
  await of.keyboard.press('Escape'); await of.waitForTimeout(300);
  await of.click('#btnNuevoChofer'); await of.waitForTimeout(400);
  await of.locator('#dlgChofer').screenshot({ path: OUT + '05-tecnico-nuevo.png' });
  await of.keyboard.press('Escape'); await of.waitForTimeout(300);
  await of.click('#btnImportar'); await of.waitForTimeout(300); await of.click('[data-imp=historial]'); await of.waitForTimeout(300);
  await ES(of); await of.locator('#dlgImportar').screenshot({ path: OUT + '06-importar.png' });

  // Técnico (celular)
  const tec = await login(mov, 'pablo@demo.uy');
  await tec.screenshot({ path: OUT + '07-tecnico-lista.png' });
  await tec.locator('#lista button[data-id]').first().click(); await tec.waitForTimeout(700);
  await ES(tec); await tec.screenshot({ path: OUT + '08-visita.png' });
  if (await tec.locator('#fotoAntes').isVisible().catch(() => false) || await tec.locator('#bloqueAntes').isVisible()) await tec.setInputFiles('#fotoAntes', OUT + '_foto.jpg');
  await tec.locator('#choices button').first().click();
  await tec.fill('#trabajo', 'Limpieza de quemador y cambio de termocupla. Queda funcionando.').catch(() => {});
  await tec.setInputFiles('#fotoDespues', OUT + '_foto.jpg').catch(() => {});
  await tec.fill('#recibio', 'María Pérez').catch(() => {});
  await tec.locator('#choices').scrollIntoViewIfNeeded(); await tec.evaluate(() => document.querySelector('#choices').scrollIntoView({ block: 'start' })); await tec.evaluate(() => scrollBy(0, -60));
  await tec.screenshot({ path: OUT + '09-cierre.png' });
  await tec.evaluate(() => document.querySelector('#bloqueRecibe').scrollIntoView({ block: 'start' }));
  await tec.waitForTimeout(300);
  const c = await tec.locator('#firma').boundingBox();
  if (c) { await tec.mouse.move(c.x + 30, c.y + c.height * .6); await tec.mouse.down();
    const pts = [[0,.62],[.04,.3],[.08,.25],[.1,.45],[.09,.7],[.13,.5],[.18,.42],[.2,.6],[.24,.45],[.28,.6],[.31,.4],[.33,.62],[.38,.48],[.44,.55],[.5,.35],[.53,.6],[.58,.45],[.64,.58],[.7,.42],[.76,.55],[.82,.5]];
    for (const [x, y] of pts) await tec.mouse.move(c.x + 20 + x * c.width, c.y + y * c.height, { steps: 4 });
    await tec.mouse.up(); }
  await tec.waitForTimeout(500);
  await tec.screenshot({ path: OUT + '09b-firma.png' });
  await tec.click('#confirmar'); await tec.waitForTimeout(1500);
  await tec.screenshot({ path: OUT + '10-listo.png' });
  const wa = await tec.getAttribute('#listoWa', 'href');
  const url = decodeURIComponent(wa).match(/https?:\/\/\S+comprobante\.html\?t=[\w-]+/)[0];
  const cp = await mov.newPage(); await cp.goto(url); await cp.waitForTimeout(1200);
  await cp.screenshot({ path: OUT + '11-comprobante.png', fullPage: true });
  console.log('ok', url);
  await br.close();
})().catch(e => { console.error(e); process.exit(1); });
