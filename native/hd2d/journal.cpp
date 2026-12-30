// What the view was doing, written down at once: when a driver or the view itself stops the program, the next start can say where.
#include <dlfcn.h>
#include <fcntl.h>
#include <signal.h>
#include <stdarg.h>
#include <stdio.h>
#include <string.h>
#include <unistd.h>
#include <unwind.h>
#include "bridge.h"
#include "journal.h"
static int g_file = -1;
static volatile int g_inside;
static struct sigaction g_before[NSIG];
static const int kSignals[] = { SIGSEGV, SIGBUS, SIGILL, SIGFPE, SIGABRT, SIGTRAP };

static void Say(const char *f, ...) {
  char line[512];
  va_list a;
  va_start(a, f);
  int n = vsnprintf(line, sizeof(line), f, a);
  va_end(a);
  if (n > (int)sizeof(line) - 1) n = sizeof(line) - 1;
  if (g_file >= 0 && n > 0) (void)!write(g_file, line, n);
}
void hd_step(const char *what) { if (g_file >= 0) Say("%s\n", what); }

static void Place(void *pc) {
  Dl_info i;
  if (!dladdr(pc, &i) || !i.dli_fname) { Say("  %p\n", pc); return; }
  const char *file = strrchr(i.dli_fname, '/');
  Say("  %s +0x%lx %s\n", file ? file + 1 : i.dli_fname, (unsigned long)((char *)pc - (char *)i.dli_fbase), i.dli_sname ? i.dli_sname : "");
}
static _Unwind_Reason_Code Frame(_Unwind_Context *c, void *left) {
  if (void *pc = (void *)_Unwind_GetIP(c)) Place(pc);
  return --*(int *)left > 0 ? _URC_NO_REASON : _URC_END_OF_STACK;
}
static void Stopped(int sig, siginfo_t *info, void *context) {
  if (g_inside && gettid() == g_inside && g_file >= 0) {
    g_inside = 0;
    Say("stopped: signal %d, code %d, address %p\n", sig, info->si_code, info->si_addr);
#ifdef __aarch64__
    const ucontext_t *u = (const ucontext_t *)context;
    Place((void *)u->uc_mcontext.pc), Place((void *)u->uc_mcontext.regs[30]);
#endif
    int left = 24;
    _Unwind_Backtrace(Frame, &left);
    fsync(g_file);
  }
  const struct sigaction &b = g_before[sig];
  if (b.sa_flags & SA_SIGINFO && b.sa_sigaction) b.sa_sigaction(sig, info, context);
  else if (b.sa_handler != SIG_DFL && b.sa_handler != SIG_IGN) b.sa_handler(sig);
  else sigaction(sig, &b, nullptr);  // the same happens again, now as ever
}

HdInside::HdInside() : before(g_inside) { if (g_file >= 0) g_inside = gettid(); }
HdInside::~HdInside() { g_inside = before; }

void hd_journal(const char *path) {
  if (path && g_file < 0) {
    g_file = open(path, O_WRONLY | O_CREAT | O_APPEND | O_CLOEXEC, 0644);
    struct sigaction a = {};
    a.sa_sigaction = Stopped, a.sa_flags = SA_SIGINFO | SA_ONSTACK;
    for (int s : kSignals) sigaction(s, &a, &g_before[s]);
  } else if (!path && g_file >= 0) {
    for (int s : kSignals) {
      struct sigaction now;
      if (!sigaction(s, nullptr, &now) && now.sa_sigaction == Stopped) sigaction(s, &g_before[s], nullptr);
    }
    close(g_file), g_file = -1;
  }
}
