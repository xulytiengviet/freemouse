#pragma once
#include <stdint.h>
#if defined(_WIN32)
# ifdef FM_BUILD
#  define FM_API __declspec(dllexport)
# else
#  define FM_API __declspec(dllimport)
# endif
#else
# define FM_API __attribute__((visibility("default")))
#endif
#ifdef __cplusplus
extern "C" {
#endif
/* -1: chặn, 0: chỉ quan sát, +1: cho phép đúng một thao tác.
   mode 0 = quan sát, mode 1 = thao tác. Các điều kiện đều là 0/1. */
FM_API int32_t fm_gate(int32_t mode, int32_t ready, int32_t fresh, int32_t consent, int32_t stop);
FM_API uint32_t fm_cdc_interface(void);
FM_API uint64_t fm_cdc_capabilities(void);
FM_API int32_t fm_selftest(void);
#ifdef __cplusplus
}
#endif
