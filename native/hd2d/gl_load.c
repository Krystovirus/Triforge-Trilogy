// Finds OpenGL's functions, on Android those of OpenGL ES 3, and there bridges the few differences.
#include <dlfcn.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include "third_party/gl_core/gl_core_3_1.h"
#include "gl_load.h"
#undef glGetString
int hd_es;
static void *(*g_find)(const char *);
static void *g_lib[2];

#ifdef _WIN32
#error "not yet"
#endif

void *hd_gl_proc(const char *name) {
  if (!g_find) {
    static const char *kLibs[][2] = {
#ifdef __ANDROID__
      { "libEGL.so", "eglGetProcAddress" },
#else
      { "libGL.so.1", "glXGetProcAddressARB" }, { "libEGL.so.1", "eglGetProcAddress" },
#endif
    };
    const char *es = getenv("HD_ES");
    for (int i = 0; i < (int)(sizeof(kLibs) / sizeof(kLibs[0])) && !g_find; i++) {
      if (es && i == 0 && sizeof(kLibs) / sizeof(kLibs[0]) > 1) continue;
      g_lib[0] = dlopen(kLibs[i][0], RTLD_NOW | RTLD_GLOBAL);
      if (g_lib[0]) *(void **)&g_find = dlsym(g_lib[0], kLibs[i][1]);
    }
#ifdef __ANDROID__
    g_lib[1] = dlopen("libGLESv3.so", RTLD_NOW);
#endif
  }
  void *p = g_lib[1] ? dlsym(g_lib[1], name) : NULL;
  if (!p && g_find) p = g_find(name);
  return p;
}

// ---- OpenGL ES 3
static void (*r_TexImage2D)(GLenum, GLint, GLint, GLsizei, GLsizei, GLint, GLenum, GLenum, const void *);
static void (*r_TexImage3D)(GLenum, GLint, GLint, GLsizei, GLsizei, GLsizei, GLint, GLenum, GLenum, const void *);
static void (*r_DrawBuffers)(GLsizei, const GLenum *);
static void (*r_BeginQuery)(GLenum, GLuint);
static void (*r_EndQuery)(GLenum);
static void (*r_Enable)(GLenum);
static void (*r_LinkProgram)(GLuint);
static void (*r_ShaderSource)(GLuint, GLsizei, const GLchar *const *, const GLint *);
#define ANY_SAMPLES 0x8C2F

static void Fit(GLint inside, GLenum *format, GLenum *type) {
  switch (inside) {
    case GL_DEPTH_COMPONENT24: *format = GL_DEPTH_COMPONENT, *type = GL_UNSIGNED_INT; break;
    case GL_R8: *format = GL_RED, *type = GL_UNSIGNED_BYTE; break;
    case GL_RGBA8: *format = GL_RGBA, *type = GL_UNSIGNED_BYTE; break;
    case GL_RG32F: *format = GL_RG, *type = GL_FLOAT; break;
    case GL_RGBA16F: *format = GL_RGBA, *type = GL_FLOAT; break;
  }
}
static void e_TexImage2D(GLenum t, GLint l, GLint in, GLsizei w, GLsizei h, GLint b, GLenum f, GLenum ty, const void *p) { Fit(in, &f, &ty), r_TexImage2D(t, l, in, w, h, b, f, ty, p); }
static void e_TexImage3D(GLenum t, GLint l, GLint in, GLsizei w, GLsizei h, GLsizei d, GLint b, GLenum f, GLenum ty, const void *p) { Fit(in, &f, &ty), r_TexImage3D(t, l, in, w, h, d, b, f, ty, p); }
static void e_Enable(GLenum c) { if (c != 0x8642) r_Enable(c); }  // (the size of points, always on there)
static void e_DrawBuffer(GLenum b) { r_DrawBuffers(1, &b); }
static void e_BeginQuery(GLenum t, GLuint q) { r_BeginQuery(t == GL_SAMPLES_PASSED ? ANY_SAMPLES : t, q); }
static void e_EndQuery(GLenum t) { r_EndQuery(t == GL_SAMPLES_PASSED ? ANY_SAMPLES : t); }
static void e_MultiDrawArrays(GLenum mode, const GLint *first, const GLsizei *count, GLsizei n) { for (int i = 0; i < n; i++) if (count[i] > 0) _ptrc_glDrawArrays(mode, first[i], count[i]); }
static void e_ShaderSource(GLuint s, GLsizei n, const GLchar *const *src, const GLint *len) {
  static const char kOld[] = "#version 330 core";
  const char *all = src[0];
  if (n != 1 || strncmp(all, kOld, sizeof(kOld) - 1)) { r_ShaderSource(s, n, src, len); return; }
  const char *parts[2] = { "#version 300 es\nprecision highp float; precision highp int; precision highp sampler2D; precision highp sampler2DShadow; precision highp sampler2DArrayShadow;", all + sizeof(kOld) - 1 };
  // a uniform cannot have a value of its own there: e_LinkProgram gives it
  static const char kTint[] = "uniform vec3 uTint = vec3(1);";
  const char *tint = strstr(parts[1], kTint);
  if (!tint) { r_ShaderSource(s, 2, parts, NULL); return; }
  const char *three[4] = { parts[0], parts[1], "uniform vec3 uTint;", tint + sizeof(kTint) - 1 };
  const GLint lens[4] = { -1, (GLint)(tint - parts[1]), -1, -1 };
  r_ShaderSource(s, 4, three, lens);
}
static void e_LinkProgram(GLuint p) {
  r_LinkProgram(p);
  const GLint at = _ptrc_glGetUniformLocation(p, "uTint");
  if (at >= 0) _ptrc_glUseProgram(p), _ptrc_glUniform3f(at, 1, 1, 1);
}

int hd_gl_load(void) {
  if (!ogl_LoadFunctions()) return 0;
  const char *v = (const char *)_ptrc_glGetString(GL_VERSION);
  hd_es = v && strstr(v, "OpenGL ES") != NULL;
  _ptrc_glMultiDrawArrays = (void *)e_MultiDrawArrays;  // (there are drivers that draw nothing at all when the first part is empty)
  if (hd_es) {
    r_TexImage2D = (void *)_ptrc_glTexImage2D, _ptrc_glTexImage2D = (void *)e_TexImage2D;
    r_TexImage3D = (void *)_ptrc_glTexImage3D, _ptrc_glTexImage3D = (void *)e_TexImage3D;
    r_DrawBuffers = (void *)_ptrc_glDrawBuffers, _ptrc_glDrawBuffer = (void *)e_DrawBuffer;
    r_BeginQuery = (void *)_ptrc_glBeginQuery, _ptrc_glBeginQuery = (void *)e_BeginQuery;
    r_EndQuery = (void *)_ptrc_glEndQuery, _ptrc_glEndQuery = (void *)e_EndQuery;
    r_ShaderSource = (void *)_ptrc_glShaderSource, _ptrc_glShaderSource = (void *)e_ShaderSource;
    r_Enable = (void *)_ptrc_glEnable, _ptrc_glEnable = (void *)e_Enable;
    r_LinkProgram = (void *)_ptrc_glLinkProgram, _ptrc_glLinkProgram = (void *)e_LinkProgram;
  }
  return _ptrc_glColorMaski && _ptrc_glEnablei && _ptrc_glTexImage3D && _ptrc_glGenVertexArrays && _ptrc_glClearBufferfv;
}
