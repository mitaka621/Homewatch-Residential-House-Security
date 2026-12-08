#pragma once

#include <stddef.h>
#include <stdint.h>

namespace ml_kem
{
  static constexpr size_t ENCAPSULATION_KEY_LEN = 1184;
  static constexpr size_t CIPHERTEXT_LEN = 1088;
  static constexpr size_t SHARED_SECRET_LEN = 32;

  bool Encapsulate(const uint8_t encapsulationKey[ENCAPSULATION_KEY_LEN],
                   uint8_t ciphertextOut[CIPHERTEXT_LEN],
                   uint8_t sharedSecretOut[SHARED_SECRET_LEN]);
}
