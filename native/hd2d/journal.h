#pragma once
#ifdef __cplusplus
extern "C" void hd_step(const char *what);  // while there is a journal: what comes next
struct HdInside { int before; HdInside(); ~HdInside(); };  // the view is at work: a signal is its own
#endif
