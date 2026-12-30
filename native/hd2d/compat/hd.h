// Goes before every file (build.py).
#pragma once
#ifdef __cplusplus
extern "C" {
#endif
char *hd_getenv(const char *name);
unsigned hd_ticks(void);
void *hd_gl_proc(const char *name);
#ifdef __cplusplus
}
#endif
