// The home page's moving scene: the lake of the title screen with Death Mountain behind it. Drawn here, live, from the title's own picture,
// which the game keeps beside the player's game data when their ROM is added (Host/TitleView.cs); nothing of the game is in this file or
// in the launcher (img/ridge.gz, the far mountain, is Triforge's). It is small (384 x 216) and enlarged by the web view, 30 pictures a
// second; still where the player wants no moving backgrounds, and nothing at all is drawn while a game runs or the page is out of sight.
// A device too slow for it is found out by the first pictures, and keeps the still one from then on.
(() => {
  const WIDE = 384, HIGH = 216, EVERY = 1000 / 30, SLOW = 8;   // (ms for one picture, the usual one of the eight timed)
  const LIGHTS = {   // the hour of each style
    night: { SkyTop: [.205, .205, .475], SkyMiddle: [.63, .345, .44], SkyLow: [.975, .54, .28], Light: [.975, .44, .19], Around: [.65, .525, .63], Sun: [-24, 66.5], Night: .35, SunSize: 1.7 },
    dark: { SkyTop: [.10, .035, .22], SkyMiddle: [.36, .10, .44], SkyLow: [.80, .30, .62], Light: [.92, .42, .86], Around: [.52, .38, .66], Sun: [-24, 64], Night: .55, SunSize: 1.4 },
    forest: { SkyTop: [.14, .30, .38], SkyMiddle: [.44, .60, .50], SkyLow: [.96, .86, .52], Light: [.96, .78, .36], Around: [.60, .70, .56], Sun: [-24, 66], Night: .15, SunSize: 1.5 },
  };
  const root = document.documentElement, has = c => root.classList.contains(c);
  let canvas = null, gl = null, at = null, asked = false, style = null, last = 0, drawn = false, tries = 0, running = 0;
  const times = [], start = performance.now() - 14000 - Math.random() * 6e5;   // (another sky each time)
  const wanted = () => has('new') && has('home-on') && !has('android') && has('has-scene');
  const moving = () => has('moves') && !document.body.classList.contains('calm') && !has('playing') && !document.hidden;

  // (only when it changes: a class put again wakes the observer below again)
  const shown = on => { if (has('scene') !== on) root.classList.toggle('scene', on); };
  async function look() {
    if (!wanted()) { shown(false); return; }
    if (!gl && !asked) {
      asked = true;   // (once at a time)
      try { make(await Bridge.call('title.scene', {})); } catch (e) { console.warn('scene', e); drop(); }
    }
    if (!gl || !wanted()) return;
    shown(true);
    const now = ['night', 'dark', 'forest'].find(has);
    if (now !== style) { style = now; for (const [k, v] of Object.entries(LIGHTS[style])) gl['uniform' + (v.length || 1) + 'fv'](at(k), [].concat(v)); drawn = false; }
    if (!drawn) draw();
    if (moving() && !running) running = requestAnimationFrame(step);
  }
  function step(now) {
    running = 0;
    if (!gl || !wanted() || !moving()) return;
    if (now - last >= EVERY - 2) {
      last = now;
      if (tries < 12 && !S.data.launcher.movingChosen) { if (!quick()) return; } else draw();
    }
    running = requestAnimationFrame(step);
  }
  // The first pictures, each waited for: is this device quick enough? (The very first ones only make it ready.)
  function quick() {
    const from = performance.now();
    draw();
    gl.readPixels(0, 0, 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, new Uint8Array(4));
    if (++tries > 4) times.push(performance.now() - from);
    if (tries < 12 || times.sort((a, b) => a - b)[4] <= SLOW) return true;
    run('launcher.set', { key: 'moving', value: false }).then(d => { if (d) { S.keepScroll = true; setState(d); } document.dispatchEvent(new Event('tooslow')); });
    return false;
  }
  function draw() { gl.uniform1f(at('Time'), (performance.now() - start) / 1000); gl.drawArrays(gl.TRIANGLES, 0, 3); drawn = true; }
  function drop() { gl = null; shown(false); canvas?.remove(); canvas = null; }

  function make(d) {
    if (!d) return;
    canvas = Object.assign(document.createElement('canvas'), { width: WIDE, height: HIGH, className: 'homescene' });
    gl = canvas.getContext('webgl2', { antialias: false, alpha: false, preserveDrawingBuffer: true, powerPreference: 'low-power' });
    if (!gl) return drop();
    const p = gl.createProgram();
    for (const [kind, code] of [[gl.VERTEX_SHADER, '#version 300 es\nin vec2 v; void main() { gl_Position = vec4(v, 0, 1); }'], [gl.FRAGMENT_SHADER, SHADER]]) {
      const s = gl.createShader(kind);
      gl.shaderSource(s, code);
      gl.compileShader(s);
      gl.attachShader(p, s);
    }
    gl.linkProgram(p);
    if (!gl.getProgramParameter(p, gl.LINK_STATUS)) { console.warn(gl.getProgramInfoLog(p)); return drop(); }
    gl.useProgram(p);
    const places = {};
    at = k => places[k] ??= gl.getUniformLocation(p, k);
    gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
    gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
    const v = gl.getAttribLocation(p, 'v');
    gl.enableVertexAttribArray(v);
    gl.vertexAttribPointer(v, 2, gl.FLOAT, false, 0, 0);
    [['LakeTexture', d.lake, 544, 224], ['BackTexture', d.ridge, 1024, 176], ['NoiseTexture', d.noise, 258, 258]].forEach(([name, dots, w, h], i) => {
      const how = i === 2 ? gl.LINEAR : gl.NEAREST;
      gl.activeTexture(gl.TEXTURE0 + i);
      gl.bindTexture(gl.TEXTURE_2D, gl.createTexture());
      gl.pixelStorei(gl.UNPACK_ALIGNMENT, 1);
      const [inside, form] = i === 1 ? [gl.R8, gl.RED] : [gl.RGBA, gl.RGBA];
      gl.texImage2D(gl.TEXTURE_2D, 0, inside, w, h, 0, form, gl.UNSIGNED_BYTE, fromBase64(dots));
      for (const [k, x] of [[gl.TEXTURE_MIN_FILTER, how], [gl.TEXTURE_MAG_FILTER, how], [gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE], [gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE]]) gl.texParameteri(gl.TEXTURE_2D, k, x);
      gl.uniform1i(at(name), i);
    });
    canvas.addEventListener('webglcontextlost', drop);
    document.getElementById('sky').append(canvas);
  }
  const SHADER = `#version 300 es
precision highp float;precision highp int;precision highp sampler2D;
uniform float Time, SunSize, Night;
uniform vec2 Sun;
uniform vec3 SkyTop, SkyMiddle, SkyLow, Light, Around;
uniform sampler2D LakeTexture, BackTexture, NoiseTexture;
vec4 Tex(sampler2D s, vec4 at) { return textureLod(s, at.xy, 0.0); }
float saturate(float v){return clamp(v,0.0,1.0);} vec2 saturate(vec2 v){return clamp(v,0.0,1.0);} vec3 saturate(vec3 v){return clamp(v,0.0,1.0);}
float Lerp(float a,float b,float t){return a+(b-a)*t;} vec2 Lerp(vec2 a,vec2 b,float t){return a+(b-a)*t;} float Pow(float x,float y){return y==2.0?x*x:pow(abs(x),y);} vec3 Lerp(vec3 a,vec3 b,float t){return a+(b-a)*t;} vec3 Lerp(vec3 a,vec3 b,vec3 t){return a+(b-a)*t;} vec3 Lerp(float a,vec3 b,float t){return a+(b-a)*t;} vec3 Lerp(vec3 a,float b,float t){return a+(b-a)*t;}
float Luma(vec3 c) { return dot(c, vec3(0.35, 0.5, 0.15)); }
float StepTo(float v, float steps) { return floor(v * steps + 0.5) / steps; }
float Chance(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
float Checker(vec2 p) { return fract((floor(p.x) + floor(p.y)) * 0.5) * 2.0 >= 1.0 ? 0.25 : -0.25; }

vec4 NoiseAt(vec2 p) { return textureLod(NoiseTexture, (fract(p) * 256.0 + 1.0) / 258.0, 0.0); }
vec4 NoiseL(vec2 p, vec2 way) { return NoiseAt(p + way * Time); }
// Waves of any size without a seam: a height for each crossing of a net, and a smooth way from one to the next.
float Ripple(vec2 p)
{
    vec2 at = floor(p), part = p - at;
    part = part * part * (3.0 - 2.0 * part);
    return Lerp(Lerp(Chance(at), Chance(at + vec2(1.0, 0.0)), part.x), Lerp(Chance(at + vec2(0.0, 1.0)), Chance(at + 1.0), part.x), part.y);
}
float RippleL(vec2 p, vec2 way) { return Ripple(p + way * Time / 40.0); }

const float Shore = 119.5, Turns = 420.0, TopOfPicture = 32.0, EndOfPicture = 175.0, WoodsFoot = 112.0, CastleLeft = 215.5;

// On the left the old picture goes on mirrored, without the castle; on the right the castle goes on.
float Fold(float x) { float turn = fract(x / Turns) * Turns; return x >= 0.0 ? min(x, 543.0) : turn > Turns * 0.5 ? Turns - turn : turn; }
// Where the castle stands in the water.
float FootAt(float x) { return 146.5 + (min(x, 255.0) - 216.0) * 0.13 + max(x - 255.0, 0.0) * 0.20; }
vec4 Lake(vec2 p) { return Tex(LakeTexture, vec4((vec2(Fold(p.x), p.x > 255.0 ? clamp(p.y, 0.0, 223.0) : clamp(p.y, TopOfPicture, EndOfPicture)) + 0.5) / vec2(544.0, 224.0), 0.0, 0.0)); }
float IsStone(vec3 c) { return c.r > c.b * 1.12 ? 1.0 : 0.0; }
float IsTree(vec3 c) { return c.g > c.b * 1.25 ? 1.0 : 0.0; }

// How thick the clouds are over a place of the ground plane they are on: far ones lie closer together.
float CloudAt(vec2 p)
{
    float away = 150.0 / (Shore + 16.0 - p.y);
    vec2 on = vec2((p.x - 128.0) * away / 330.0, away * 0.62);
    float big = NoiseL(on * 0.5, vec2(0.00425,0)).a, small = NoiseL(on * 1.45 + vec2(0.0, 0.3), vec2(0.015325000000000002,0)).a, fine = NoiseL(on * 3.9 + 0.6, vec2(0.03315,0)).a;
    return big * 0.58 + small * 0.30 + fine * 0.16;
}

// Death Mountain and the hills as TitleMountain.cs drew them: 0 is sky.
float LandAt(vec2 p)
{
    vec2 q = floor(p) + vec2(436.0, -43.0);
    return Tex(BackTexture, vec4((fract(q.x / 1024.0) * 1024.0 + 0.5) / 1024.0, (clamp(q.y, 0.0, 175.0) + 0.5) / 176.0, 0.0, 0.0)).r * step(0.0, q.y);
}

// The same clouds without their finest wisps.
float RoughCloudAt(vec2 p)
{
    float away = 150.0 / (Shore + 16.0 - p.y);
    vec2 on = vec2((p.x - 128.0) * away / 330.0, away * 0.62);
    return NoiseL(on * 0.5, vec2(0.00425,0)).a * 0.58 + NoiseL(on * 1.45 + vec2(0.0, 0.3), vec2(0.015325000000000002,0)).a * 0.30 + 0.08;
}

// How much light comes from the sun to a place: the clouds and the mountain on the way there stop it.
float PastAll(vec2 p)
{
    float stopped = 0.0;
    for (float i = 0.0; i < 5.0; i++)
    {
        vec2 on = Lerp(Sun, p, (i + 0.3 + 0.5 * Checker(p)) / 5.0);
        // Below the woods there are no clouds; what is lowest there stands for the rest.
        float height = saturate((Shore - 14.0 - on.y) / 12.0);
        if (height > 0.0)
            stopped += smoothstep(0.47, 0.66, RoughCloudAt(on)) * height;
        // The mountain stops it too, but for the edge the light comes over.
        stopped += 1.6 * step(0.1, LandAt(on)) * step(15.0, length(on - Sun));
    }
    return exp(-stopped * 1.1);
}

// The sun's light in long slow beams, between the clouds.
float Beams(vec2 p)
{
    vec2 to = p - Sun;
    float turned = atan(to.y, to.x);
    float rays = NoiseL(vec2(turned * 0.55, 0.13), vec2(0.004,0.0023)).b * NoiseL(vec2(turned * 1.7, 0.71), vec2(-0.006,0)).b;
    float strong = smoothstep(0.16, 0.40, rays) / (1.0 + dot(to, to) / 26000.0);
    if (strong < 0.02)
        return 0.0;
    float here = p.y < Shore - 12.0 ? smoothstep(0.50, 0.66, RoughCloudAt(p)) * saturate((Shore - 14.0 - p.y) / 12.0) : 0.0;
    return strong * PastAll(p) * (1.0 - 0.85 * here);
}

// The Pyramid's stone as the low sun lights it, which stands to the left behind the clouds.

// Low clouds that drift through the valley under the bridge, as they do in the game: how thick they are, in steps.
float LowCloudsAt(vec2 p)
{
    vec2 on = vec2(p.x / 120.0, (p.y + 4.0) / 46.0);
    float puffs = NoiseL(on, vec2(0.028333333333333332,0)).a * 0.55 + NoiseL(on * 2.7 + vec2(0.0, 0.3), vec2(0.0825,0)).a * 0.45;
    vec2 off = (p - vec2(2.0, 97.0)) / vec2(58.0, 14.0);
    return StepTo(saturate((puffs + 0.46 * (1.0 - dot(off, off)) - 0.66) * 8.0) + Checker(p) * 0.10, 4.0) * step(p.y, 116.0);
}

// What is over the shore at a place: the sky, the mountains, the woods and the castle, as the hour lights them.
vec3 WorldOver(vec2 p, float mirrored)
{
    vec4 own = Lake(p);
    vec3 c = own.rgb;
    float x = Fold(p.x);
    vec2 to = p - Sun;
    float far = length(to);
    float near = 1.0 / (1.0 + far * far / 2600.0);
    if (IsStone(c) > 0.5 && x > CastleLeft && (p.y > TopOfPicture || p.x > 255.0))
    {
        // Stone: its lit edges look at the sun, which stands to the left.
        float left = Luma(Lake(p - vec2(1.0, 0.0)).rgb), above = Luma(Lake(p - vec2(0.0, 1.0)).rgb), here = Luma(c);
        float rim = saturate((here - left) * 2.2 + (here - above) * 1.2);
        float round_ = saturate(1.0 - (x - CastleLeft) / 26.0);
        return c * Around * (1.0 - 0.12 * mirrored) + c * Light * StepTo(rim * 0.7 + round_ * 0.45, 7.0) * Lerp(1.0, 0.55, Night);
    }
    if (IsTree(c) > 0.5)
    {
        // The woods sway a little, their tops the most, and shine where the light comes over them.
        float high = saturate((Shore - p.y) / 11.0);
        float sway = floor((NoiseL(vec2(p.x / 190.0, 0.4), vec2(0.05,0)).b - 0.5) * 5.0 * high + 0.5);
        vec3 moved = Lake(p + vec2(sway, 0.0)).rgb;
        c = IsTree(moved) > 0.5 ? moved : c;
        float tone = 0.86 + 0.28 * StepTo(NoiseAt(vec2(p.x / 71.0, p.y / 50.0)).b, 4.0);
        return c * tone * (Around * vec3(0.86, 0.90, 0.88) + Light * high * (0.16 + 0.7 * near));
    }
    // The sky, in the game's few colors with every other pixel between two of them.
    float up = saturate((Shore - 8.0 - p.y) / 118.0);
    float tone = StepTo(up + Checker(p) * 0.035, 22.0);
    vec3 sky = tone < 0.36 ? Lerp(SkyLow, SkyMiddle, smoothstep(0.0, 1.0, tone / 0.36)) : Lerp(SkyMiddle, SkyTop, smoothstep(0.0, 1.0, (tone - 0.36) / 0.64));
    // It glows around the sun.
    sky += Light * StepTo(near * 0.75 + 0.16 / (1.0 + far / 70.0) + Checker(p) * 0.03, 20.0) * Lerp(0.52 - 0.24 * saturate((Shore - 24.0 - Sun.y) / 22.0), 0.30, Night) * Lerp(0.7, 1.0, saturate((Sun.y - 58.0) / 50.0));
    float star = Chance(p);
    sky += step(0.9965, star) * step(0.12, up) * saturate(Night * 1.5 - 0.5) * (0.5 + 0.5 * sin((1.0 + 2.0 * Chance(p + 7.0)) * Time + star * 900.0)) * vec3(0.75, 0.80, 0.95);
    // The sun is too bright to have a rim: a bright body whose edge melts into a warm halo. The moon is a disc with dark spots.
    float size = far / SunSize, soft = max(smoothstep(13.5, 7.0, size), 0.55 * exp(-max(size - 9.0, 0.0) / 9.0));
    float disc = Lerp(StepTo(saturate(soft) + Checker(p) * 0.05, 16.0), step(far, 9.5), step(0.8, Night));
    float spots = step(0.62, NoiseAt(floor(to) / 34.0 + 0.2).a) * 0.16;
    sky = Lerp(sky, Lerp(saturate(Light * 0.75 + vec3(0.42, 0.40, 0.30) * vec3(1.0, 0.98, 0.86) + 0.40 * smoothstep(12.0, 5.0, size)) * Lerp(1.0, vec3(1.0, 0.86, 0.58), saturate(SunSize * 1.45 - 1.45)), vec3(0.90, 0.93, 0.98) - spots, Night), disc);
    // Clouds: bright toward the sun, dark under their bellies.
    if (p.y < Shore - 12.0)
    {
        float thick = CloudAt(p), cover = smoothstep(0.50, 0.70, thick + Checker(p) * 0.045);
        cover = StepTo(cover, 3.0) * saturate((Shore - 14.0 - p.y) / 12.0);
        vec2 way = normalize(Sun - p + 0.01);
        float edge = (thick - CloudAt(p + way * 5.0)) * 5.0 + (thick - CloudAt(p + vec2(way.x * 2.0, -6.0))) * 2.6;
        float lit = StepTo(saturate(0.45 + edge + near * 0.4) + Checker(p) * 0.10, 5.0);
        vec3 dark = Lerp(sky, SkyTop, 0.35) * Lerp(0.86, 1.0, Night), bright = saturate(Light * 0.72 + Around * 0.42);
        sky = Lerp(sky, Lerp(dark, Lerp(bright, bright * 0.42 + sky * 0.45, Night), lit), cover * 0.88);
    }
    float mist = 0.0;
    vec3 cloudy = vec3(0.0);
    if (abs(p.y - 98.0) < 16.0)
    {
        // Low clouds in the valley, lit on top.
        mist = LowCloudsAt(p);
        cloudy = Lerp(Lerp(SkyMiddle, SkyLow, 0.4) * Lerp(0.92, 0.8, Night), Lerp(saturate(Light * 0.62 + Around * 0.42), SkyLow * 1.25, Night), StepTo(saturate(mist - LowCloudsAt(p - vec2(0.0, 2.0))) * 0.75 + 0.35 * near, 4.0));
        mist *= 0.9;
    }
    float land = LandAt(p);
    if (land > 0.1)
    {
        // A dark shape against the sky in the hour's own color, paler toward its foot, with a shining edge where it looks at the sun.
        float isFar = step(abs(land - 0.47), 0.05), haze = StepTo(saturate((p.y - 80.0) / 36.0) + Checker(p) * 0.04, 6.0);
        float side = land > 0.88 ? 1.0 : land > 0.81 ? step(p.x, Sun.x) : land > 0.7 ? step(Sun.x, p.x) : 0.0;
        vec3 rock = Lerp(SkyTop, SkyMiddle, 0.35) * vec3(0.30, 0.27, 0.36);
        rock = Lerp(rock, Lerp(SkyMiddle, SkyLow, 0.35), 0.30 * haze + 0.30 * isFar) + Light * side * (0.14 + 0.60 * near) * Lerp(1.0, 0.45, Night);
        return Lerp(rock, cloudy, mist);
    }
    // The beams are in the sky, behind everything that stands on the land; the lake mirrors them with it.
    if (p.y < WoodsFoot)
        sky += Light * StepTo(Beams(p) * Lerp(smoothstep(4.0, 46.0, far), 1.0, Night) + Checker(p) * 0.03, 16.0) * 0.21 * Lerp(0.35, 1.0, saturate((Sun.y - 58.0) / 50.0)) * Lerp(1.0, 0.5, Night);
    return Lerp(sky, cloudy, mist);
}

// The Lost Woods lie just left of the mountain. Mist hangs in them: it fills the dark between the trees, leaves their lit tops, and floats in thin
// shreds a little way over them. It rolls where it is and hardly drifts. Farther left the woods are clear again.
vec3 WithWoodsFog(vec2 p, vec3 c)
{
    float isThere = smoothstep(-80.0, -108.0, p.x) * smoothstep(-206.0, -172.0, p.x) * step(84.0, p.y);
    if (isThere > 0.0)
    {
        float shreds = NoiseL(vec2(p.x, p.y * 5.0) / 118.0, vec2(0.006779661016949153,0.0033898305084745766)).a * 0.5;
        shreds += NoiseL(vec2(p.x, p.y * 4.6 + 14.0) / 56.0, vec2(0.017857142857142856,0)).a * 0.5 - 0.42;
        // Among the trees, and over them.
        float among = smoothstep(105.0, 110.0, p.y) * saturate(0.50 + 1.7 * shreds) * Lerp(1.0, 0.42, smoothstep(0.10, 0.36, Luma(c)));
        float over = smoothstep(88.0, 104.0, p.y + 9.0 * shreds) * step(p.y, 110.0) * smoothstep(-0.09, 0.10, shreds) * 0.88;
        over *= 1.0 - saturate((p.y - 107.0) / 4.0);
        c = Lerp(c, saturate(Lerp(SkyLow, Around, 0.55) * (1.10 + 0.20 * Night)), StepTo(max(among, over) * isThere + Checker(p) * 0.06, 8.0));
    }
    return c;
}

vec3 SceneAt(vec2 p)
{
    vec3 c;
    vec4 own = Lake(p);
    float x = Fold(p.x);
    float isCastle = IsStone(own.rgb) * step(CastleLeft, x) * step(p.y, FootAt(x) + 1.0);
    // The lake lies before the woods; the castle stands in it a little nearer to us.
    float foot = FootAt(x);
    float isWater = p.y > Shore && isCastle < 0.5 ? 1.0 : 0.0;
    vec2 at = p;
    float deep = max(p.y - Shore, 0.0), wave = 0.0, isNear = 0.0;
    vec2 on = vec2(0.0);
    float big = 1.0;
    if (isWater > 0.5)
    {
        // Small waves, larger the nearer they are, bend what is mirrored.
        // The water is a plane that goes away from us: the farther a wave is, the smaller it is and the slower it seems. Three sheets of waves
        // drift through each other, each made on the spot from numbers that never come again, so there is no pattern to find.
        big = 1.0 + deep / 34.0;
        on = vec2((p.x - 128.0) / big, 34.0 * log(big));
        float calm = NoiseL(on / vec2(610.0, 170.0) + vec2(0.0, 0.37), vec2(0.0021,0)).a;
        wave = (RippleL(on / vec2(6.3, 0.72), vec2(3.0, -18.0)) + RippleL(on / vec2(3.4, 0.53) + vec2(31.7, 0.0), vec2(-4.0, 12.0)) * 0.8
              + RippleL(on / vec2(13.0, 1.9) + vec2(5.3, 71.0), vec2(-2.0, -8.0)) * 0.7 - 1.25) * (0.62 + 0.75 * calm);
        float bend = floor(wave * (1.2 + deep * 0.085) * 3.0 + 0.5);
        vec2 castle = vec2(p.x + bend, 2.0 * foot - p.y);
        vec4 stone = Lake(castle);
        isNear = IsStone(stone.rgb) * step(CastleLeft, Fold(castle.x)) * step(foot, p.y);
        at = isNear > 0.5 ? castle : vec2(p.x + bend, 2.0 * Shore - p.y - floor(wave * deep * 0.12));
    }
    c = WorldOver(at, isWater);
    c = WithWoodsFog(at, c);
    if (isWater > 0.5)
    {
        vec3 body = Lerp(SkyMiddle, SkyTop, 0.5) * vec3(0.42, 0.56, 0.74);
        c = Lerp(c, body, 0.20 + 0.30 * saturate(deep / 110.0) + 0.16 * isNear);
        // Crests catch the sky, and under the sun a road of glints comes toward us.
        float crest = StepTo(smoothstep(0.10, 0.34, wave), 2.0);
        c += Lerp(SkyLow, Light, 0.35) * crest * 0.13 * saturate(deep / 14.0);
        float off = (p.x - Sun.x + wave * 9.0) / (7.0 + deep * 0.30);
        float glint = step(0.83, RippleL(on / vec2(1.9, 0.42) + vec2(0.0, 17.0), vec2(12.0, -30.0)) * 0.62 + RippleL(on / vec2(4.1, 0.71) + vec2(43.0, 0.0), vec2(-9.0, 21.0)) * 0.45 + 0.16 * wave);
        c += Light * exp(-off * off) * (0.20 + 0.75 * glint) * Lerp(0.62, 0.5, Night);
        c += Light * glint * crest * 0.35;
        // Where the water meets the shore and the walls.
        c *= 1.0 - 0.35 * step(deep, 1.0);
    }
    // Mist lies on the far shore in the morning and drifts.
    float low = exp(-Pow((p.y - Shore) / 9.0, 2.0));
    float mist = smoothstep(0.35, 0.75, NoiseL(vec2(p.x / 240.0, p.y / 60.0 + 0.2), vec2(-0.01,0)).a * 0.7 + NoiseL(vec2(p.x / 90.0, 0.5), vec2(-0.018,0)).a * 0.45);
    c = Lerp(c, Lerp(SkyLow, Around, 0.3), StepTo(low * mist * 0.62 + Checker(p) * 0.02, 9.0) * (1.0 - isCastle));
    // A few birds cross the sky.
    for (float i = 0.0; i < 5.0; i++)
    {
        float t = Time;
        vec2 bird = vec2(fract(t / 40.0 + 0.45) * 440.0 - 66.0, 52.0 + 5.0 * sin((0.16) * Time)) + vec2(-10.0 * abs(i - 2.0) - 3.0 * Chance(vec2(i, 4.0)), (i - 2.0) * 4.0 + 2.0 * sin((0.7) * Time + i));
        vec2 d = floor(p - floor(bird) + 0.5);
        float wing = step(0.5, fract(t * 1.5 + i * 0.27));
        if ((abs(d.y) < 0.5 && abs(d.x) < 0.5) || (abs(abs(d.x) - 1.0) < 0.5 && abs(d.y - (wing > 0.5 ? -1.0 : 0.0)) < 0.5))
            c = Lerp(SkyTop * 0.4, c, 0.2 + 0.6 * Night);
    }
    return c;
}

out vec4 Out;
void main() { Out = vec4(SceneAt(vec2(gl_FragCoord.x - 0.5 - 64.0, 219.5 - gl_FragCoord.y)), 1.0); }   // (its first line at the top)`;
  // (what decides it is on <html> and <body>: applyLook, applyLauncher)
  const eyes = new MutationObserver(look);
  for (const e of [root, document.body]) eyes.observe(e, { attributes: true, attributeFilter: ['class'] });
  document.addEventListener('visibilitychange', look);
  look();
})();
