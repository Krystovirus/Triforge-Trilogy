// Between Triforge and the 3D view: see bridge.h. The game's own code is in here too, but it never plays: the view only asks it for
// what lies around the loaded area. Each frame its memory becomes a copy of that of the game Triforge plays.
#include "third_party/gl_core/gl_core_3_1.h"
#include "gl_load.h"
#include "bridge.h"
#include <math.h>
#include <stdio.h>
#include <string.h>
#include <time.h>
#include <exception>
#include <string>
#include "hd2d/clock.h"
extern "C" {
#include "src/types.h"
#include "src/variables.h"
#include "src/zelda_rtl.h"
#include "src/assets.h"
#include "src/config.h"
#include "src/util.h"
#include "snes/ppu.h"
#include "snes/dma.h"
#include "hd2d/scene.h"
#include "hd2d/stage.h"
#include "hd2d/drama.h"
#include "hd2d/hd2d.h"
#include "hd2d/settings.h"
#include "journal.h"
void Hd2d_SetOwner(int piece, int kind, int index);
void Hd2d_SetCape(const uint8_t *oam, const uint8_t *ext, int first);

// ---- what the rest of that program would have given
const uint8 *g_asset_ptrs[kNumberOfAssets];
uint32 g_asset_sizes[kNumberOfAssets];
Config g_config;
Hd2dPrefs g_hd2d_prefs = { 1, 1, 0, 0, 0, 0, 0, 0, 0, 100, 0, 0, 0, 0, {}, 0, 0, 0, 0, -1, 0 };
MemBlk FindInAssetArray(int asset, int idx) { return FindIndexInMemblk((MemBlk){ g_asset_ptrs[asset], g_asset_sizes[asset] }, idx); }
bool Hd2dSettings_Open(void) { return false; }
void Hd2dSettings_Draw(unsigned *, int, int, int) {}
void ZeldaApuLock() {}
void ZeldaApuUnlock() {}
unsigned hd_ticks(void) { timespec t; clock_gettime(CLOCK_MONOTONIC, &t); return (unsigned)(t.tv_sec * 1000 + t.tv_nsec / 1000000); }
char *hd_getenv(const char *) { return nullptr; }     // (its switches for checks)
}

extern "C" int hd_diorama, hd_round_figures; int hd_diorama, hd_round_figures = 1;
namespace {
std::string g_error;
bool g_open, g_loaded, g_broken, g_no_hud;
uint8 g_sram[8192];

// Everything the view changes, as it was: Triforge's library keeps account of it.
struct Kept {
  enum { kUnits = 12 };
  GLint program, unit, vao, array_buffer, element_buffer, unpack_buffer, draw, read, viewport[4], align, row, blend[6], depth_func, stencil[7], tex[kUnits], tex_array[kUnits];
  GLboolean on[7], depth_mask, colour[4];
  static constexpr GLenum kCaps[7] = { GL_BLEND, GL_DEPTH_TEST, GL_STENCIL_TEST, GL_CULL_FACE, GL_SCISSOR_TEST, GL_POLYGON_OFFSET_FILL, 0x8DB9 /* sRGB */ };
  GLfloat clear[4];
  Kept() {
    glGetIntegerv(GL_CURRENT_PROGRAM, &program), glGetIntegerv(GL_ACTIVE_TEXTURE, &unit), glGetIntegerv(GL_VERTEX_ARRAY_BINDING, &vao), glGetIntegerv(GL_ARRAY_BUFFER_BINDING, &array_buffer);
    glGetIntegerv(GL_ELEMENT_ARRAY_BUFFER_BINDING, &element_buffer), glGetIntegerv(GL_PIXEL_UNPACK_BUFFER_BINDING, &unpack_buffer);
    glGetIntegerv(GL_DRAW_FRAMEBUFFER_BINDING, &draw), glGetIntegerv(GL_READ_FRAMEBUFFER_BINDING, &read), glGetIntegerv(GL_VIEWPORT, viewport);
    glGetIntegerv(GL_UNPACK_ALIGNMENT, &align), glGetIntegerv(GL_UNPACK_ROW_LENGTH, &row);
    static const GLenum kBlend[6] = { GL_BLEND_SRC_RGB, GL_BLEND_DST_RGB, GL_BLEND_SRC_ALPHA, GL_BLEND_DST_ALPHA, GL_BLEND_EQUATION_RGB, GL_BLEND_EQUATION_ALPHA };
    for (int i = 0; i < 6; i++) glGetIntegerv(kBlend[i], &blend[i]);
    static const GLenum kStencil[7] = { GL_STENCIL_FUNC, GL_STENCIL_REF, GL_STENCIL_VALUE_MASK, GL_STENCIL_FAIL, GL_STENCIL_PASS_DEPTH_FAIL, GL_STENCIL_PASS_DEPTH_PASS, GL_STENCIL_WRITEMASK };
    for (int i = 0; i < 7; i++) glGetIntegerv(kStencil[i], &stencil[i]);
    glGetIntegerv(GL_DEPTH_FUNC, &depth_func), glGetBooleanv(GL_DEPTH_WRITEMASK, &depth_mask), glGetBooleanv(GL_COLOR_WRITEMASK, colour), glGetFloatv(GL_COLOR_CLEAR_VALUE, clear);
    for (int i = 0; i < Caps(); i++) on[i] = glIsEnabled(kCaps[i]);
    for (int i = 0; i < kUnits; i++) glActiveTexture(GL_TEXTURE0 + i), glGetIntegerv(GL_TEXTURE_BINDING_2D, &tex[i]), glGetIntegerv(GL_TEXTURE_BINDING_2D_ARRAY, &tex_array[i]);
    // and what the view takes for granted
    for (int i = 0; i < Caps(); i++) glDisable(kCaps[i]);
    glColorMask(GL_TRUE, GL_TRUE, GL_TRUE, GL_TRUE), glDepthMask(GL_TRUE), glStencilMask(255), glBlendEquation(GL_FUNC_ADD);
    glBindBuffer(GL_PIXEL_UNPACK_BUFFER, 0), glPixelStorei(GL_UNPACK_ALIGNMENT, 4), glPixelStorei(GL_UNPACK_ROW_LENGTH, 0);
  }
  ~Kept() {
    glUseProgram(program), glBindVertexArray(vao), glBindBuffer(GL_ARRAY_BUFFER, array_buffer), glBindBuffer(GL_ELEMENT_ARRAY_BUFFER, element_buffer), glBindBuffer(GL_PIXEL_UNPACK_BUFFER, unpack_buffer);
    glBindFramebuffer(GL_DRAW_FRAMEBUFFER, draw), glBindFramebuffer(GL_READ_FRAMEBUFFER, read), glViewport(viewport[0], viewport[1], viewport[2], viewport[3]);
    glPixelStorei(GL_UNPACK_ALIGNMENT, align), glPixelStorei(GL_UNPACK_ROW_LENGTH, row);
    glBlendFuncSeparate(blend[0], blend[1], blend[2], blend[3]), glBlendEquationSeparate(blend[4], blend[5]);
    glStencilFunc(stencil[0], stencil[1], stencil[2]), glStencilOp(stencil[3], stencil[4], stencil[5]), glStencilMask(stencil[6]);
    glDepthFunc(depth_func), glDepthMask(depth_mask), glColorMask(colour[0], colour[1], colour[2], colour[3]), glClearColor(clear[0], clear[1], clear[2], clear[3]);
    for (int i = 0; i < Caps(); i++) on[i] ? glEnable(kCaps[i]) : glDisable(kCaps[i]);
    for (int i = 0; i < kUnits; i++) glActiveTexture(GL_TEXTURE0 + i), glBindTexture(GL_TEXTURE_2D, tex[i]), glBindTexture(GL_TEXTURE_2D_ARRAY, tex_array[i]);
    glActiveTexture(unit);
  }
  static int Caps() { return hd_es ? 6 : 7; }
};
constexpr GLenum Kept::kCaps[7];
}  // namespace

extern "C" void NORETURN Die(const char *error) { throw std::string(error); }

int hd_version(void) { return HD_VERSION; }
const char *hd_error(void) { return g_error.c_str(); }

int hd_open(const uint8_t *data, int size) {
  HdInside inside;
  hd_step("the game's data");
  static const uint8 kSig[] = { kAssets_Sig };
  const uint32 length = size;
  if (length < 88 + kNumberOfAssets * 4 || memcmp(data, kSig, 48) != 0 || *(const uint32 *)(data + 80) != kNumberOfAssets) return g_error = "not the data this view knows", -1;
  uint32 offset = 88 + kNumberOfAssets * 4 + *(const uint32 *)(data + 84);
  for (int i = 0; i < kNumberOfAssets; i++) {
    const uint32 n = *(const uint32 *)(data + 88 + i * 4);
    offset = (offset + 3) & ~3;
    if ((uint64)offset + n > length) return g_error = "the data is cut short", -1;
    g_asset_sizes[i] = n, g_asset_ptrs[i] = data + offset, offset += n;
  }
  if (!g_open) {
    g_zenv.dma = dma_init(NULL), g_zenv.ppu = ppu_init(), g_zenv.ram = g_ram, g_zenv.vram = g_zenv.ppu->vram, g_zenv.sram = g_sram;
    dma_reset(g_zenv.dma), ppu_reset(g_zenv.ppu);
    Hd2d_SetEnabled(true, true);
    hd2d::ClockSet(true);
  }
  g_open = true;
  return 0;
}

void hd_frame(const uint8_t *ram, const uint16_t *vram, const uint16_t *cgram, const uint16_t *oam, const HdRegs *r, const uint8_t *owners, const int16_t *marks, int num_marks) {
  if (!g_open || g_broken) return;
  HdInside inside;
  hd_step("a frame of the game");
  try {
  Ppu *p = g_zenv.ppu;
  Hd2d_BeginFrame();
  memcpy(g_ram, ram, 0x20000), memcpy(p->vram, vram, sizeof(p->vram)), memcpy(p->cgram, cgram, sizeof(p->cgram)), memcpy(p->oam, oam, sizeof(p->oam));
  for (int i = 0; i < 4; i++) {
    const HdLayer &l = r->layer[i];
    p->bgLayer[i].hScroll = l.h_scroll, p->bgLayer[i].vScroll = l.v_scroll, p->bgLayer[i].tilemapAdr = l.tilemap, p->bgLayer[i].tileAdr = l.tiles, p->bgLayer[i].tilemapWider = l.wider, p->bgLayer[i].tilemapHigher = l.higher;
  }
  p->objTileAdr1 = r->obj_tiles1, p->objTileAdr2 = r->obj_tiles2, p->objSize = r->obj_size;
  for (int i = 0; i < 8; i++) p->m7matrix[i] = r->m7[i];
  for (int i = 0; i < 2; i++) p->screenEnabled[i] = r->screen_enabled[i], p->screenWindowed[i] = r->screen_windowed[i];
  p->mosaicEnabled = r->mosaic_enabled, p->mosaicSize = r->mosaic_size, p->mode = r->mode;
  p->clipMode = r->clip_mode, p->preventMathMode = r->prevent_math, p->addSubscreen = r->add_subscreen, p->subtractColor = r->subtract, p->halfColor = r->half, p->mathEnabled = r->math_enabled;
  p->fixedColorR = r->fixed_r, p->fixedColorG = r->fixed_g, p->fixedColorB = r->fixed_b, p->forcedBlank = r->forced_blank, p->brightness = r->brightness;
  p->extraLeftRight = r->extra_left_right;
  p->window1left = r->window1_left, p->window1right = r->window1_right, p->window2left = r->window2_left, p->window2right = r->window2_right, p->windowsel = r->window_sel;
  p->m7largeField = r->m7_large, p->m7charFill = r->m7_char_fill, p->m7xFlip = r->m7_flip_x, p->m7yFlip = r->m7_flip_y;
  // the hearts and the counters are on the lower screen: not here too (their rows of the text layer, not the texts below them)
  if (g_no_hud && r->mode == 1 && !r->layer[2].v_scroll) for (int i = 0x40; i < 0x100; i++) p->vram[(r->layer[2].tilemap + i) & 0x7fff] = 0x207f;
  for (int i = 0; i < 128 && owners; i++) if (owners[2 * i]) Hd2d_SetOwner(i, owners[2 * i], owners[2 * i + 1]);
  for (int i = 0; i < num_marks; i++, marks += 6) {
    const uint16 x = link_x_coord_spexit, y = link_y_coord_spexit;
    link_x_coord_spexit = marks[4], link_y_coord_spexit = marks[5];
    Hd2dStage_Marker(marks[0], marks[1], marks[2], marks[3]);
    link_x_coord_spexit = x, link_y_coord_spexit = y;
  }
  Hd2dDrama_Frame();
  } catch (const std::string &e) { g_error = e, g_broken = true; }
}

void hd_keep_link(const uint8_t *oam, const uint8_t *ext, int first) { Hd2d_SetCape(oam, ext, first); }
void hd_boulder(int k) { if (g_open) Hd2d_BoulderStarts(k); }
void hd_forget(void) { Hd2dFar_Forget(); }
int hd_available(void) { return g_open && Hd2dScene_Available(); }

static int Draw(unsigned flat_tex, int flat_w, int flat_h, unsigned target, unsigned texture, int width, int height) {
  if (!g_open || g_broken) return -1;
  HdInside inside;
  try {
    if (!g_loaded) {
      hd_step("OpenGL");
      if (!hd_gl_load()) return g_broken = true, g_error = "OpenGL 3.3 or OpenGL ES 3.2 is needed", -1;
      g_loaded = true;
      for (GLenum k : { GL_VERSION, GL_RENDERER, GL_VENDOR }) { const char *s = (const char *)glGetString(k); hd_step(s ? s : "?"); }
    }
    hd_step("the state");
    Kept kept;
    if (texture) {
      static GLuint fbo;
      if (!fbo) glGenFramebuffers(1, &fbo);
      glBindFramebuffer(GL_FRAMEBUFFER, fbo), glFramebufferTexture2D(GL_FRAMEBUFFER, GL_COLOR_ATTACHMENT0, GL_TEXTURE_2D, texture, 0);
      if (glCheckFramebufferStatus(GL_FRAMEBUFFER) != GL_FRAMEBUFFER_COMPLETE) return g_error = "the picture's texture cannot be drawn into", -1;
      target = fbo;
    }
    hd_step("the picture");
    const int drawn = Hd2d_Draw(flat_tex, flat_w, flat_h, target, width, height) ? 1 : 0;
    hd_step(drawn ? "drawn" : "nothing to draw");
    return drawn;
  } catch (const std::string &e) { g_error = e; }
  catch (const std::exception &e) { g_error = e.what(); }
  g_broken = true;
  return -1;
}

int hd_draw(unsigned flat_tex, int flat_w, int flat_h, unsigned target, int width, int height) { return Draw(flat_tex, flat_w, flat_h, target, 0, width, height); }
int hd_draw_texture(unsigned flat_tex, int flat_w, int flat_h, unsigned texture, int width, int height) { return Draw(flat_tex, flat_w, flat_h, 0, texture, width, height); }

void hd_set(int what, int v) {
  switch (what) {
    case HD_BLOOM: if (Hd2d_IsOn(1) != (v != 0)) Hd2d_ToggleFilters(), Hd2d_NoNotice(); break;
    case HD_EFFECTS: if (Hd2d_IsOn(2) != (v != 0)) Hd2d_ToggleEffects(), Hd2d_NoNotice(); break;
    case HD_EFFECTS_OFF: g_hd2d_prefs.effects_off = v; break;
    case HD_SHARP: g_hd2d_prefs.sharp = v; break;
    case HD_ANGLE: g_hd2d_prefs.angle = v - kHd2dAngle_Usual; break;
    case HD_SOFT: g_hd2d_prefs.soft = v; break;
    case HD_BOSS_CAMERA: g_hd2d_prefs.camera = v; break;
    case HD_HUD: g_no_hud = !v; break;
    case HD_ROUND_FIGURES: hd_round_figures = v; break;
    case HD_DIORAMA: hd_diorama = v; break;  // (with HD_BLOOM)
    case HD_DAYTIME: hd2d::ClockSet(v != 0); break;
  }
}
float hd_hour(void) { return hd2d::ClockHour(); }
void hd_set_hour(float hour) { hd2d::ClockSkip(hour - hd2d::ClockHour()); }
