#include "ml_kem.h"

#define MLK_CONFIG_FILE "ml_kem_config.h"
#include "mlkem-native/mlkem_native.h"

static_assert(ml_kem::ENCAPSULATION_KEY_LEN == MLKEM768_PUBLICKEYBYTES, "ML-KEM-768 encapsulation key size mismatch");
static_assert(ml_kem::CIPHERTEXT_LEN == MLKEM768_CIPHERTEXTBYTES, "ML-KEM-768 ciphertext size mismatch");
static_assert(ml_kem::SHARED_SECRET_LEN == MLKEM_BYTES, "ML-KEM shared secret size mismatch");

namespace ml_kem
{
  bool Encapsulate(const uint8_t encapsulationKey[ENCAPSULATION_KEY_LEN],
                   uint8_t ciphertextOut[CIPHERTEXT_LEN],
                   uint8_t sharedSecretOut[SHARED_SECRET_LEN])
  {
    return mlkem_enc(ciphertextOut, sharedSecretOut, encapsulationKey) == 0;
  }
}
