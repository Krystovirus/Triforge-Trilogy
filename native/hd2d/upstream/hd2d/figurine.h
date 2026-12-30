// Triforge: a drawing of a figure with a form of its own, for the diorama look. Nothing is modelled here: the game's own picture is
// taken, whatever it shows, with every detail it has. Only the borders of its colours are cut finer, and between its dark
// lines it is blown up a little like a cushion, for the light.
#pragma once
#include <algorithm>
#include <cmath>
#include <cstdint>
#include <cstring>
#include <vector>

namespace hd2d {
struct Figurine {
  static constexpr int kFine = 6, kEdge = 2, kCoarse = 3;  // finer than the drawing by; empty pixels of the drawing around it; the form is worked out on a grid of so many fine ones
  int w = 0, h = 0;                      // of the results
  std::vector<uint32_t> paint, shape;    // shape: slope to the right and downwards, how high

  // px: w0 x h0 pixels of the drawing, 0 where there is nothing.
  void Bake(const uint32_t *px, int w0, int h0) {
    const int W = w0 + 2 * kEdge, H = h0 + 2 * kEdge;
    w = W * kFine, h = H * kFine;
    std::vector<uint32_t> colour{ 0 };  // those in use, 0: nothing
    std::vector<uint8_t> at(W * H, 0);
    for (int y = 0; y < h0; y++)
      for (int x = 0; x < w0; x++) {
        const uint32_t c = px[y * w0 + x];
        if (!c) continue;
        size_t k = 1;
        while (k < colour.size() && colour[k] != c) k++;
        if (k == colour.size()) { if (k == 63) k = 62; else colour.push_back(c); }
        at[(y + kEdge) * W + x + kEdge] = (uint8_t)k;
      }
    const int n = (int)colour.size();
    std::vector<float> r(n), g(n), b(n), bright(n);
    float most = 0;
    for (int k = 1; k < n; k++) {
      r[k] = (float)(colour[k] & 255), g[k] = (float)(colour[k] >> 8 & 255), b[k] = (float)(colour[k] >> 16 & 255);
      bright[k] = (0.30f * r[k] + 0.59f * g[k] + 0.11f * b[k]) / 255, most = std::max(most, bright[k]);
    }
    const float limit = std::min(0.18f, 0.24f * most);  // darker than that is a line
    // Every fine pixel belongs to the colour that weighs most around it.
    float weight[kFine][5];
    for (int f = 0; f < kFine; f++)
      for (int k = 0; k < 5; k++) { const float d = k - 2 + 0.5f - (f + 0.5f) / kFine; weight[f][k] = std::exp(-d * d / (2 * 0.40f * 0.40f)); }
    const int cw = w / kCoarse, ch = h / kCoarse;
    std::vector<float> whole(cw * ch, 0), parts(cw * ch, 0), pull(cw * ch, 0), sum(n, 0);
    std::vector<uint8_t> inside(cw * ch, 0);
    paint.assign(w * h, 0), shape.assign(w * h, 0x00008080u);
    for (int Y = 0; Y < H; Y++)
      for (int X = 0; X < W; X++) {
        const int y0 = std::max(Y - 2, 0), y1 = std::min(Y + 2, H - 1), x0 = std::max(X - 2, 0), x1 = std::min(X + 2, W - 1), own = at[Y * W + X];
        bool alike = true;
        for (int v = y0; v <= y1 && alike; v++) for (int u = x0; u <= x1 && alike; u++) alike = at[v * W + u] == own;
        if (alike && !own) continue;
        for (int fy = 0; fy < kFine; fy++)
          for (int fx = 0; fx < kFine; fx++) {
            const int x = X * kFine + fx, y = Y * kFine + fy;
            float R, G, B, in, dark;
            if (alike) R = r[own], G = g[own], B = b[own], in = 1, dark = bright[own] < limit ? 1.0f : 0.0f;
            else {
              int kinds[25], count = 0;
              for (int v = y0; v <= y1; v++)
                for (int u = x0; u <= x1; u++) {
                  const int k = at[v * W + u];
                  if (sum[k] == 0) kinds[count++] = k;
                  sum[k] += weight[fy][v - Y + 2] * weight[fx][u - X + 2];
                }
              float top = 0, total = 0, none = 0;
              for (int j = 0; j < count; j++) top = std::max(top, sum[kinds[j]]);
              R = G = B = dark = 0;
              for (int j = 0; j < count; j++) {
                const int k = kinds[j];
                float p = sum[k] / top;
                sum[k] = 0;
                p *= p * p, p *= p, p *= p;
                total += p;
                if (!k) { none = p; continue; }
                R += p * r[k], G += p * g[k], B += p * b[k], dark += bright[k] < limit ? p : 0;
              }
              const float body = std::max(total - none, 1e-6f);
              in = (total - none) / total, R /= body, G /= body, B /= body, dark /= body;
            }
            paint[y * w + x] = (uint32_t)(R + 0.5f) | (uint32_t)(G + 0.5f) << 8 | (uint32_t)(B + 0.5f) << 16 | (uint32_t)(in * 255 + 0.5f) << 24;
            if (fx % kCoarse == kCoarse / 2 && fy % kCoarse == kCoarse / 2) {
              const int i = y / kCoarse * cw + x / kCoarse;
              inside[i] = in > 0.5f, pull[i] = dark * 1.4f;
            }
          }
      }
    // The cushion: two of them, over the whole figure and between the lines.
    for (int step = 0; step < 60; step++)
      for (int yy = 1; yy + 1 < ch; yy++) {
        const bool back = step & 1;  // there and back, so that it spreads fast
        const int y = back ? ch - 1 - yy : yy;
        for (int xx = 1; xx + 1 < cw; xx++) {
          const int i = y * cw + (back ? cw - 1 - xx : xx);
          if (!inside[i]) continue;
          whole[i] += 1.6f * ((whole[i - 1] + whole[i + 1] + whole[i - cw] + whole[i + cw] + 4) * 0.25f - whole[i]);
          parts[i] += 1.6f * ((parts[i - 1] + parts[i + 1] + parts[i - cw] + parts[i + cw] + 4) / (4 + pull[i]) - parts[i]);
        }
      }
    std::vector<float> high(cw * ch);
    for (int i = 0; i < cw * ch; i++) high[i] = (0.45f * std::sqrt(std::max(whole[i], 0.0f)) + 0.90f * std::sqrt(std::max(parts[i], 0.0f))) * kCoarse / kFine;  // in pixels of the drawing
    Smooth(high, cw, ch, 1);
    auto byte = [](float v) { return (uint32_t)(std::min(std::max(v, 0.0f), 1.0f) * 255 + 0.5f); };
    std::vector<uint32_t> form(cw * ch);
    for (int y = 0; y < ch; y++)
      for (int x = 0; x < cw; x++) {
        const int i = y * cw + x;
        const float gx = (high[x + 1 < cw ? i + 1 : i] - high[x ? i - 1 : i]) * 0.5f * kFine / kCoarse, gy = (high[y + 1 < ch ? i + cw : i] - high[y ? i - cw : i]) * 0.5f * kFine / kCoarse;
        form[i] = byte(gx * 0.125f + 0.5f) | byte(gy * 0.125f + 0.5f) << 8 | byte(high[i] / 8) << 16 | 0xff000000u;
      }
    for (int y = 0; y < h; y++)  // smooth between the points of the grid
      for (int x = 0; x < w; x++) {
        if (!(paint[y * w + x] >> 24)) continue;
        const float u = std::min(std::max((x + 0.5f) / kCoarse - 0.5f, 0.0f), cw - 1.001f), v = std::min(std::max((y + 0.5f) / kCoarse - 0.5f, 0.0f), ch - 1.001f);
        const int X = (int)u, Y = (int)v, e = (int)((u - X) * 16), f = (int)((v - Y) * 16);
        const uint32_t a = form[Y * cw + X], b2 = form[Y * cw + X + 1], c = form[(Y + 1) * cw + X], d = form[(Y + 1) * cw + X + 1];
        uint32_t o = 0xff000000u;
        for (int s = 0; s < 24; s += 8) o |= (((a >> s & 255) * (16 - e) + (b2 >> s & 255) * e) * (16 - f) + ((c >> s & 255) * (16 - e) + (d >> s & 255) * e) * f + 128) >> 8 << s;
        shape[y * w + x] = o;
      }
  }
private:
  std::vector<float> line_;
  void Smooth(std::vector<float> &m, int mw, int mh, int far) {  // a box, there and across
    const float part = 1.0f / (2 * far + 1);
    line_.resize(std::max(mw, mh));
    for (int y = 0; y < mh; y++) {
      float *p = &m[y * mw], sum = 0;
      for (int x = -far; x <= far; x++) sum += p[std::min(std::max(x, 0), mw - 1)];
      for (int x = 0; x < mw; x++) line_[x] = sum * part, sum += p[std::min(x + far + 1, mw - 1)] - p[std::max(x - far, 0)];
      memcpy(p, line_.data(), mw * sizeof(float));
    }
    for (int x = 0; x < mw; x++) {
      float *p = &m[x], sum = 0;
      for (int y = -far; y <= far; y++) sum += p[std::min(std::max(y, 0), mh - 1) * mw];
      for (int y = 0; y < mh; y++) line_[y] = sum * part, sum += p[std::min(y + far + 1, mh - 1) * mw] - p[std::max(y - far, 0) * mw];
      for (int y = 0; y < mh; y++) p[y * mw] = line_[y];
    }
  }
};
}  // namespace hd2d
