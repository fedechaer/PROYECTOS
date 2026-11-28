import sys
os_root = sys.argv[1]
p = os_root + "/index.html"
s = open(p, encoding="utf-8").read()


def rep(a, b):
    global s
    if a not in s:
        raise SystemExit("No encontré: " + a[:80])
    s = s.replace(a, b, 1)


P1 = '''  <section id="antes-despues" style="padding-top:10px"><div class="wrap ad">
    <div>
      <p class="eyebrow">Antes y después</p>
      <h2>Del "¿precio?" al pedido listo</h2>
      <p class="lead">Deslizá para ver la diferencia: la misma consulta, sin web y con web.</p>
      <ul class="ad-list">
        <li><b>Antes:</b> preguntas repetidas, mensajes sin responder y pedidos que se pierden.</li>
        <li><b>Después:</b> la gente ve precios y horarios, elige y te llega un solo mensaje con todo.</li>
      </ul>
    </div>
    <div class="ad-box" id="adBox" style="--x:50%">
      <div class="ad-pane antes" aria-label="Antes: solo WhatsApp">
        <div class="ph-top"><span class="av">🧁</span><div><b>Tu negocio</b><small>WhatsApp · 23 sin leer</small></div></div>
        <div class="chat">
          <span class="msg">Hola! precio de las tortas?<i>18:02</i></span>
          <span class="msg">Tienen para hoy??<i>18:05</i></span>
          <span class="msg">A qué hora abren mañana<i>18:11</i></span>
          <span class="msg">Hacen envíos a Malvín?<i>18:20</i></span>
          <span class="msg">Hola?? 😅<i>18:34</i></span>
          <span class="msg">Se puede reservar para el sábado?<i>18:41</i></span>
          <span class="msg">Precio?<i>18:52</i></span>
        </div>
      </div>
      <div class="ad-pane despues" aria-label="Después: con tu web">
        <div class="ph-top web"><span class="av">🧁</span><div><b>Tu negocio</b><small><i class="dot"></i>Abierto · hasta las 20 h</small></div></div>
        <div class="webm">
          <div class="it"><span>Torta de chocolate</span><b>$ 1.200</b><em>+</em></div>
          <div class="it"><span>Cheesecake</span><b>$ 1.350</b><em>+</em></div>
          <div class="it"><span>Docena de alfajores</span><b>$ 480</b><em>+</em></div>
          <div class="it info">🛵 Envíos a Malvín, Buceo y Punta Gorda</div>
          <div class="it info">📅 Encargos con 2 días de anticipación</div>
          <span class="pedido">✅ Pedido: 1 torta de chocolate · retiro sábado 11 h · Total $ 1.200<i>18:02</i></span>
        </div>
      </div>
      <span class="ad-lbl a">Antes</span><span class="ad-lbl d">Después</span>
      <span class="ad-line"></span><span class="ad-knob">⇆</span>
      <input type="range" min="0" max="100" value="50" id="adRange" aria-label="Comparar antes y después">
    </div>
  </div></section>

'''
P2 = '''  <section id="cuestionario" style="padding-top:0"><div class="wrap">
    <div class="quiz">
      <div>
        <p class="eyebrow">En 3 preguntas</p>
        <h2>¿Qué necesita tu negocio?</h2>
        <p class="lead">Respondé rápido y te digo qué solución te sirve, con ejemplos de tu rubro.</p>
      </div>
      <div class="qz" id="qz">
        <div class="qz-q"><b>1. ¿De qué es tu negocio?</b><div class="qz-ops" data-q="rubro"></div></div>
        <div class="qz-q"><b>2. ¿Qué te gustaría resolver?</b><div class="qz-ops" data-q="meta"></div></div>
        <div class="qz-q"><b>3. ¿Cómo te contactan hoy?</b><div class="qz-ops" data-q="canal"></div></div>
        <div class="qz-res" id="qzRes" aria-live="polite"></div>
      </div>
    </div>
  </div></section>

'''
P4 = '''  <section id="preguntas" style="padding-top:0"><div class="wrap">
    <p class="eyebrow">Preguntas frecuentes</p>
    <h2>Lo que siempre me preguntan</h2>
    <div class="faq">
      <details><summary>¿Cuánto sale una web?</summary><p>Depende de lo que necesites: no es lo mismo una vidriera que una tienda con stock. Después de una charla corta te paso una propuesta con precio cerrado, sin sorpresas.</p></details>
      <details><summary>¿Cuánto tarda?</summary><p>Primero te muestro una versión funcionando para que la veas. Los plazos para tenerla publicada te los paso en la propuesta, según lo que armemos.</p></details>
      <details><summary>¿Necesito saber de computación?</summary><p>No. Yo me encargo de todo, y si querés cambiar precios o productos te dejo una forma simple de hacerlo, por ejemplo desde una planilla de Google.</p></details>
      <details><summary>¿Necesito un dominio propio (tunegocio.com.uy)?</summary><p>No es obligatorio para arrancar. Si querés uno, te ayudo a elegirlo y a conectarlo.</p></details>
      <details><summary>¿Se ve bien en el celular?</summary><p>Sí: todas las webs están pensadas primero para el celular, que es desde donde te va a ver la mayoría.</p></details>
      <details><summary>¿Los pedidos me llegan por WhatsApp?</summary><p>Sí. La web arma el pedido o la reserva con todos los datos y te llega como un solo mensaje a tu WhatsApp, también por mail si querés.</p></details>
    </div>
  </div></section>

'''
rep('  <section id="que-hago"', P1 + '  <section id="que-hago"')
rep('  <section id="ejemplos"', P2 + '  <section id="ejemplos"')
rep('''  <section style="padding-top:0"><div class="wrap">
    <div class="cta">''', P4 + '''  <section style="padding-top:0"><div class="wrap">
    <div class="cta">''')
rep('<script src="webs.js"></script>', '<script src="webs.js"></script>\n<script src="portada.js"></script>')
rep('<li><a href="#como-trabajo">Cómo trabajo</a></li>\n  </ul>', '<li><a href="#como-trabajo">Cómo trabajo</a></li>\n    <li><a href="#preguntas">Preguntas</a></li>\n  </ul>')
open(p, "w", encoding="utf-8").write(s)

css = '''
/* P1 · Antes y después */
.ad{display:grid;grid-template-columns:1fr 1fr;gap:40px;align-items:center}
.ad-list{list-style:none;display:grid;gap:10px;margin-top:-14px}
.ad-list li{background:var(--card);border:1px solid var(--line);border-radius:14px;padding:12px 16px;font-size:.95rem}
.ad-box{position:relative;height:440px;border-radius:24px;overflow:hidden;border:1px solid var(--line);background:#fff;user-select:none;touch-action:pan-y;box-shadow:0 18px 40px rgba(20,24,30,.08)}
.ad-pane{position:absolute;inset:0;display:flex;flex-direction:column}
.ad-pane.despues{clip-path:inset(0 0 0 var(--x))}
.ad-pane.antes{background:#efeae2}
.ad-pane.despues{background:#fff}
.ph-top{display:flex;align-items:center;gap:10px;padding:14px 16px;background:#075e54;color:#fff}
.ph-top.web{background:var(--ink)}
.ph-top .av{width:36px;height:36px;border-radius:50%;background:#fff;display:grid;place-items:center;font-size:1.1rem;flex:none}
.ph-top b{display:block;font-size:.95rem}
.ph-top small{font-size:.75rem;opacity:.85;display:flex;align-items:center;gap:6px}
.dot{width:8px;height:8px;border-radius:50%;background:#3ddc84;display:inline-block}
.chat{flex:1;padding:14px;display:flex;flex-direction:column;gap:8px;overflow:hidden}
.msg{align-self:flex-start;background:#fff;border-radius:0 10px 10px 10px;padding:7px 10px;font-size:.86rem;max-width:80%;box-shadow:0 1px 1px rgba(0,0,0,.08);display:flex;gap:8px;align-items:flex-end}
.msg i,.pedido i{font-style:normal;font-size:.68rem;color:#8a8f96;white-space:nowrap}
.webm{flex:1;padding:14px;display:flex;flex-direction:column;gap:8px}
.it{display:grid;grid-template-columns:1fr auto 28px;gap:10px;align-items:center;border:1px solid var(--line);border-radius:12px;padding:9px 12px;font-size:.88rem}
.it b{white-space:nowrap}
.it em{font-style:normal;width:28px;height:28px;border-radius:50%;background:var(--accent);color:#fff;display:grid;place-items:center;font-weight:700}
.it.info{grid-template-columns:1fr;background:var(--bg);border-color:transparent;font-size:.84rem}
.pedido{margin-top:auto;align-self:flex-end;background:#d9fdd3;border-radius:10px 0 10px 10px;padding:8px 10px;font-size:.84rem;max-width:88%;display:flex;gap:8px;align-items:flex-end}
.ad-lbl{position:absolute;top:76px;font-size:.72rem;font-weight:800;letter-spacing:.06em;text-transform:uppercase;background:rgba(21,23,26,.8);color:#fff;padding:4px 10px;border-radius:99px;pointer-events:none}
.ad-lbl.a{left:12px}.ad-lbl.d{right:12px}
.ad-line{position:absolute;top:0;bottom:0;left:var(--x);width:3px;background:#fff;box-shadow:0 0 0 1px rgba(0,0,0,.08);transform:translateX(-50%);pointer-events:none}
.ad-knob{position:absolute;top:50%;left:var(--x);transform:translate(-50%,-50%);width:44px;height:44px;border-radius:50%;background:#fff;box-shadow:0 4px 14px rgba(0,0,0,.2);display:grid;place-items:center;font-weight:800;color:var(--accent);pointer-events:none}
.ad-box input{position:absolute;inset:0;width:100%;height:100%;opacity:0;cursor:ew-resize;margin:0}

/* P2 · Cuestionario */
.quiz{display:grid;grid-template-columns:.8fr 1.2fr;gap:36px;align-items:start;background:var(--card);border:1px solid var(--line);border-radius:26px;padding:34px}
.qz{display:grid;gap:18px}
.qz-q b{display:block;margin-bottom:8px}
.qz-ops{display:flex;flex-wrap:wrap;gap:8px}
.qz-ops button{border:1.5px solid var(--line);background:var(--bg);border-radius:12px;padding:9px 13px;font:600 .9rem Inter,system-ui,sans-serif;color:var(--ink);cursor:pointer}
.qz-ops button.on{border-color:var(--accent);background:var(--accent-soft);color:var(--accent)}
.qz-res:empty{display:none}
.qz-res{background:var(--ink);color:#fff;border-radius:18px;padding:20px;display:grid;gap:12px}
.qz-res h3{font-family:'Bricolage Grotesque',sans-serif;font-size:1.4rem;line-height:1.15}
.qz-res p{color:#c3c8cf;font-size:.95rem}
.qz-ej{display:flex;gap:8px;flex-wrap:wrap}
.qz-ej a{background:rgba(255,255,255,.1);border-radius:99px;padding:6px 12px;font-size:.85rem;font-weight:600;text-decoration:none}
.qz-ej a:hover{background:rgba(255,255,255,.2)}
.qz-res .btn{justify-self:start}

/* P4 · Preguntas frecuentes */
.faq{display:grid;gap:10px;max-width:860px;margin-top:24px}
.faq details{background:var(--card);border:1px solid var(--line);border-radius:14px;padding:16px 18px}
.faq summary{font-weight:700;cursor:pointer;list-style:none;display:flex;justify-content:space-between;gap:12px}
.faq summary::-webkit-details-marker{display:none}
.faq summary::after{content:"+";color:var(--accent);font-size:1.4rem;line-height:1}
.faq details[open] summary::after{content:"–"}
.faq details p{color:var(--muted);margin-top:8px}

@media(max-width:900px){.ad,.quiz{grid-template-columns:1fr}.quiz{padding:24px}.ad-box{height:420px}}
@media(max-width:520px){.quiz{padding:20px;border-radius:20px}.msg,.pedido{font-size:.8rem}.it{font-size:.82rem;padding:8px 10px}}
'''
open(os_root + "/estilos.css", "a", encoding="utf-8").write(css)
print("ok")
