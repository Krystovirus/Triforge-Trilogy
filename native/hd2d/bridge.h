// The 3D view of A Link to the Past as a library: Triforge plays the game, this draws what it finds in the game's memory.
#pragma once
#include <stdint.h>
#ifdef __cplusplus
extern "C" {
#endif
#define HD_API __attribute__((visibility("default")))
enum { HD_VERSION = 2 };

typedef struct HdLayer { uint16_t h_scroll, v_scroll, tilemap, tiles; uint8_t wider, higher, pad[2]; } HdLayer;

// The registers of the picture chip after a frame of the game.
typedef struct HdRegs {
  HdLayer layer[4];
  uint16_t obj_tiles1, obj_tiles2;
  int16_t m7[8];
  uint8_t screen_enabled[2], screen_windowed[2];
  uint8_t obj_size, mosaic_enabled, mosaic_size, mode;
  uint8_t clip_mode, prevent_math, add_subscreen, subtract, half, math_enabled;
  uint8_t fixed_r, fixed_g, fixed_b, forced_blank, brightness, extra_left_right;
  uint8_t window1_left, window1_right, window2_left, window2_right;
  uint32_t window_sel;
  uint8_t m7_large, m7_char_fill, m7_flip_x, m7_flip_y;
} HdRegs;

typedef void *(*HdProc)(const char *name);
// Assets: the game's data as Triforge takes it out of the player's ROM (it has to stay where it is). 0: all is well.
HD_API int hd_open(const uint8_t *assets, int size);
// After each frame of the game. owners: for each of the 128 pieces its kind and number (scene.h). marks: how many marks (slot, size, flags, tile, x, y) the world map has.
HD_API void hd_frame(const uint8_t *ram, const uint16_t *vram, const uint16_t *cgram, const uint16_t *oam, const HdRegs *regs, const uint8_t *owners, const int16_t *marks, int num_marks);
HD_API void hd_keep_link(const uint8_t *oam, const uint8_t *ext, int first);  // his pieces below the magic cape
HD_API void hd_boulder(int sprite);
HD_API void hd_forget(void);                       // another saved state
// Into that framebuffer of the current OpenGL context, whose state is as before afterwards. 1: drawn, 0: this has no 3D view, -1: hd_error
HD_API int hd_draw(unsigned flat_tex, int flat_w, int flat_h, unsigned target, int width, int height);
HD_API int hd_draw_texture(unsigned flat_tex, int flat_w, int flat_h, unsigned texture, int width, int height);  // the same into a texture (its first row is the lowest)
HD_API int hd_available(void);
enum { HD_BLOOM, HD_EFFECTS, HD_EFFECTS_OFF, HD_SHARP, HD_ANGLE, HD_SOFT, HD_BOSS_CAMERA, HD_DAYTIME, HD_HUD, HD_DIORAMA, HD_ROUND_FIGURES };
HD_API void hd_set(int what, int value);
HD_API float hd_hour(void);
HD_API void hd_set_hour(float hour);
HD_API const char *hd_error(void);
HD_API int hd_version(void);
// From now on each step is written into that file, and where the view stopped the program; 0: no longer. For the first pictures only.
HD_API void hd_journal(const char *path);
#ifdef __cplusplus
}
#endif
