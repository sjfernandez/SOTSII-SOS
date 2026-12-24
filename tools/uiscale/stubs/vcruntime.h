// Just enough of Microsoft's C library for the Windows headers. The helper doesn't link to it.
#pragma once
#include <stdarg.h>
typedef __SIZE_TYPE__ size_t;
typedef __PTRDIFF_TYPE__ ptrdiff_t;
typedef unsigned short wchar_t;
#define _WCHAR_T_DEFINED
#define _SIZE_T_DEFINED
#ifndef NULL
#define NULL ((void *)0)
#endif
void *__cdecl memset(void *, int, size_t);
void *__cdecl memcpy(void *, const void *, size_t);
void *__cdecl memmove(void *, const void *, size_t);
int __cdecl memcmp(const void *, const void *, size_t);
size_t __cdecl strlen(const char *);
size_t __cdecl wcslen(const wchar_t *);
