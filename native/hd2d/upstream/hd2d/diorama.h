// Triforge: the "diorama" look. The game's drawings are melted once into soft patches of paint with a gentle relief
// (kPaintFs, into textures of their own), and the scene then lights them like the surfaces of a small model.
// Included by renderer.cpp, after its helpers.

static const char kPaintVs[] = R"(#version 330 core
layout(location=0) in vec2 aAt; out vec2 at; uniform vec2 uCells;
void main() { at = aAt * 8.0; gl_Position = vec4(aAt / uCells * 2.0 - 1.0, 0, 1); }
)";
static const char kPaintFs[] = R"(#version 330 core
)" HD2D_REFINE_GLSL R"(
in vec2 at; layout(location=0) out vec4 paint; layout(location=1) out vec4 relief;
uniform sampler2D uMap; uniform vec3 uGrass;
void main() {
  // The middle of a finer pixel, never the border between two of the drawing.
  vec2 p = at; ivec2 most = textureSize(uMap, 0) - 1; vec4 lim = vec4(0, 0, most + 1); vec2 b = floor(p);
  vec4 mid = refine(uMap, p, lim); vec3 own = mix(uGrass, mid.rgb / max(mid.a, 0.01), clamp(mid.a, 0.0, 1.0));
  vec3 bright = vec3(0), all_ = vec3(0); float wb = 0.0, wa = 0.0, wide = 0.0, light = 0.0, lawn = 0.0, lw = 0.0; vec2 slope = vec2(0), lean = vec2(0);
  for (int y = -3; y <= 3; y++) for (int x = -3; x <= 3; x++) {
    vec2 c = b + vec2(x, y) + 0.5, d = c - p;
    float k = max(1.0 - dot(d, d) / 7.8, 0.0); k *= k;
    if (k <= 0.0) continue;
    vec4 q = texelFetch(uMap, clamp(ivec2(floor(c)), ivec2(0), most), 0);
    if (q.a < 0.5) q.rgb = uGrass;
    float l = dot(q.rgb, vec3(0.30, 0.59, 0.11));
    vec3 off = q.rgb - own;
    float w = k * mix(exp(-dot(off, off) * 9.0), 1.0, 0.25), lit = smoothstep(0.10, 0.34, l);  // thin dark outlines give way
    bright += q.rgb * w * (0.05 + lit), wb += w * (0.05 + lit);
    all_ += q.rgb * w * (0.55 + 0.45 * lit), wa += w * (0.55 + 0.45 * lit);
    slope += k * l * d, lean += k * d, light += k * l, wide += k;
    float n = exp(-dot(d, d) * 1.6);
    lawn += n * (q.a < 0.5 || all(lessThan(abs(q.rgb - uGrass), vec3(0.03))) ? 0.0 : 1.0), lw += n;
  }
  bright /= wb, all_ /= wa;
  float leaf = smoothstep(0.02, 0.10, all_.g - max(all_.r, all_.b));  // what is green needs its dark, or leaves become one blot
  paint = vec4(mix(bright, all_, leaf), mid.a);
  vec2 s = (slope - lean * light / wide) / 4.0;
  relief = vec4(clamp(s * 2.0, -0.5, 0.5) + 0.5, lawn / lw, 1);
}
)";

// Fine patterns that repeat every 64 x 64 of the map. rg: slope, b: how high, a: another height, much coarser.
class Grounds {
public:
  GLuint grass() { if (!tex_[0]) Make(); return tex_[0]; }
  GLuint grain() { if (!tex_[0]) Make(); return tex_[1]; }
private:
  static constexpr int kN = 256;
  static float Value(int x, int y, int cells, uint32_t seed) {  // smooth noise that repeats
    auto at = [&](int cx, int cy) {
      uint32_t h = (uint32_t)(cx & (cells - 1)) * 374761393u + (uint32_t)(cy & (cells - 1)) * 668265263u + seed * 2246822519u;
      h = (h ^ (h >> 13)) * 1274126177u;
      return ((h ^ (h >> 16)) & 0xffff) / 65535.0f;
    };
    const float u = (float)x * cells / kN, v = (float)y * cells / kN;
    const int cx = (int)u, cy = (int)v;
    float f = u - cx, g = v - cy;
    f = f * f * (3 - 2 * f), g = g * g * (3 - 2 * g);
    const float a = at(cx, cy) + (at(cx + 1, cy) - at(cx, cy)) * f, b = at(cx, cy + 1) + (at(cx + 1, cy + 1) - at(cx, cy + 1)) * f;
    return a + (b - a) * g;
  }
  void Make() {
    std::vector<float> high(kN * kN), broad(kN * kN);
    std::vector<uint8_t> out(kN * kN * 4);
    glGenTextures(2, tex_);
    for (int kind = 0; kind < 2; kind++) {
      for (int y = 0; y < kN; y++)
        for (int x = 0; x < kN; x++) {
          float &h = high[y * kN + x];
          h = kind ? 0.45f * Value(x, y, 128, 1) + 0.35f * Value(x, y, 64, 2) + 0.20f * Value(x, y, 32, 3) : 0.16f * Value(x, y, 64, 4);
          broad[y * kN + x] = 0.55f * Value(x, y, 8, 5 + kind) + 0.45f * Value(x, y, 16, 9 + kind);
        }
      if (!kind) {  // short blades, the later ones lie over the earlier: each leans its own way and is brightest at the tip
        uint32_t r = 77;
        auto next = [&] { r = r * 1664525u + 1013904223u; return (r >> 8) / 16777216.0f; };
        for (int i = 0; i < 5200; i++) {
          const float x = next() * kN, y = next() * kN, long_ = 7 + 8 * next(), side = (next() - 0.5f) * 1.1f, top = 0.55f + 0.45f * next();
          for (float t = 0; t < 1; t += 0.5f / long_) {
            const float half = 1.5f * (1 - t) + 0.45f, px = x + side * long_ * t * t, py = y - long_ * t;
            for (int k = (int)std::floor(px - half); k <= (int)std::ceil(px + half); k++) {
              if (std::fabs(k + 0.5f - px) > half) continue;
              float &h = high[((int)std::floor(py) & (kN - 1)) * kN + (k & (kN - 1))];
              h = std::max(h * 0.35f, (0.22f + 0.78f * t) * top);
            }
          }
        }
      }
      for (int y = 0; y < kN; y++)
        for (int x = 0; x < kN; x++) {
          auto h = [&](int dx, int dy) { return high[((y + dy) & (kN - 1)) * kN + ((x + dx) & (kN - 1))]; };
          uint8_t *o = &out[(y * kN + x) * 4];
          auto byte = [](float v) { return (uint8_t)(std::min(std::max(v, 0.0f), 1.0f) * 255 + 0.5f); };
          o[0] = byte(0.5f + (h(-1, 0) - h(1, 0)) * 0.7f), o[1] = byte(0.5f + (h(0, -1) - h(0, 1)) * 0.7f), o[2] = byte(h(0, 0)), o[3] = byte(broad[y * kN + x]);
        }
      glActiveTexture(GL_TEXTURE0), glBindTexture(GL_TEXTURE_2D, tex_[kind]);
      glTexImage2D(GL_TEXTURE_2D, 0, GL_RGBA8, kN, kN, 0, GL_RGBA, GL_UNSIGNED_BYTE, out.data());
      glGenerateMipmap(GL_TEXTURE_2D);
      glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MIN_FILTER, GL_LINEAR_MIPMAP_LINEAR), glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_MAG_FILTER, GL_LINEAR);
      glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_S, GL_REPEAT), glTexParameteri(GL_TEXTURE_2D, GL_TEXTURE_WRAP_T, GL_REPEAT);
    }
  }
  GLuint tex_[2] = {};
};

// The painted map. Only cells that have changed are painted again: those in sight at once, the others little by little.
class PaintedMap {
public:
  GLuint paint() const { return tex_[0]; }
  GLuint relief() const { return tex_[1]; }
  // stale: a byte for each cell, taken back here. The rows from h on hold loose pieces, they always count as seen.
  void Update(GLuint map, int w, int h, int rows, std::vector<uint8_t> *stale, const float (&seen)[4], Vec3 grass) {
    if (!w || !rows || stale->size() != (size_t)(w * rows)) return;
    if (!sh_) {
      sh_ = new Shader(kPaintVs, kPaintFs);
      glGenFramebuffers(1, &fbo_), glGenVertexArrays(1, &vao_), glGenBuffers(1, &vbo_);
      glBindVertexArray(vao_), glBindBuffer(GL_ARRAY_BUFFER, vbo_), glVertexAttribPointer(0, 2, GL_FLOAT, GL_FALSE, 0, nullptr), glEnableVertexAttribArray(0);
      tex_[0] = MakeTexture(GL_LINEAR), tex_[1] = MakeTexture(GL_LINEAR);
    }
    glBindFramebuffer(GL_FRAMEBUFFER, fbo_);
    if (w != w_ || rows != rows_) {
      w_ = w, rows_ = rows;
      for (int i = 0; i < 2; i++) {
        glActiveTexture(GL_TEXTURE0), glBindTexture(GL_TEXTURE_2D, tex_[i]);
        glTexImage2D(GL_TEXTURE_2D, 0, GL_RGBA8, w * 8 * kFine, rows * 8 * kFine, 0, GL_RGBA, GL_UNSIGNED_BYTE, nullptr);
        glFramebufferTexture2D(GL_FRAMEBUFFER, i ? GL_COLOR_ATTACHMENT1 : GL_COLOR_ATTACHMENT0, GL_TEXTURE_2D, tex_[i], 0);
      }
      const GLenum both[2] = { GL_COLOR_ATTACHMENT0, GL_COLOR_ATTACHMENT1 };
      glDrawBuffers(2, both);
      const float none[4] = {};
      glClearBufferfv(GL_COLOR, 0, none), glClearBufferfv(GL_COLOR, 1, none);  // nothing painted: the scene shows the drawing itself there
      std::fill(stale->begin(), stale->end(), 1);
    }
    if (grass.x != grass_.x || grass.y != grass_.y || grass.z != grass_.z) grass_ = grass, std::fill(stale->begin(), stale->end(), 1);
    corners_.clear();
    int later = kLater;
    from_ = (from_ + kLater) % (w * rows);
    const int x0 = (int)std::floor(seen[0] / 8), y0 = (int)std::floor(seen[1] / 8), x1 = (int)std::floor(seen[2] / 8), y1 = (int)std::floor(seen[3] / 8);
    for (int k = 0; k < w * rows; k++) {
        const int at = (k + from_) % (w * rows), x = at % w, y = at / w;  // (each time from another cell on: moving water must not keep the others waiting)
        uint8_t &s = (*stale)[at];
        if (!s) continue;
        if (y < h && (x < x0 || x > x1 || y < y0 || y > y1) && later-- <= 0) continue;
        s = 0;
        const float l = (float)x, t = (float)y, r = l + 1, b = t + 1;
        corners_.insert(corners_.end(), { l, t, r, t, r, b, l, t, r, b, l, b });
      }
    if (corners_.empty()) return;
    glViewport(0, 0, w * 8 * kFine, rows * 8 * kFine), glDisable(GL_DEPTH_TEST), glDisable(GL_BLEND);
    sh_->Use(), sh_->Set("uMap", 0), sh_->Set("uRefine", 8), sh_->Set("uGrass", grass), sh_->Set("uCells", (float)w, (float)rows), BindTex(0, map);
    glBindVertexArray(vao_), glBindBuffer(GL_ARRAY_BUFFER, vbo_), glBufferData(GL_ARRAY_BUFFER, corners_.size() * sizeof(float), corners_.data(), GL_STREAM_DRAW);
    glDrawArrays(GL_TRIANGLES, 0, (GLsizei)(corners_.size() / 2));
  }
private:
  static constexpr int kFine = 2, kLater = 512;  // finer than the drawing by; cells out of sight for each picture
  Shader *sh_ = nullptr;
  GLuint fbo_ = 0, vao_ = 0, vbo_ = 0, tex_[2] = {};
  int w_ = 0, rows_ = 0, from_ = 0;
  Vec3 grass_{ -1, -1, -1 };
  std::vector<float> corners_;
};
