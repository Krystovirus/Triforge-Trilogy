// The cards' moving backdrops, each style with its own: a night sky with stars that twinkle, the Dark World's clouds with lightning far behind
// them, a forest with a canopy in the wind and fireflies. They come from Immersive Hyrule (by Beardmo), and Card.fx draws the
// same in the game's menus. One small WebGL picture holds all cards in sight, its dots two or three pixels of the page wide; each card shows its part.
// Without WebGL, or on a device too slow for it, the clouds of new.css (.drift) go on alone. Nothing is drawn while a game runs, the page is
// hidden, or the player wants no motion. Its own setting: "Additional effects in cards".
(() => {
  const BEAT = 3.7, SLOW = 12, TOO_SLOW = 30;   // (ms for all cards once, the usual one of those timed: half as often, or not at all)
  const root = document.documentElement, has = c => root.classList.contains(c);
  const dots = () => has('forest') ? 2 : 3;   // (how wide a dot is: leaves need finer ones)
  const on = () => gl !== null && has('new') && has('moves') && has('effects') && !has('playing') && !document.body.classList.contains('calm') && !document.hidden;
  const chance = (a, b) => { const v = Math.sin(a * 127.1 + b * 311.7) * 43758.5453; return v - Math.floor(v); };
  const start = performance.now() - 2e4 - Math.random() * 1e6, times = [];   // (another sky each time)
  let gl, sheet, places = {}, last = 0, timer = 0, tries = 0, every = 1000 / 24;                // gl: undefined not made yet, null can't be

  // The style's own pictures, as the page's style sheet has them (its colors may be another style's now: read from its text).
  const pictures = {};
  function make() {
    for (const sheet of document.styleSheets) for (const rule of sheet.cssRules) for (const k of ['--canopy', '--leaves'])
      pictures[k] ??= rule.style?.getPropertyValue(k).match(/url\(["']?(.+?)["']?\)/)?.[1].replaceAll('\\', '');   // (WebKit gives the address with its signs escaped)
    gl = null;
    sheet = document.createElement('canvas');
    const g = sheet.getContext('webgl2', { antialias: false, alpha: false, powerPreference: 'low-power' });
    if (!g) return;
    const p = g.createProgram();
    for (const [kind, code] of [[g.VERTEX_SHADER, '#version 300 es\nin vec2 v; void main() { gl_Position = vec4(v, 0, 1); }'], [g.FRAGMENT_SHADER, SHADER]]) {
      const s = g.createShader(kind);
      g.shaderSource(s, code);
      g.compileShader(s);
      g.attachShader(p, s);
    }
    g.linkProgram(p);
    if (!g.getProgramParameter(p, g.LINK_STATUS)) { console.warn('cards', g.getProgramInfoLog(p)); return; }
    g.useProgram(p);
    for (const k of ['From', 'Size', 'Seed', 'Time', 'Ground', 'Bolt']) places[k] = g.getUniformLocation(p, k);
    g.bindBuffer(g.ARRAY_BUFFER, g.createBuffer());
    g.bufferData(g.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), g.STATIC_DRAW);
    const v = g.getAttribLocation(p, 'v');
    g.enableVertexAttribArray(v);
    g.vertexAttribPointer(v, 2, g.FLOAT, false, 0, 0);
    const texture = (unit, name, filter) => {
      g.activeTexture(g.TEXTURE0 + unit);
      g.bindTexture(g.TEXTURE_2D, g.createTexture());
      for (const k of [g.TEXTURE_WRAP_S, g.TEXTURE_WRAP_T]) g.texParameteri(g.TEXTURE_2D, k, g.REPEAT);
      for (const k of [g.TEXTURE_MIN_FILTER, g.TEXTURE_MAG_FILTER]) g.texParameteri(g.TEXTURE_2D, k, filter);
      g.uniform1i(g.getUniformLocation(p, name), unit);
    };
    g.pixelStorei(g.UNPACK_ALIGNMENT, 1);
    g.pixelStorei(g.UNPACK_COLORSPACE_CONVERSION_WEBGL, g.NONE);
    texture(0, 'Clouds', g.LINEAR);
    g.texImage2D(g.TEXTURE_2D, 0, g.R8, 256, 256, 0, g.RED, g.UNSIGNED_BYTE, clouds());
    // (the forest's leaves, tools/launcher_look.py: new.css has the two pictures in it)
    [['Canopy', '--canopy', 256], ['Garland', '--leaves', 40]].forEach(([name, from, high], i) => {
      texture(i + 1, name, g.NEAREST);
      g.texImage2D(g.TEXTURE_2D, 0, g.RGBA, 256, high, 0, g.RGBA, g.UNSIGNED_BYTE, new Uint8Array(256 * high * 4));
      const picture = new Image();
      picture.onload = () => { g.activeTexture(g.TEXTURE1 + i); g.texImage2D(g.TEXTURE_2D, 0, g.RGBA, g.RGBA, g.UNSIGNED_BYTE, picture); };
      picture.src = pictures[from];
    });
    sheet.addEventListener('webglcontextlost', () => { gl = null; still(); });
    gl = g;
  }

  // The clouds of the game's own noise (Hd/EnhNoise.cs, its A), with .NET's numbers from a seed, so that they are the same here.
  function clouds() {
    const N = 256, MOST = 2147483647;
    const numbers = seed => {
      const a = new Int32Array(56);
      let mj = 161803398 - seed, mk = 1, i, ii = 0, n = 0, m = 21;
      a[55] = mj;
      for (i = 1; i < 55; i++) { if ((ii += 21) >= 55) ii -= 55; a[ii] = mk; mk = mj - mk; if (mk < 0) mk += MOST; mj = a[ii]; }
      for (let k = 1; k < 5; k++) for (i = 1; i < 56; i++) { let o = i + 30; if (o >= 55) o -= 55; a[i] -= a[1 + o]; if (a[i] < 0) a[i] += MOST; }
      return () => { if (++n >= 56) n = 1; if (++m >= 56) m = 1; let r = a[n] - a[m]; if (r === MOST) r--; if (r < 0) r += MOST; a[n] = r; return r / MOST; };
    };
    const ease = t => t * t * t * (t * (t * 6 - 15) + 10);
    const periodic = (period, seed) => {
      const next = numbers(seed), net = Float32Array.from({ length: period * period }, next), out = new Float32Array(N * N), cell = N / period;
      for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
        const ix = Math.floor(x / cell), iy = Math.floor(y / cell), u = ease(x / cell - ix), v = ease(y / cell - iy), x1 = (ix + 1) % period, y1 = (iy + 1) % period;
        const a = net[iy * period + ix], b = net[iy * period + x1], c = net[y1 * period + ix], d = net[y1 * period + x1];
        out[y * N + x] = a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
      }
      return out;
    };
    const read = (a, x, y) => {
      const ix = Math.floor(x), iy = Math.floor(y), u = x - ix, v = y - iy, l = ix & 255, r = (ix + 1) & 255, t = (iy & 255) * N, b = ((iy + 1) & 255) * N;
      const p = a[t + l] + (a[t + r] - a[t + l]) * u, q = a[b + l] + (a[b + r] - a[b + l]) * u;
      return p + (q - p) * v;
    };
    const parts = [[periodic(4, 101), .6], [periodic(8, 103), .28], [periodic(16, 107), .09], [periodic(32, 109), .03]], wx = periodic(4, 211), wy = periodic(4, 223);
    const sum = new Float32Array(N * N);
    let lo = 9, hi = -9;
    for (let i = 0; i < sum.length; i++) {
      const x = i % N + (wx[i] - .5) * 48, y = (i >> 8) + (wy[i] - .5) * 48;
      for (const [a, k] of parts) sum[i] += read(a, x, y) * k;
      lo = Math.min(lo, sum[i]); hi = Math.max(hi, sum[i]);
    }
    return Uint8Array.from(sum, v => Math.round((v - lo) / (hi - lo) * 255));
  }

  function draw(now) {
    const t = (now - start) / 1000, cards = [], DOT = dots();
    let wide = 1, high = 0;
    document.querySelectorAll('.drift').forEach((layer, i) => {
      const at = layer.getBoundingClientRect();
      if (!at.width || !at.height || at.bottom <= 0 || at.top >= innerHeight) return;
      const w = Math.ceil(at.width / DOT), h = Math.ceil(at.height / DOT);
      cards.push({ layer, at, w, h, i, y: high });
      wide = Math.max(wide, w); high += h;
    });
    if (!cards.length || high > 4096) return;
    if (sheet.width < wide || sheet.height < high) { sheet.width = Math.max(sheet.width, wide); sheet.height = Math.max(sheet.height, high); }
    // Lightning strikes at one place of the page, over one of the cards in sight: those near it are lit too, as windows on one sky.
    const beat = Math.floor(t / BEAT), since = t - beat * BEAT - 1.2 * chance(beat, 3), strikes = since < 0 ? 0 : Math.exp(-since * 5) * (.72 + .28 * Math.sin(since * 46));
    const over = cards[Math.floor(chance(beat, 5) * cards.length)].at, x = over.left + over.width * (.15 + .7 * chance(beat, 9)), y = over.top + Math.min(over.height, 192) * .25;
    gl.uniform1f(places.Time, t);
    gl.uniform1i(places.Ground, has('dark') ? 1 : has('forest') ? 2 : 0);
    for (const c of cards) {
      const low = sheet.height - c.y - c.h;
      gl.viewport(0, low, c.w, c.h);
      gl.uniform2f(places.From, 0, low + c.h);
      gl.uniform2f(places.Size, c.w, c.h);
      gl.uniform2f(places.Seed, c.i * 131 % 1009, c.i * 57 % 503);
      gl.uniform3f(places.Bolt, (x - c.at.left) / DOT, (y - c.at.top) / DOT, strikes);
      gl.enable(gl.SCISSOR_TEST);
      gl.scissor(0, low, c.w, c.h);
      gl.drawArrays(gl.TRIANGLES, 0, 3);
    }
    for (const { layer, w, h, y } of cards) {
      let v = layer.querySelector('canvas');
      if (!v) layer.append(v = document.createElement('canvas'));
      if (v.width !== w || v.height !== h) { v.width = w; v.height = h; v.style.width = w * DOT + 'px'; v.style.height = h * DOT + 'px'; }
      v.getContext('2d', { alpha: false }).drawImage(sheet, 0, y, w, h, 0, 0, w, h);
    }
  }
  const still = () => document.querySelectorAll('.drift canvas').forEach(v => v.remove());
  function step(now) {
    timer = 0;
    if (!on()) { still(); return; }
    if (now - last >= every - 2) {
      last = now;
      const from = performance.now();
      draw(now);
      // Is this device quick enough? (The very first ones only make it ready.)
      if (tries < 20 && ++tries > 6) times.push(performance.now() - from);
      if (tries === 20 && times.length) {
        const usual = times.sort((a, b) => a - b)[times.length >> 1];
        times.length = 0;
        if (usual > SLOW) every *= 2;
        if (usual > TOO_SLOW) { console.warn('cards: too slow', usual); gl = null; still(); return; }
      }
    }
    timer = requestAnimationFrame(step);
  }
  const wake = () => {
    if (timer || !on()) return;
    if (gl === undefined) make();
    if (gl) timer = requestAnimationFrame(step);
  };
  // (app.js, drifts: the cards were drawn again, theirs are drawn at once so that nothing blinks)
  window.cardEffects = () => { if (!on()) return; if (gl) draw(performance.now()); wake(); };

  const SHADER = `#version 300 es
precision highp float;
uniform vec2 From, Size, Seed;   // where the card begins in the picture (its upper left), how large it is, what makes it unlike the others
uniform vec3 Bolt;               // where the lightning is, how strong
uniform float Time;
uniform int Ground;              // 0 the night sky, 1 the Dark World, 2 a forest
uniform sampler2D Clouds, Canopy, Garland;
out vec4 color;
float saturate(float v) { return clamp(v, 0.0, 1.0); }
float Step(float v, float steps) { return floor(v * steps + 0.5) / steps; }
float Chance(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
float Checker(vec2 p) { return fract((p.x + p.y) * 0.5) > 0.25 ? 0.25 : -0.25; }
vec4 Roof(vec2 at) { return texelFetch(Canopy, ivec2(mod(at, 256.0)), 0); }
vec4 Leaves(vec2 at) { return texelFetch(Garland, ivec2(mod(at.x, 256.0), at.y), 0); }
float Cloud(vec2 p) { return textureLod(Clouds, p + 0.5 / 256.0, 0.0).r; }

// A box higher than the dialog box (64 dots) has larger clouds, not more of them.
float Large() { return clamp(Size.y / 64.0, 1.0, 2.6); }

vec3 NightSky(vec2 p, vec2 q, float down)
{
    vec3 c = mix(vec3(0.016, 0.026, 0.105), vec3(0.052, 0.070, 0.215), Step(down + Checker(p) * 0.10 / Large(), floor(9.0 * Large())));
    vec2 drift = vec2(q.x / (190.0 * Large()) + Time * 0.010, q.y / (78.0 * Large()) - Time * 0.003);
    float mist = Cloud(drift) * 0.65 + Cloud(drift * 2.1 + 0.37 + Time * 0.004) * 0.45;
    c += vec3(0.085, 0.080, 0.190) * Step(smoothstep(0.42, 0.95, mist) * (0.35 + 0.65 * down) + Checker(p) * 0.03, 12.0);
    for (int i = 0; i < 2; i++)
    {
        float d = float(i), wide = 13.0 + 8.0 * d;
        vec2 cell = floor(q / wide), inside = q - cell * wide, spot = floor(vec2(Chance(cell + d * 3.7), Chance(cell + 7.3 + d)) * wide);
        float shines = Chance(cell + 1.7 + d * 2.0), twinkles = 0.62 + 0.38 * sin(Time * (0.8 + 1.6 * Chance(cell + 5.0)) + shines * 40.0);
        vec2 off = abs(inside - spot);
        float star = step(max(off.x, off.y), 0.5) + (i == 1 && shines > 0.72 ? step(off.x + off.y, 1.5) * 0.35 * twinkles : 0.0);
        c += mix(vec3(0.62, 0.72, 1.0), vec3(1.0, 0.90, 0.70), Chance(cell + 9.1)) * star * step(0.50, shines) * Step(twinkles, 5.0) * (i == 1 ? 1.0 : 0.62);
    }
    return c;
}

vec3 DarkRealm(vec2 p, vec2 q, float down)
{
    vec2 drift = vec2(q.x / (170.0 * Large()) - Time * 0.013, q.y / (74.0 * Large()) + Time * 0.002), fine = drift * 2.3 + 0.3 - Time * 0.005;
    float cloud = Cloud(drift) * 0.62 + Cloud(fine) * 0.38, lower = Cloud(drift + vec2(0.012, 0.055)) * 0.62 + Cloud(fine + vec2(0.027, 0.12)) * 0.38;
    vec3 c = mix(vec3(0.040, 0.010, 0.075), vec3(0.150, 0.035, 0.150), Step(down + Checker(p) * 0.10 / Large(), floor(9.0 * Large())));
    float dense = smoothstep(0.38, 0.72, cloud), rims = saturate((cloud - lower) * 5.0);
    c = mix(c, mix(vec3(0.080, 0.026, 0.150), vec3(0.250, 0.095, 0.330), Step(saturate(0.35 + rims + 0.3 * down), 6.0)), Step(dense + Checker(p) * 0.05, 8.0) * 0.85);
    // Now and then lightning, far away and behind the clouds.
    vec2 to = (p - Bolt.xy) * vec2(0.75, 1.0);
    return c + vec3(0.42, 0.28, 0.62) * Step(Bolt.z / (1.0 + dot(to, to) / (700.0 * Large())) * (0.35 + 0.9 * dense), 8.0) * 0.8;
}

// Leaves that hang in from an edge: X along it, Y how far from it.
vec4 Hang(vec2 at)
{
    at += vec2(1.7 * sin(Time * 0.9 + at.x / 23.0), 1.2 * sin(Time * 1.15 + at.x / 31.0)) * at.y / 22.0;
    return at.y < 0.0 || at.y > 39.0 ? vec4(0.0) : Leaves(floor(at));
}
// The leaves of all four edges at a place, the upper ones in front. A low card has shorter ones.
vec4 Edges(vec2 p)
{
    float less = clamp(4.0 + (150.0 - Size.y) * 0.10, 4.0, 14.0);
    vec4 up = Hang(vec2(p.x + Seed.x, p.y + less)), low = Hang(vec2(p.x + Seed.x + 90.0, Size.y - 1.0 - p.y + less + 8.0));
    vec4 left = Hang(vec2(p.y + Seed.y + 40.0, p.x + less + 3.0)), right = Hang(vec2(p.y + Seed.y + 170.0, Size.x - 1.0 - p.x + less + 3.0));
    return up.a > 0.5 ? up : left.a > 0.5 ? left : right.a > 0.5 ? right : low;
}

vec3 Forest(vec2 p, vec2 q, float down)
{
    // The roof of leaves, as over the Lost Woods: two layers sway in the wind, and where both are open the light falls through.
    vec2 wind = vec2(2.6 * sin(Time * 0.50 + q.y / 41.0), 1.5 * sin(Time * 0.63 + q.x / 53.0)), sun = vec2(Time * 0.45, 5.0 * sin(Time * 0.11));
    float near = Roof(floor(q + wind)).r, far = Roof(floor(q - wind * 1.5 + sun + 97.0)).g, open = near + far;
    float mist = Cloud(q / 210.0 + vec2(Time * 0.006, 0.0));
    vec3 c = open > 1.5 ? vec3(0.150, 0.275, 0.075) : open > 0.5 ? (near > 0.5 ? vec3(0.046, 0.132, 0.056) : vec3(0.038, 0.110, 0.054)) : vec3(0.018, 0.060, 0.038);
    c *= (1.10 - 0.42 * down) * (0.72 + 0.62 * Step(smoothstep(0.30, 0.75, mist), 6.0));
    // Shafts of light from the gaps.
    float shaft = Cloud(vec2((p.x + p.y * 0.62 + Seed.x) / 150.0 + Time * 0.004, 0.41));
    c += vec3(0.062, 0.080, 0.026) * Step(smoothstep(0.52, 0.72, shaft) * (1.0 - 0.75 * down) + Checker(p) * 0.06, 6.0);
    // A few fireflies.
    float many = clamp(floor(Size.x * Size.y / 4200.0), 2.0, 14.0);
    for (float k = 0.0; k < many; k++)
    {
        float own = Time + Seed.x + k * 9.0, pace = mod(k, 5.0);
        vec2 to = p - vec2(Size.x * (k + 0.7) / (many + 0.4) + 15.0 * sin(own * (0.31 + 0.07 * pace)), Size.y * (0.30 + 0.45 * Chance(vec2(k, Seed.x))) + min(20.0, Size.y * 0.2) * sin(own * (0.43 - 0.05 * pace)));
        float glows = saturate(sin(own * (0.8 + 0.13 * pace)) * 1.4);
        c += vec3(0.55, 0.62, 0.16) * glows * (Step(0.46 / (1.0 + dot(to, to) / 17.0), 10.0) + step(max(abs(to.x), abs(to.y)), 1.0));
    }
    // Whole leaves hang in from the edges and throw a shadow.
    c *= Edges(p - vec2(1.0, 3.0)).a > 0.5 ? 0.50 : 1.0;
    vec4 leaf = Edges(p);
    return leaf.a > 0.5 ? leaf.rgb * (1.0 - 0.25 * down) : c;
}

void main()
{
    vec2 p = floor(vec2(gl_FragCoord.x - From.x, From.y - gl_FragCoord.y)), q = p + Seed;
    float down = p.y / max(Size.y - 1.0, 1.0);
    vec3 c = Ground == 0 ? NightSky(p, q, down) : Ground == 1 ? DarkRealm(p, q, down) : Forest(p, q, down);
    color = vec4(c, 1.0);
}`;
  new MutationObserver(wake).observe(root, { attributes: true, attributeFilter: ['class'] });
  document.addEventListener('visibilitychange', wake);
  wake();
})();
