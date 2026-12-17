// Tower War oyun kurallari (Unity projesindeki C# scriptlerin karsiligi). Cizim ve girdi icermez.
(function (root) {
'use strict';
const N = 0, B = 1, R = 2;
const MAX_LEVEL = 60, BASE_RADIUS = 0.45, UNIT_SPEED = 1.6, CONTACT = 0.3, SPACING = 0.24;

const tier = level => level >= 40 ? 3 : level >= 20 ? 2 : 1;
const waveInterval = level => 1.2 + (0.65 - 1.2) * Math.min(1, Math.max(0, (level - 1) / 59));
const unitsPerSecond = level => tier(level) / waveInterval(level);
const dist = (a, b) => Math.hypot(a.x - b.x, a.y - b.y);

function segmentsIntersect(a, b, c, d) {
  const rx = b.x - a.x, ry = b.y - a.y, sx = d.x - c.x, sy = d.y - c.y;
  const den = rx * sy - ry * sx;
  if (Math.abs(den) < 1e-6) return false;
  const t = ((c.x - a.x) * sy - (c.y - a.y) * sx) / den;
  const u = ((c.x - a.x) * ry - (c.y - a.y) * rx) / den;
  return t >= 0 && t <= 1 && u >= 0 && u <= 1;
}
function distanceToSegment(p, a, b) {
  const dx = b.x - a.x, dy = b.y - a.y, l = dx * dx + dy * dy;
  const t = l < 1e-6 ? 0 : Math.min(1, Math.max(0, ((p.x - a.x) * dx + (p.y - a.y) * dy) / l));
  return Math.hypot(p.x - a.x - dx * t, p.y - a.y - dy * t);
}

class Game {
  constructor(level, random) {
    this.random = random || Math.random;
    this.time = 0;
    this.state = 'playing';
    this.lines = [];
    this.lanes = new Map();
    this.unitCount = 0;
    this.towers = level.towers.map((t, id) => ({
      id, x: t[0], y: t[1], team: t[2], level: t[3], timer: waveInterval(t[3]), out: [], punch: 0
    }));
    this.ai = new AI(this, R, level.ai);
  }

  // ---- hatlar
  find(from, to) { return from.out.find(l => l.to === to) || null; }
  evaluate(from, to) {
    if (!from || !to || from === to || from.team === N) return 'invalid';
    if (this.find(from, to)) return 'exists';
    if (from.out.length >= tier(from.level)) return 'noslot';
    return to.team === from.team && this.find(to, from) ? 'reversed' : 'created';
  }
  connect(from, to) {
    const result = this.evaluate(from, to);
    if (result === 'reversed') this.remove(this.find(to, from));
    if (result !== 'created' && result !== 'reversed') return false;
    const line = { from, to, born: this.time };
    this.lines.push(line);
    from.out.push(line);
    return true;
  }
  remove(line) {
    const i = this.lines.indexOf(line);
    if (i < 0) return;
    this.lines.splice(i, 1);
    line.from.out.splice(line.from.out.indexOf(line), 1);
  }
  /** Karsidan dusman hatti geliyorsa her taraf yalnizca kendi yarisini cizer. */
  ends(line) {
    const a = line.from, b = line.to, d = dist(a, b), ux = (b.x - a.x) / d, uy = (b.y - a.y) / d;
    const stop = this.find(b, a) ? d / 2 : d - BASE_RADIUS;
    return [{ x: a.x + ux * BASE_RADIUS, y: a.y + uy * BASE_RADIUS }, { x: a.x + ux * stop, y: a.y + uy * stop }];
  }
  cut(a, b, team) {
    const hit = this.lines.filter(l => l.from.team === team && segmentsIntersect(a, b, ...this.ends(l)));
    hit.forEach(l => this.remove(l));
    return hit.length;
  }
  nearestLine(p, max, team) {
    let best = null;
    for (const l of this.lines) {
      if (l.from.team !== team) continue;
      const d = distanceToSegment(p, ...this.ends(l));
      if (d <= max) { best = l; max = d; }
    }
    return best;
  }
  towerAt(p) {
    let best = null, bestD = 0.85;
    for (const t of this.towers) {
      const d = Math.hypot(p.x - t.x, p.y - t.y - 0.5);
      if (d <= bestD) { best = t; bestD = d; }
    }
    return best;
  }

  // ---- kuleler
  hit(tower, team) {
    if (team === tower.team) {
      if (tower.level < MAX_LEVEL) tower.level++;
      return;
    }
    tower.punch = 1;
    if (tower.level > 0) { // 0 hala sahibinindir
      tower.level--;
      while (tower.out.length > tier(tower.level)) this.remove(tower.out[tower.out.length - 1]);
      return;
    }
    tower.team = team;
    tower.level = 1;
    tower.timer = waveInterval(1);
    while (tower.out.length) this.remove(tower.out[tower.out.length - 1]);
    if (this.state !== 'playing') return;
    if (!this.towers.some(t => t.team === R)) this.state = 'won';
    else if (!this.towers.some(t => t.team === B)) this.state = 'lost';
  }

  // ---- birimler: koridor listeleri onden arkaya siralidir (hizlar esit)
  spawn(from, to) {
    const fwd = from.id < to.id, key = fwd ? from.id * 1000 + to.id : to.id * 1000 + from.id;
    let lane = this.lanes.get(key);
    if (!lane) this.lanes.set(key, lane = { f: [], b: [] });
    const length = dist(from, to), ux = (to.x - from.x) / length, uy = (to.y - from.y) / length;
    const count = tier(from.level);
    for (let i = 0; i < count; i++) {
      const side = (i - (count - 1) / 2) * SPACING;
      (fwd ? lane.f : lane.b).push({
        team: from.team, to, d: BASE_RADIUS, length, ux, uy,
        ox: from.x - uy * side, oy: from.y + ux * side, phase: this.random() * 8
      });
      this.unitCount++;
    }
  }
  step(dt) {
    if (this.state !== 'playing') return;
    this.time += dt;
    this.ai.update(dt);
    for (const t of this.towers) {
      t.punch = Math.max(0, t.punch - dt * 6);
      if (t.timer > 0) t.timer -= dt;
      if (t.timer > 0 || !t.out.length) continue; // sayac 0'da bekler: ac-kapa ile fazla birim cikmaz
      t.timer = waveInterval(t.level);
      for (const l of t.out) this.spawn(t, l.to);
    }
    const move = UNIT_SPEED * dt;
    for (const lane of this.lanes.values()) {
      for (const u of lane.f) u.d += move;
      for (const u of lane.b) u.d += move;
      this.collide(lane);
      this.arrive(lane.f);
      this.arrive(lane.b);
    }
  }
  collide({ f, b }) {
    for (let i = 0; i < f.length;) {
      let dead = false;
      for (let j = 0; j < b.length; j++) {
        if (f[i].d + b[j].d < f[i].length - CONTACT) break;
        if (f[i].team === b[j].team) continue;
        f.splice(i, 1);
        b.splice(j, 1);
        this.unitCount -= 2;
        dead = true;
        break;
      }
      if (!dead) i++;
    }
  }
  arrive(list) {
    while (list.length && list[0].d >= list[0].length - BASE_RADIUS) {
      const u = list.shift();
      this.unitCount--;
      this.hit(u.to, u.team);
    }
  }
}

/** Oyuncuyla ayni kurallarla oynar: once savunma, sonra bos slotlar, sonra verimsiz hatlari degistirme. */
class AI {
  constructor(game, team, [delay, think, actions, noise]) {
    Object.assign(this, { game, team, timer: delay, think, actions, noise });
  }
  update(dt) {
    this.timer -= dt;
    if (this.timer > 0) return;
    this.timer = this.think;
    for (let i = 0; i < this.actions; i++)
      if (!this.defend() && !this.useFreeSlot() && !this.switchLine()) return;
  }
  mine() { return this.game.towers.filter(t => t.team === this.team); }
  free(t) { return t.out.length < tier(t.level); }

  defend() {
    let victim = null, shortest = 14;
    for (const t of this.mine()) {
      const time = this.timeUntilFall(t);
      if (time < shortest && (this.blockTarget(t) || this.helper(t))) { victim = t; shortest = time; }
    }
    if (!victim) return false;
    const attacker = this.blockTarget(victim);
    if (attacker) return this.game.connect(victim, attacker);
    const helper = this.helper(victim);
    if (!this.free(helper)) this.game.remove(this.weakest(helper));
    return this.game.connect(helper, victim);
  }
  blockTarget(victim) {
    if (!this.free(victim)) return null;
    let best = null, bestRate = 0;
    for (const l of this.game.lines) {
      if (l.to !== victim || l.from.team === this.team || this.game.find(victim, l.from)) continue;
      const rate = this.rate(l);
      if (rate > bestRate) { bestRate = rate; best = l.from; }
    }
    return best;
  }
  helper(victim) {
    let best = null, bestScore = -Infinity;
    for (const c of this.mine()) {
      if (c === victim || this.game.find(c, victim) || this.timeUntilFall(c) < 14) continue;
      if (!this.free(c) && !this.weakest(c)) continue;
      const score = c.level * 0.5 - dist(c, victim) * 2 + (this.free(c) ? 12 : 0);
      if (score > bestScore) { bestScore = score; best = c; }
    }
    return best;
  }
  useFreeSlot() {
    let from = null, pick = { to: null, score: -Infinity };
    for (const t of this.mine()) {
      if (!this.free(t)) continue;
      const p = this.bestTarget(t);
      if (p.to && p.score > pick.score) { pick = p; from = t; }
    }
    return !!from && this.game.connect(from, pick.to);
  }
  switchLine() {
    for (const from of this.mine()) {
      const weak = this.weakest(from);
      if (!weak) continue;
      const p = this.bestTarget(from);
      if (!p.to || p.score < this.score(from, weak.to) + 10) continue;
      this.game.remove(weak);
      return this.game.connect(from, p.to);
    }
    return false;
  }
  weakest(from) {
    let best = null, low = Infinity;
    for (const l of from.out) {
      if (this.game.time - l.born < 7 || this.game.find(l.to, from)) continue;
      const s = this.score(from, l.to);
      if (s < low) { low = s; best = l; }
    }
    return best;
  }
  bestTarget(from) {
    let to = null, score = -Infinity;
    for (const t of this.game.towers) {
      if (t === from || this.game.find(from, t)) continue;
      if (t.team === this.team && this.game.find(t, from)) continue;
      const s = this.score(from, t) + this.game.random() * this.noise;
      if (s > score) { score = s; to = t; }
    }
    return { to, score };
  }
  score(from, to) {
    const d = dist(from, to);
    if (to.team === this.team) {
      if (to.level >= MAX_LEVEL) return -100;
      const next = to.level < 20 ? 20 : to.level < 40 ? 40 : MAX_LEVEL;
      return 20 - d * 2 - (next - to.level) * 0.4 - (to.level < from.level ? 4 : 0);
    }
    return 34 - to.level - d * 2 + this.incoming(to, true) * 4 - this.incoming(to, false) * 3 + (to.team === N ? 4 : 0);
  }
  incoming(t, ours) {
    let r = 0;
    for (const l of this.game.lines)
      if (l.to === t && (l.from.team === this.team) === ours) r += this.rate(l);
    return r;
  }
  rate(l) {
    let r = unitsPerSecond(l.from.level);
    if (l.to.team !== l.from.team && this.game.find(l.to, l.from)) r -= unitsPerSecond(l.to.level);
    return Math.max(0, r);
  }
  timeUntilFall(t) {
    const net = this.incoming(t, false) - this.incoming(t, true);
    return net <= 0.01 ? Infinity : (t.level + 1) / net;
  }
}

root.TW = { Game, AI, N, B, R, tier, unitsPerSecond };
})(typeof window === 'undefined' ? globalThis : window);
