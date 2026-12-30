#pragma once
#ifdef __cplusplus
extern "C" {
#endif
extern int hd_es;               // OpenGL ES, not the one of the computers
int hd_gl_load(void);
void *hd_gl_proc(const char *name);
#ifdef __cplusplus
}
#endif
