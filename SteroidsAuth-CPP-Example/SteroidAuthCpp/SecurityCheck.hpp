#pragma once

#ifdef _WIN32
#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#include <windows.h>
#endif

namespace steroid {
namespace security {

/// Educational runtime environment checks before authenticating software.
inline bool IsRemoteOrLocalDebuggerPresent() {
#ifdef _WIN32
    if (IsDebuggerPresent()) return true;
    BOOL remote = FALSE;
    CheckRemoteDebuggerPresent(GetCurrentProcess(), &remote);
    return remote == TRUE;
#else
    return false;
#endif
}

inline void SetConsoleTitleSafe(const char* title) {
#ifdef _WIN32
    SetConsoleTitleA(title);
#else
    (void)title;
#endif
}

} // namespace security
} // namespace steroid
