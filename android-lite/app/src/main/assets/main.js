// Cizim, dokunmatik/fare girdisi ve bolum akisi.
'use strict';
const { Game, N, B, R, tier } = TW;
const canvas = document.getElementById('c'), ctx = canvas.getContext('2d');
const $ = id => document.getElementById(id);
const TEAM = ['Gray', 'Blue', 'Red'], COLOR = ['#9ea3ab', '#338ff2', '#e63833'];
const LABEL = [1.48, 1.80, 2.16], UNIT_PPU = 250, TOWER_PPU = 300, CELL = 192, FRAMES = 8;

const images = {};
let view = { s: 1, w: 1, h: 1 }, cache = {}, background = null;
let game = null, levelIndex = 0, resultShown = false;

const toScreen = p => ({ x: view.w / 2 + p.x * view.s, y: view.h / 2 - p.y * view.s });
const toWorld = e => {
  const k = canvas.width / canvas.clientWidth;
  return { x: (e.clientX * k - view.w / 2) / view.s, y: (view.h / 2 - e.clientY * k) / view.s };
};

function loadImages() {
  const list = [];
  for (const t of TEAM) for (let i = 1; i <= 3; i++) list.push(['T' + t + i, `Towers/Tower_${t}_${i}.png`]);
  for (const t of ['Blue', 'Red']) list.push(['U' + t, `Units/Unit_${t}_Walk.png`]);
  for (const m of ['Forest', 'Autumn', 'Winter', 'Dusk']) list.push(['M' + m, `Backgrounds/Map_${m}.jpg`]);
  return Promise.all(list.map(([key, src]) => new Promise((ok, fail) => {
    const img = new Image();
    img.onload = () => { images[key] = img; ok(); };
    img.onerror = () => fail(new Error('Görsel yüklenemedi: ' + src));
    img.src = src;
  })));
}

// ---- gorunum: sprite'lar ekran olcusunde bir kez hazirlanir, sonra birebir cizilir
function offscreen(w, h, draw) {
  const c = document.createElement('canvas');
  c.width = Math.max(1, Math.ceil(w));
  c.height = Math.max(1, Math.ceil(h));
  const g = c.getContext('2d');
  g.imageSmoothingQuality = 'high';
  draw(g, c);
  return c;
}
function resize() {
  const ratio = Math.min(window.devicePixelRatio || 1, 2);
  canvas.width = Math.round(innerWidth * ratio);
  canvas.height = Math.round(innerHeight * ratio);
  const aspect = canvas.width / canvas.height;
  view = { w: canvas.width, h: canvas.height, s: canvas.height / Math.max(11.25, 18.4 / aspect) };
  cache = {};
  for (const t of TEAM) for (let i = 1; i <= 3; i++) {
    const img = images['T' + t + i], k = view.s / TOWER_PPU;
    cache['T' + t + i] = offscreen(img.width * k, img.height * k, (g, c) => g.drawImage(img, 0, 0, c.width, c.height));
  }
  for (const t of ['Blue', 'Red']) for (let f = 0; f < FRAMES; f++) for (const flip of [0, 1]) {
    const size = CELL * view.s / UNIT_PPU;
    cache['U' + t + f + flip] = offscreen(size, size, (g, c) => {
      if (flip) { g.translate(c.width, 0); g.scale(-1, 1); }
      g.drawImage(images['U' + t], f * CELL, 0, CELL, CELL, 0, 0, c.width, c.height);
    });
  }
  paintBackground();
}
function paintBackground() {
  const img = images['M' + LEVELS[levelIndex].map];
  background = offscreen(view.w, view.h, g => {
    const k = Math.max(view.w / img.width, view.h / img.height);
    g.drawImage(img, (view.w - img.width * k) / 2, (view.h - img.height * k) / 2, img.width * k, img.height * k);
  });
}

// ---- bolum akisi
function save(i) { try { localStorage.setItem('towerwar.level', i); } catch (e) { /* kayit yoksa oyun yine calisir */ } }
function saved() { try { return parseInt(localStorage.getItem('towerwar.level'), 10) || 0; } catch (e) { return 0; } }
function load(i) {
  levelIndex = Math.max(0, Math.min(LEVELS.length - 1, i));
  save(levelIndex);
  game = new Game(LEVELS[levelIndex]);
  resultShown = false;
  endGesture();
  $('level').textContent = `Level ${levelIndex + 1} / ${LEVELS.length}`;
  $('name').textContent = LEVELS[levelIndex].name;
  $('panel').className = '';
  paintBackground();
}
function showResult() {
  resultShown = true;
  endGesture();
  const won = game.state === 'won', last = levelIndex === LEVELS.length - 1;
  if (won && !last) save(levelIndex + 1);
  $('title').textContent = !won ? 'Bölüm Başarısız' : last ? 'Tüm Bölümler Tamamlandı!' : 'Bölüm Tamamlandı';
  $('action').textContent = !won ? 'Tekrar Dene' : last ? 'Baştan Oyna' : 'Sonraki Level';
  $('action').onclick = () => load(!won ? levelIndex : last ? 0 : levelIndex + 1);
  $('panel').className = won ? 'open' : 'open lost';
}
$('restart').onclick = () => load(levelIndex);

// ---- girdi
let gesture = null; // { id, source } hat cekme | { id, trail } kesme
function endGesture() { gesture = null; }
canvas.addEventListener('pointerdown', e => {
  if (!game || game.state !== 'playing') return;
  const p = toWorld(e);
  if (e.button === 2) { game.remove(game.nearestLine(p, 0.35, B)); return; }
  if (gesture) return; // yalnizca ilk parmak
  const t = game.towerAt(p);
  gesture = t && t.team === B ? { id: e.pointerId, source: t, p } : { id: e.pointerId, trail: [p], p };
  try { canvas.setPointerCapture(e.pointerId); } catch (err) { /* sentetik olaylarda olmayabilir */ }
});
canvas.addEventListener('pointermove', e => {
  if (!gesture || e.pointerId !== gesture.id) return;
  const p = toWorld(e);
  if (gesture.trail) {
    game.cut(gesture.p, p, B);
    gesture.trail.push(p);
    if (gesture.trail.length > 12) gesture.trail.shift();
  }
  gesture.p = p;
});
canvas.addEventListener('pointerup', e => {
  if (!gesture || e.pointerId !== gesture.id) return;
  const p = toWorld(e);
  if (gesture.trail) game.cut(gesture.p, p, B);
  else if (gesture.source.team === B) game.connect(gesture.source, game.towerAt(p));
  endGesture();
});
canvas.addEventListener('pointercancel', endGesture);
addEventListener('contextmenu', e => e.preventDefault());

// ---- cizim
function drawFlow(a, b, color, alpha) {
  const p = toScreen(a), q = toScreen(b), s = view.s;
  const length = Math.hypot(q.x - p.x, q.y - p.y);
  if (length < 2) return;
  ctx.save();
  ctx.translate(p.x, p.y);
  ctx.rotate(Math.atan2(q.y - p.y, q.x - p.x));
  ctx.beginPath();
  ctx.rect(0, -0.17 * s, length, 0.34 * s);
  ctx.clip();
  ctx.fillStyle = ctx.strokeStyle = color;
  ctx.globalAlpha = 0.42 * alpha;
  ctx.fillRect(0, -0.12 * s, length, 0.24 * s);
  ctx.globalAlpha = alpha;
  ctx.lineWidth = 0.075 * s;
  ctx.beginPath();
  const gap = 0.55 * s, w = 0.09 * s;
  for (let x = (performance.now() / 1000 * 0.9 * s) % gap - gap; x < length + gap; x += gap) {
    ctx.moveTo(x - w, -w); ctx.lineTo(x, 0); ctx.lineTo(x - w, w);
  }
  ctx.stroke();
  ctx.restore();
}
function drawRing(t) {
  const p = toScreen(t), s = view.s;
  ctx.beginPath();
  ctx.ellipse(p.x, p.y, 0.8 * s, 0.4 * s, 0, 0, 7);
  ctx.fillStyle = COLOR[t.team]; ctx.globalAlpha = 0.25; ctx.fill();
  ctx.globalAlpha = 1; ctx.strokeStyle = COLOR[t.team]; ctx.lineWidth = 0.07 * s; ctx.stroke();
}
function drawTower(t) {
  const img = cache['T' + TEAM[t.team] + tier(t.level)], p = toScreen(t), k = 0.06 * t.punch;
  const w = img.width * (1 + k), h = img.height * (1 - k);
  ctx.drawImage(img, p.x - w / 2, p.y - h * (1 - 64 / 736), w, h);
}
function drawUnit(u, x, y) {
  const frame = Math.floor(u.phase + game.time * 14) % FRAMES, flip = u.ux < 0 ? 1 : 0;
  const img = cache['U' + TEAM[u.team] + frame + flip], p = toScreen({ x, y });
  const pivot = flip ? 1 - 84 / CELL : 84 / CELL;
  ctx.drawImage(img, p.x - img.width * pivot, p.y - img.height * (1 - 14 / CELL));
}
function drawLabel(t) {
  const s = view.s, n = tier(t.level), p = toScreen({ x: t.x, y: t.y + LABEL[n - 1] });
  const w = 0.64 * s, h = 0.32 * s;
  ctx.beginPath();
  ctx.roundRect(p.x - w / 2, p.y - h / 2, w, h, h / 2);
  ctx.fillStyle = 'rgba(18,21,31,.9)'; ctx.fill();
  ctx.strokeStyle = COLOR[t.team]; ctx.lineWidth = 0.035 * s; ctx.stroke();
  ctx.fillStyle = '#fff';
  ctx.font = `700 ${0.25 * s}px sans-serif`;
  ctx.fillText(t.level, p.x, p.y + 0.015 * s);
  for (let i = 0; i < n; i++) {
    const q = toScreen({ x: t.x + (i - (n - 1) / 2) * 0.24, y: t.y - 0.3 }), used = i < t.out.length;
    ctx.beginPath(); ctx.arc(q.x, q.y, 0.09 * s, 0, 7);
    ctx.fillStyle = 'rgba(0,0,0,.65)'; ctx.fill();
    ctx.beginPath(); ctx.arc(q.x, q.y, 0.06 * s, 0, 7);
    if (used) { ctx.fillStyle = COLOR[t.team]; ctx.fill(); }
    else { ctx.strokeStyle = '#fff'; ctx.lineWidth = 0.02 * s; ctx.stroke(); }
  }
}
function drawGesture() {
  if (!gesture) return;
  if (gesture.trail) {
    ctx.beginPath();
    gesture.trail.forEach((p, i) => { const q = toScreen(p); i ? ctx.lineTo(q.x, q.y) : ctx.moveTo(q.x, q.y); });
    ctx.strokeStyle = 'rgba(255,255,255,.9)'; ctx.lineWidth = 0.08 * view.s; ctx.lineJoin = 'round'; ctx.stroke();
    return;
  }
  const from = gesture.source;
  if (from.team !== B) { endGesture(); return; }
  let target = game.towerAt(gesture.p), ok = from.out.length < tier(from.level), end = gesture.p;
  if (target === from) target = null;
  if (target) { const r = game.evaluate(from, target); ok = r === 'created' || r === 'reversed'; end = target; }
  drawRing(from);
  if (target) drawRing(target);
  drawFlow(from, end, ok ? (target ? '#73f2ff' : '#ffffff') : '#ff594d', ok && !target ? 0.65 : 0.95);
}
function render() {
  ctx.globalAlpha = 1;
  ctx.drawImage(background, 0, 0);
  for (const l of game.lines) drawFlow(...game.ends(l), COLOR[l.from.team], 1);
  drawGesture();
  const items = game.towers.map(t => ({ y: t.y, t }));
  for (const lane of game.lanes.values()) for (const list of [lane.f, lane.b]) for (const u of list)
    items.push({ x: u.ox + u.ux * u.d, y: u.oy + u.uy * u.d, u });
  items.sort((a, b) => b.y - a.y);
  for (const i of items) i.t ? drawTower(i.t) : drawUnit(i.u, i.x, i.y);
  ctx.textAlign = 'center';
  ctx.textBaseline = 'middle';
  for (const t of game.towers) drawLabel(t);
}

let last = 0;
function frame(now) {
  // Uygulama arka plandan donunce oyun ileri atlamasin.
  const dt = Math.min(0.05, (now - last) / 1000);
  last = now;
  if (game.state === 'playing') game.step(dt);
  if (game.state !== 'playing' && !resultShown) showResult();
  render();
  requestAnimationFrame(frame);
}

loadImages().then(() => {
  levelIndex = Math.max(0, Math.min(LEVELS.length - 1, saved()));
  resize();
  addEventListener('resize', resize);
  load(levelIndex);
  last = performance.now();
  requestAnimationFrame(frame);
}).catch(e => { $('title').textContent = e.message; $('action').hidden = true; $('panel').className = 'open'; });
