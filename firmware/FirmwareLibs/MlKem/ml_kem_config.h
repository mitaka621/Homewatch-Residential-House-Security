#ifndef ML_KEM_CONFIG_H
#define ML_KEM_CONFIG_H

#define MLK_CONFIG_PARAMETER_SET 768
#define MLK_CONFIG_NAMESPACE_PREFIX mlkem
#define MLK_CONFIG_INTERNAL_API_QUALIFIER static
#define MLK_CONFIG_NO_KEYPAIR_API
#define MLK_CONFIG_NO_DECAPS_API
#define MLK_CONFIG_CUSTOM_RANDOMBYTES
#define MLK_CONFIG_CUSTOM_ALLOC_FREE

#if !defined(__ASSEMBLER__)
#include <stddef.h>
#include <stdint.h>
#include <esp_heap_caps.h>
#include <esp_random.h>

static inline int mlk_randombytes(uint8_t *out, size_t outlen)
{
  esp_fill_random(out, outlen);
  return 0;
}

#define MLK_CUSTOM_ALLOC(v, T, N) \
  T *(v) = (T *)heap_caps_aligned_alloc(MLK_DEFAULT_ALIGN, MLK_ALIGN_UP(sizeof(T) * (N)), MALLOC_CAP_8BIT)

#define MLK_CUSTOM_FREE(v, T, N) heap_caps_free(v)
#endif

#endif
