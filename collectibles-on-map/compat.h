#pragma once

#include <cstdint>
#include <vector>
#include <windows.h>

// ScriptHookV.lib exports MSVC C++ names. Give Zig's Windows GNU target
// the exact symbols for the SDK functions used by CollectiblesOnMap.
using KeyboardHandler = void (*)(DWORD, WORD, BYTE, BOOL, BOOL, BOOL, BOOL);
__declspec(dllimport) void keyboardHandlerRegister(KeyboardHandler) __asm__("?keyboardHandlerRegister@@YAXP6AXKGEHHHH@Z@Z");
__declspec(dllimport) void keyboardHandlerUnregister(KeyboardHandler) __asm__("?keyboardHandlerUnregister@@YAXP6AXKGEHHHH@Z@Z");
__declspec(dllimport) void scriptWait(DWORD) __asm__("?scriptWait@@YAXK@Z");
__declspec(dllimport) void scriptRegister(HMODULE, void (*)()) __asm__("?scriptRegister@@YAXPEAUHINSTANCE__@@P6AXXZ@Z");
__declspec(dllimport) void scriptUnregister(HMODULE) __asm__("?scriptUnregister@@YAXPEAUHINSTANCE__@@@Z");
__declspec(dllimport) void nativeInit(UINT64) __asm__("?nativeInit@@YAX_K@Z");
__declspec(dllimport) void nativePush64(UINT64) __asm__("?nativePush64@@YAX_K@Z");
__declspec(dllimport) PUINT64 nativeCall() __asm__("?nativeCall@@YAPEA_KXZ");
__declspec(dllimport) UINT64 *getGlobalPtr(int) __asm__("?getGlobalPtr@@YAPEA_KH@Z");

#include <natives.h>

// The 2016 SDK predates the packed stat wrapper and takes mutable strings.
namespace STATS {
inline BOOL GET_PACKED_STAT_BOOL_CODE(int index, int slot) {
  return invoke<BOOL>(0xDA7EBFC49AE3F1B0, index, slot);
}
}
namespace GAMEPLAY {
inline Hash GET_HASH_KEY(const char *name) {
  return GET_HASH_KEY(const_cast<char *>(name));
}
}
