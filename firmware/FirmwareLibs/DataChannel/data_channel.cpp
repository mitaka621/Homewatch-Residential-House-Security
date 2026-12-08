#include "data_channel.h"
#include "config.h"
#include "ml_kem.h"
#include <memory>
#include <new>
#include <WiFi.h>
#include <esp_system.h>
#include <esp_random.h>
#include <mbedtls/base64.h>
#include <mbedtls/ctr_drbg.h>
#include <mbedtls/ecdh.h>
#include <mbedtls/ecdsa.h>
#include <mbedtls/ecp.h>
#include <mbedtls/entropy.h>
#include <mbedtls/error.h>
#include <mbedtls/gcm.h>
#include <mbedtls/md.h>
#include <mbedtls/pk.h>
#include <mbedtls/sha256.h>
#include <aes/esp_aes_gcm.h>
#include <freertos/FreeRTOS.h>
#include <freertos/task.h>
#include <freertos/queue.h>
#include <freertos/semphr.h>

namespace data_channel
{
  static constexpr size_t DEVICE_ID_LEN = 16;
  static constexpr size_t NONCE_LEN = 32;
  static constexpr size_t EPHEMERAL_PUB_LEN = 65;
  static constexpr size_t SIGNATURE_LEN = 64;
  static constexpr size_t IV_BASE_LEN = 4;
  static constexpr size_t SESSION_ID_LEN = 16;
  static constexpr size_t GCM_TAG_LEN = 16;
  static constexpr size_t GCM_IV_LEN = 12;
  static constexpr size_t SEQ_LEN = 8;
  static constexpr size_t ENC_POOL_SIZE = 2;
  static constexpr size_t RX_QUEUE_DEPTH = 2;
  static constexpr size_t ECDH_SECRET_LEN = 32;
  static constexpr size_t HYBRID_SECRET_LEN = ECDH_SECRET_LEN + ml_kem::SHARED_SECRET_LEN;
  static constexpr size_t SERVER_HELLO_LEN = NONCE_LEN + EPHEMERAL_PUB_LEN + ml_kem::ENCAPSULATION_KEY_LEN + SIGNATURE_LEN;
  static constexpr size_t DEVICE_HELLO_LEN = NONCE_LEN + EPHEMERAL_PUB_LEN + ml_kem::CIPHERTEXT_LEN + SIGNATURE_LEN;

  struct SessionState
  {
    WiFiClient client;
    uint8_t deviceIdRaw[DEVICE_ID_LEN];
    uint8_t sessionKey[32];
    uint8_t ivBase[IV_BASE_LEN];
    uint8_t dnIvBase[IV_BASE_LEN];
    uint8_t sessionId[SESSION_ID_LEN];
    uint64_t seq;
    unsigned long startedAtMs;
    esp_gcm_context gcm;
    bool active;
  };

  struct OutgoingMessage
  {
    uint8_t *buf;
    size_t poolIdx;
    size_t cipherLen;
    uint64_t seq;
    uint8_t tag[GCM_TAG_LEN];
  };

  struct ReceivedMessage
  {
    uint16_t len;
    uint8_t data[DATA_CHANNEL_MAX_MESSAGE_SIZE];
  };

  static SessionState _state = {};
  static bool _gcmReady = false;

  static uint8_t *_encPool[ENC_POOL_SIZE] = {nullptr, nullptr};
  static QueueHandle_t _freeSlots = nullptr;
  static QueueHandle_t _readyMessages = nullptr;
  static TaskHandle_t _senderTask = nullptr;
  static SemaphoreHandle_t _senderExitedSem = nullptr;
  static volatile bool _senderOk = true;
  static volatile bool _senderShouldExit = false;
  static volatile uint32_t _lastSendUs = 0;

  static esp_gcm_context _dnGcm;
  static bool _dnGcmReady = false;
  static volatile uint64_t _dnSeq = 0;
  static TaskHandle_t _receiverTask = nullptr;
  static SemaphoreHandle_t _receiverExitedSem = nullptr;
  static volatile bool _receiverShouldExit = false;
  static MessageHandler _messageHandler = nullptr;
  static QueueHandle_t _receivedMessages = nullptr;

  static uint8_t hexValue(char c)
  {
    if (c >= '0' && c <= '9') return c - '0';
    if (c >= 'a' && c <= 'f') return 10 + (c - 'a');
    if (c >= 'A' && c <= 'F') return 10 + (c - 'A');
    return 0xFF;
  }

  static bool deviceIdToRawBytes(const String &dashed, uint8_t out[DEVICE_ID_LEN])
  {
    size_t idx = 0;
    size_t i = 0;
    while (i < dashed.length() && idx < DEVICE_ID_LEN)
    {
      char c = dashed[i];
      if (c == '-')
      {
        i++;
        continue;
      }
      if (i + 1 >= dashed.length()) return false;
      uint8_t hi = hexValue(c);
      uint8_t lo = hexValue(dashed[i + 1]);
      if (hi == 0xFF || lo == 0xFF) return false;
      out[idx++] = (uint8_t)((hi << 4) | lo);
      i += 2;
    }
    return idx == DEVICE_ID_LEN;
  }

  static bool base64Decode(const String &b64, uint8_t *out, size_t outCap, size_t &outLen)
  {
    int ret = mbedtls_base64_decode(out, outCap, &outLen,
                                    (const unsigned char *)b64.c_str(), b64.length());
    return ret == 0;
  }

  static bool readExact(WiFiClient &client, uint8_t *buf, size_t len, unsigned long timeoutMs)
  {
    size_t got = 0;
    unsigned long start = millis();
    while (got < len)
    {
      if (!client.connected()) return false;
      int avail = client.available();
      if (avail <= 0)
      {
        if (millis() - start > timeoutMs) return false;
        delay(1);
        continue;
      }
      int chunk = client.read(buf + got, len - got);
      if (chunk <= 0)
      {
        if (millis() - start > timeoutMs) return false;
        delay(1);
        continue;
      }
      got += (size_t)chunk;
    }
    return true;
  }

  static bool writeAll(WiFiClient &client, const uint8_t *buf, size_t len)
  {
    size_t sent = 0;
    while (sent < len)
    {
      int n = client.write(buf + sent, len - sent);
      if (n <= 0) return false;
      sent += (size_t)n;
    }
    return true;
  }

  static void writeBE16(uint8_t *out, uint16_t v)
  {
    out[0] = (uint8_t)(v >> 8);
    out[1] = (uint8_t)v;
  }

  static void writeBE32(uint8_t *out, uint32_t v)
  {
    out[0] = (uint8_t)(v >> 24);
    out[1] = (uint8_t)(v >> 16);
    out[2] = (uint8_t)(v >> 8);
    out[3] = (uint8_t)v;
  }

  static void writeBE64(uint8_t *out, uint64_t v)
  {
    out[0] = (uint8_t)(v >> 56);
    out[1] = (uint8_t)(v >> 48);
    out[2] = (uint8_t)(v >> 40);
    out[3] = (uint8_t)(v >> 32);
    out[4] = (uint8_t)(v >> 24);
    out[5] = (uint8_t)(v >> 16);
    out[6] = (uint8_t)(v >> 8);
    out[7] = (uint8_t)v;
  }

  static int hmacSha256(const uint8_t *key, size_t keyLen,
                        const uint8_t *data, size_t dataLen,
                        uint8_t out[32])
  {
    const mbedtls_md_info_t *md = mbedtls_md_info_from_type(MBEDTLS_MD_SHA256);
    if (md == nullptr) return -1;
    return mbedtls_md_hmac(md, key, keyLen, data, dataLen, out);
  }

  static int hkdfSha256(const uint8_t *salt, size_t saltLen,
                        const uint8_t *ikm, size_t ikmLen,
                        const uint8_t *info, size_t infoLen,
                        uint8_t *okm, size_t okmLen)
  {
    uint8_t prk[32];
    if (hmacSha256(salt, saltLen, ikm, ikmLen, prk) != 0) return -1;

    if (okmLen > 255 * 32) return -1;

    const mbedtls_md_info_t *md = mbedtls_md_info_from_type(MBEDTLS_MD_SHA256);
    mbedtls_md_context_t ctx;
    mbedtls_md_init(&ctx);
    if (mbedtls_md_setup(&ctx, md, 1) != 0)
    {
      mbedtls_md_free(&ctx);
      return -1;
    }

    uint8_t t[32];
    size_t tLen = 0;
    size_t produced = 0;
    uint8_t counter = 1;

    while (produced < okmLen)
    {
      if (mbedtls_md_hmac_starts(&ctx, prk, 32) != 0) { mbedtls_md_free(&ctx); return -1; }
      if (tLen > 0)
      {
        if (mbedtls_md_hmac_update(&ctx, t, tLen) != 0) { mbedtls_md_free(&ctx); return -1; }
      }
      if (infoLen > 0)
      {
        if (mbedtls_md_hmac_update(&ctx, info, infoLen) != 0) { mbedtls_md_free(&ctx); return -1; }
      }
      if (mbedtls_md_hmac_update(&ctx, &counter, 1) != 0) { mbedtls_md_free(&ctx); return -1; }
      if (mbedtls_md_hmac_finish(&ctx, t) != 0) { mbedtls_md_free(&ctx); return -1; }
      tLen = 32;
      size_t copy = (okmLen - produced) < 32 ? (okmLen - produced) : 32;
      memcpy(okm + produced, t, copy);
      produced += copy;
      counter++;
    }

    mbedtls_md_free(&ctx);
    memset(prk, 0, sizeof(prk));
    memset(t, 0, sizeof(t));
    return 0;
  }

  static void senderTaskFn(void *)
  {
    while (!_senderShouldExit)
    {
      OutgoingMessage f;
      if (xQueueReceive(_readyMessages, &f, portMAX_DELAY) != pdTRUE) continue;

      if (_senderShouldExit) break;
      if (f.poolIdx == SIZE_MAX) break;

      uint8_t header[4 + SEQ_LEN + GCM_TAG_LEN];
      uint32_t totalLen = (uint32_t)(SEQ_LEN + GCM_TAG_LEN + f.cipherLen);
      writeBE32(header, totalLen);
      writeBE64(header + 4, f.seq);
      memcpy(header + 4 + SEQ_LEN, f.tag, GCM_TAG_LEN);

      unsigned long t0 = micros();
      bool ok = writeAll(_state.client, header, sizeof(header))
             && writeAll(_state.client, f.buf, f.cipherLen);
      _lastSendUs = (uint32_t)(micros() - t0);

      if (!ok)
      {
        _senderOk = false;
      }

      if (_freeSlots != nullptr)
      {
        xQueueSend(_freeSlots, &f.poolIdx, 0);
      }
    }

    if (_state.client.connected())
    {
      _state.client.stop();
    }

    if (_senderExitedSem != nullptr)
    {
      xSemaphoreGive(_senderExitedSem);
    }

    vTaskDelete(nullptr);
  }

  static bool readExactRx(uint8_t *buf, size_t len)
  {
    size_t got = 0;
    while (got < len)
    {
      if (_receiverShouldExit) return false;
      if (!_state.client.connected()) return false;
      int avail = _state.client.available();
      if (avail <= 0)
      {
        delay(2);
        continue;
      }
      int chunk = _state.client.read(buf + got, len - got);
      if (chunk <= 0)
      {
        delay(2);
        continue;
      }
      got += (size_t)chunk;
    }
    return true;
  }

  static void deliverMessage(const uint8_t *data, size_t len)
  {
    if (_messageHandler != nullptr)
    {
      _messageHandler(data, len);
      return;
    }

    if (_receivedMessages == nullptr || len > DATA_CHANNEL_MAX_MESSAGE_SIZE) return;

    ReceivedMessage message;
    message.len = (uint16_t)len;
    memcpy(message.data, data, len);

    if (xQueueSend(_receivedMessages, &message, 0) != pdTRUE)
    {
      ReceivedMessage dropped;
      xQueueReceive(_receivedMessages, &dropped, 0);
      xQueueSend(_receivedMessages, &message, 0);
      DEBUG_PRINT("data_channel: receive queue full, dropped oldest message");
    }
  }

  static void receiverTaskFn(void *)
  {
    const size_t rxHeaderLen = 4 + SEQ_LEN + GCM_TAG_LEN;
    uint8_t header[4 + SEQ_LEN + GCM_TAG_LEN];
    uint8_t cipher[DATA_CHANNEL_MAX_MESSAGE_SIZE];
    uint8_t plain[DATA_CHANNEL_MAX_MESSAGE_SIZE];

    while (!_receiverShouldExit)
    {
      if (!readExactRx(header, rxHeaderLen)) break;

      uint32_t totalLen = ((uint32_t)header[0] << 24) | ((uint32_t)header[1] << 16) |
                          ((uint32_t)header[2] << 8) | (uint32_t)header[3];

      uint64_t seq = 0;
      for (int i = 0; i < (int)SEQ_LEN; ++i)
      {
        seq = (seq << 8) | header[4 + i];
      }

      const uint8_t *tag = header + 4 + SEQ_LEN;

      if (totalLen < (uint32_t)(SEQ_LEN + GCM_TAG_LEN + 1))
      {
        DEBUG_PRINT("data_channel: downstream message too small");
        break;
      }

      size_t cipherLen = (size_t)(totalLen - SEQ_LEN - GCM_TAG_LEN);
      if (cipherLen > sizeof(cipher))
      {
        DEBUG_PRINT("data_channel: downstream message too large");
        break;
      }

      if (!readExactRx(cipher, cipherLen)) break;

      if (seq == 0 || seq <= _dnSeq)
      {
        DEBUG_PRINT("data_channel: downstream replay/out-of-order, dropping");
        continue;
      }

      uint8_t iv[GCM_IV_LEN];
      memcpy(iv, _state.dnIvBase, IV_BASE_LEN);
      writeBE64(iv + IV_BASE_LEN, seq);

      uint8_t aad[SESSION_ID_LEN + DEVICE_ID_LEN + SEQ_LEN];
      memcpy(aad, _state.sessionId, SESSION_ID_LEN);
      memcpy(aad + SESSION_ID_LEN, _state.deviceIdRaw, DEVICE_ID_LEN);
      writeBE64(aad + SESSION_ID_LEN + DEVICE_ID_LEN, seq);

      int ret = esp_aes_gcm_auth_decrypt(&_dnGcm, cipherLen,
                                         iv, GCM_IV_LEN,
                                         aad, sizeof(aad),
                                         tag, GCM_TAG_LEN,
                                         cipher, plain);
      if (ret != 0)
      {
        DEBUG_PRINT("data_channel: downstream auth failed, dropping");
        continue;
      }

      _dnSeq = seq;

      deliverMessage(plain, cipherLen);
    }

    if (_receiverExitedSem != nullptr)
    {
      xSemaphoreGive(_receiverExitedSem);
    }

    vTaskDelete(nullptr);
  }

  static bool initSenderResources()
  {
    for (size_t i = 0; i < ENC_POOL_SIZE; ++i)
    {
      _encPool[i] = (uint8_t *)heap_caps_malloc(DATA_CHANNEL_BUFFER_SIZE, MALLOC_CAP_SPIRAM);
      if (_encPool[i] == nullptr)
      {
        _encPool[i] = (uint8_t *)heap_caps_malloc(DATA_CHANNEL_BUFFER_SIZE, MALLOC_CAP_DEFAULT);
      }
      if (_encPool[i] == nullptr)
      {
        DEBUG_PRINT("data_channel: failed to allocate cipher pool slot");
        return false;
      }
    }

    _freeSlots = xQueueCreate(ENC_POOL_SIZE, sizeof(size_t));
    _readyMessages = xQueueCreate(ENC_POOL_SIZE + 1, sizeof(OutgoingMessage));
    _senderExitedSem = xSemaphoreCreateBinary();
    if (_freeSlots == nullptr || _readyMessages == nullptr || _senderExitedSem == nullptr) return false;

    for (size_t i = 0; i < ENC_POOL_SIZE; ++i)
    {
      xQueueSend(_freeSlots, &i, 0);
    }

    _senderOk = true;
    _senderShouldExit = false;
    _lastSendUs = 0;

    BaseType_t taskRes = xTaskCreatePinnedToCore(
        senderTaskFn, "channel-sender", 4096, nullptr, 5, &_senderTask, 0);
    if (taskRes != pdPASS) return false;

    _receiverShouldExit = false;
    _receiverExitedSem = xSemaphoreCreateBinary();
    if (_receiverExitedSem == nullptr) return false;

    if (_receivedMessages == nullptr)
    {
      _receivedMessages = xQueueCreate(RX_QUEUE_DEPTH, sizeof(ReceivedMessage));
      if (_receivedMessages == nullptr) return false;
    }

    BaseType_t rxRes = xTaskCreatePinnedToCore(
        receiverTaskFn, "channel-receiver", 4096, nullptr, 5, &_receiverTask, 0);
    return rxRes == pdPASS;
  }

  static void teardownSenderResources()
  {
    if (_receiverTask != nullptr)
    {
      _receiverShouldExit = true;

      if (_receiverExitedSem != nullptr)
      {
        xSemaphoreTake(_receiverExitedSem, pdMS_TO_TICKS(2000));
      }

      _receiverTask = nullptr;
    }

    if (_receiverExitedSem != nullptr)
    {
      vSemaphoreDelete(_receiverExitedSem);
      _receiverExitedSem = nullptr;
    }

    if (_receivedMessages != nullptr)
    {
      vQueueDelete(_receivedMessages);
      _receivedMessages = nullptr;
    }

    if (_senderTask != nullptr)
    {
      _senderShouldExit = true;

      if (_readyMessages != nullptr)
      {
        OutgoingMessage sentinel = {};
        sentinel.poolIdx = SIZE_MAX;
        xQueueSend(_readyMessages, &sentinel, 0);
      }

      if (_senderExitedSem != nullptr)
      {
        xSemaphoreTake(_senderExitedSem, pdMS_TO_TICKS(2000));
      }

      _senderTask = nullptr;
    }

    if (_senderExitedSem != nullptr)
    {
      vSemaphoreDelete(_senderExitedSem);
      _senderExitedSem = nullptr;
    }

    if (_readyMessages != nullptr)
    {
      vQueueDelete(_readyMessages);
      _readyMessages = nullptr;
    }
    if (_freeSlots != nullptr)
    {
      vQueueDelete(_freeSlots);
      _freeSlots = nullptr;
    }
    for (size_t i = 0; i < ENC_POOL_SIZE; ++i)
    {
      if (_encPool[i] != nullptr)
      {
        heap_caps_free(_encPool[i]);
        _encPool[i] = nullptr;
      }
    }
  }

  static void resetState()
  {
    bool senderWasRunning = (_senderTask != nullptr);

    teardownSenderResources();

    if (!senderWasRunning && _state.client.connected())
    {
      _state.client.stop();
    }

    if (_gcmReady)
    {
      esp_aes_gcm_free(&_state.gcm);
      _gcmReady = false;
    }
    if (_dnGcmReady)
    {
      esp_aes_gcm_free(&_dnGcm);
      _dnGcmReady = false;
    }
    memset(_state.sessionKey, 0, sizeof(_state.sessionKey));
    memset(_state.ivBase, 0, sizeof(_state.ivBase));
    memset(_state.dnIvBase, 0, sizeof(_state.dnIvBase));
    memset(_state.sessionId, 0, sizeof(_state.sessionId));
    _state.seq = 0;
    _state.active = false;
    _senderOk = true;
    _senderShouldExit = false;
    _lastSendUs = 0;
    _dnSeq = 0;
    _receiverShouldExit = false;
  }

  static bool performHandshake(const DeviceCredentials &creds)
  {
    if (!deviceIdToRawBytes(creds.deviceId, _state.deviceIdRaw))
    {
      DEBUG_PRINT("data_channel: deviceId parse failed");
      return false;
    }

    if (!writeAll(_state.client, _state.deviceIdRaw, DEVICE_ID_LEN))
    {
      DEBUG_PRINT("data_channel: failed to send deviceId");
      return false;
    }

    std::unique_ptr<uint8_t[]> serverHello(new (std::nothrow) uint8_t[SERVER_HELLO_LEN]);
    std::unique_ptr<uint8_t[]> deviceHello(new (std::nothrow) uint8_t[DEVICE_HELLO_LEN]);
    if (!serverHello || !deviceHello)
    {
      DEBUG_PRINT("data_channel: failed to allocate handshake buffers");
      return false;
    }

    if (!readExact(_state.client, serverHello.get(), SERVER_HELLO_LEN, DATA_CHANNEL_HANDSHAKE_TIMEOUT_MS))
    {
      DEBUG_PRINT("data_channel: failed to read server hello");
      return false;
    }

    const uint8_t *nonceServer = serverHello.get();
    const uint8_t *ephemeralServerPub = nonceServer + NONCE_LEN;
    const uint8_t *mlKemEncapsulationKey = ephemeralServerPub + EPHEMERAL_PUB_LEN;
    const uint8_t *serverSignature = mlKemEncapsulationKey + ml_kem::ENCAPSULATION_KEY_LEN;

    uint8_t *nonceDevice = deviceHello.get();
    uint8_t *ephemeralDevicePubBytes = nonceDevice + NONCE_LEN;
    uint8_t *mlKemCiphertext = ephemeralDevicePubBytes + EPHEMERAL_PUB_LEN;
    uint8_t *deviceSignature = mlKemCiphertext + ml_kem::CIPHERTEXT_LEN;

    if (ephemeralServerPub[0] != 0x04)
    {
      DEBUG_PRINT("data_channel: server ephemeral pub format byte invalid");
      return false;
    }

    uint8_t serverSignatureHash[32];
    {
      const char domain[] = DATA_CHANNEL_DOMAIN_TAG;
      const size_t domainLen = sizeof(domain);
      mbedtls_sha256_context sha;
      mbedtls_sha256_init(&sha);
      mbedtls_sha256_starts(&sha, 0);
      mbedtls_sha256_update(&sha, (const unsigned char *)domain, domainLen);
      mbedtls_sha256_update(&sha, _state.deviceIdRaw, DEVICE_ID_LEN);
      mbedtls_sha256_update(&sha, nonceServer, NONCE_LEN);
      mbedtls_sha256_update(&sha, ephemeralServerPub, EPHEMERAL_PUB_LEN);
      mbedtls_sha256_update(&sha, mlKemEncapsulationKey, ml_kem::ENCAPSULATION_KEY_LEN);
      mbedtls_sha256_finish(&sha, serverSignatureHash);
      mbedtls_sha256_free(&sha);
    }

    bool serverSignatureOk = false;
    {
      size_t spkiCap = creds.serverIdentityPubKey.length();
      uint8_t *spkiDer = (uint8_t *)malloc(spkiCap);
      if (spkiDer == nullptr) return false;
      size_t spkiLen = 0;
      if (!base64Decode(creds.serverIdentityPubKey, spkiDer, spkiCap, spkiLen))
      {
        DEBUG_PRINT("data_channel: server identity pub key base64 decode failed");
        free(spkiDer);
        return false;
      }

      mbedtls_pk_context serverPk;
      mbedtls_pk_init(&serverPk);
      int ret = mbedtls_pk_parse_public_key(&serverPk, spkiDer, spkiLen);
      free(spkiDer);
      if (ret != 0)
      {
        DEBUG_PRINT(String("data_channel: parse server pub key failed: ") + ret);
        mbedtls_pk_free(&serverPk);
        return false;
      }

      mbedtls_ecp_keypair *serverKp = mbedtls_pk_ec(serverPk);

      mbedtls_mpi r, s;
      mbedtls_mpi_init(&r);
      mbedtls_mpi_init(&s);
      mbedtls_mpi_read_binary(&r, serverSignature, 32);
      mbedtls_mpi_read_binary(&s, serverSignature + 32, 32);

      ret = mbedtls_ecdsa_verify(&serverKp->grp,
                                 serverSignatureHash, sizeof(serverSignatureHash),
                                 &serverKp->Q,
                                 &r, &s);

      mbedtls_mpi_free(&r);
      mbedtls_mpi_free(&s);
      mbedtls_pk_free(&serverPk);

      if (ret != 0)
      {
        DEBUG_PRINT(String("data_channel: server signature INVALID: ") + ret);
        return false;
      }
      serverSignatureOk = true;
    }
    if (!serverSignatureOk) return false;

    mbedtls_entropy_context entropy;
    mbedtls_ctr_drbg_context ctrDrbg;
    mbedtls_entropy_init(&entropy);
    mbedtls_ctr_drbg_init(&ctrDrbg);

    const char pers[] = "campr-stream";
    if (mbedtls_ctr_drbg_seed(&ctrDrbg, mbedtls_entropy_func, &entropy,
                              (const unsigned char *)pers, sizeof(pers) - 1) != 0)
    {
      DEBUG_PRINT("data_channel: drbg seed failed");
      mbedtls_ctr_drbg_free(&ctrDrbg);
      mbedtls_entropy_free(&entropy);
      return false;
    }

    mbedtls_ecp_group grp;
    mbedtls_mpi ephemeralDevicePriv;
    mbedtls_ecp_point ephemeralDevicePub;
    mbedtls_ecp_point peerEphemeralServerPub;
    mbedtls_mpi sharedSecretMpi;
    mbedtls_ecp_group_init(&grp);
    mbedtls_mpi_init(&ephemeralDevicePriv);
    mbedtls_ecp_point_init(&ephemeralDevicePub);
    mbedtls_ecp_point_init(&peerEphemeralServerPub);
    mbedtls_mpi_init(&sharedSecretMpi);

    bool ecdhOk = false;
    uint8_t hybridSecret[HYBRID_SECRET_LEN];

    do
    {
      if (mbedtls_ecp_group_load(&grp, MBEDTLS_ECP_DP_SECP256R1) != 0) break;

      if (mbedtls_ecp_gen_keypair(&grp, &ephemeralDevicePriv, &ephemeralDevicePub,
                                  mbedtls_ctr_drbg_random, &ctrDrbg) != 0) break;

      size_t outLen = 0;
      if (mbedtls_ecp_point_write_binary(&grp, &ephemeralDevicePub,
                                         MBEDTLS_ECP_PF_UNCOMPRESSED,
                                         &outLen, ephemeralDevicePubBytes, EPHEMERAL_PUB_LEN) != 0) break;
      if (outLen != EPHEMERAL_PUB_LEN) break;

      if (mbedtls_ecp_point_read_binary(&grp, &peerEphemeralServerPub, ephemeralServerPub, EPHEMERAL_PUB_LEN) != 0) break;
      if (mbedtls_ecp_check_pubkey(&grp, &peerEphemeralServerPub) != 0) break;

      if (mbedtls_ecdh_compute_shared(&grp, &sharedSecretMpi, &peerEphemeralServerPub, &ephemeralDevicePriv,
                                      mbedtls_ctr_drbg_random, &ctrDrbg) != 0) break;

      if (mbedtls_mpi_write_binary(&sharedSecretMpi, hybridSecret, ECDH_SECRET_LEN) != 0) break;

      ecdhOk = true;
    } while (false);

    mbedtls_ecp_group_free(&grp);
    mbedtls_mpi_free(&ephemeralDevicePriv);
    mbedtls_ecp_point_free(&ephemeralDevicePub);
    mbedtls_ecp_point_free(&peerEphemeralServerPub);
    mbedtls_mpi_free(&sharedSecretMpi);

    if (!ecdhOk)
    {
      DEBUG_PRINT("data_channel: ECDH failed");
      mbedtls_ctr_drbg_free(&ctrDrbg);
      mbedtls_entropy_free(&entropy);
      return false;
    }

    if (!ml_kem::Encapsulate(mlKemEncapsulationKey, mlKemCiphertext, hybridSecret + ECDH_SECRET_LEN))
    {
      DEBUG_PRINT("data_channel: ML-KEM encapsulation failed");
      mbedtls_ctr_drbg_free(&ctrDrbg);
      mbedtls_entropy_free(&entropy);
      memset(hybridSecret, 0, sizeof(hybridSecret));
      return false;
    }

    esp_fill_random(nonceDevice, NONCE_LEN);

    uint8_t deviceSignatureHash[32];
    {
      const char domain[] = DATA_CHANNEL_DOMAIN_TAG;
      const size_t domainLen = sizeof(domain);
      mbedtls_sha256_context sha;
      mbedtls_sha256_init(&sha);
      mbedtls_sha256_starts(&sha, 0);
      mbedtls_sha256_update(&sha, (const unsigned char *)domain, domainLen);
      mbedtls_sha256_update(&sha, _state.deviceIdRaw, DEVICE_ID_LEN);
      mbedtls_sha256_update(&sha, nonceServer, NONCE_LEN);
      mbedtls_sha256_update(&sha, nonceDevice, NONCE_LEN);
      mbedtls_sha256_update(&sha, ephemeralServerPub, EPHEMERAL_PUB_LEN);
      mbedtls_sha256_update(&sha, mlKemEncapsulationKey, ml_kem::ENCAPSULATION_KEY_LEN);
      mbedtls_sha256_update(&sha, ephemeralDevicePubBytes, EPHEMERAL_PUB_LEN);
      mbedtls_sha256_update(&sha, mlKemCiphertext, ml_kem::CIPHERTEXT_LEN);
      mbedtls_sha256_finish(&sha, deviceSignatureHash);
      mbedtls_sha256_free(&sha);
    }

    bool signOk = false;
    {
      size_t derCap = creds.privateKey.length();
      uint8_t *derBuf = (uint8_t *)malloc(derCap);
      if (derBuf == nullptr)
      {
        mbedtls_ctr_drbg_free(&ctrDrbg);
        mbedtls_entropy_free(&entropy);
        memset(hybridSecret, 0, sizeof(hybridSecret));
        return false;
      }
      size_t derLen = 0;
      if (!base64Decode(creds.privateKey, derBuf, derCap, derLen))
      {
        DEBUG_PRINT("data_channel: device private key base64 decode failed");
        free(derBuf);
        mbedtls_ctr_drbg_free(&ctrDrbg);
        mbedtls_entropy_free(&entropy);
        memset(hybridSecret, 0, sizeof(hybridSecret));
        return false;
      }

      mbedtls_pk_context devicePk;
      mbedtls_pk_init(&devicePk);
      int ret = mbedtls_pk_parse_key(&devicePk, derBuf, derLen, nullptr, 0);
      free(derBuf);
      if (ret != 0)
      {
        DEBUG_PRINT(String("data_channel: device private key parse failed: ") + ret);
        mbedtls_pk_free(&devicePk);
        mbedtls_ctr_drbg_free(&ctrDrbg);
        mbedtls_entropy_free(&entropy);
        memset(hybridSecret, 0, sizeof(hybridSecret));
        return false;
      }

      mbedtls_ecp_keypair *kp = mbedtls_pk_ec(devicePk);
      mbedtls_mpi r, s;
      mbedtls_mpi_init(&r);
      mbedtls_mpi_init(&s);
      ret = mbedtls_ecdsa_sign(&kp->grp, &r, &s,
                               &kp->d,
                               deviceSignatureHash, sizeof(deviceSignatureHash),
                               mbedtls_ctr_drbg_random, &ctrDrbg);
      if (ret == 0)
      {
        if (mbedtls_mpi_write_binary(&r, deviceSignature, 32) == 0 &&
            mbedtls_mpi_write_binary(&s, deviceSignature + 32, 32) == 0)
        {
          signOk = true;
        }
      }
      mbedtls_mpi_free(&r);
      mbedtls_mpi_free(&s);
      mbedtls_pk_free(&devicePk);
    }

    mbedtls_ctr_drbg_free(&ctrDrbg);
    mbedtls_entropy_free(&entropy);

    if (!signOk)
    {
      DEBUG_PRINT("data_channel: device sign failed");
      memset(hybridSecret, 0, sizeof(hybridSecret));
      return false;
    }

    if (!writeAll(_state.client, deviceHello.get(), DEVICE_HELLO_LEN))
    {
      DEBUG_PRINT("data_channel: failed to send device hello");
      memset(hybridSecret, 0, sizeof(hybridSecret));
      return false;
    }

    uint8_t hkdfSalt[NONCE_LEN * 2];
    memcpy(hkdfSalt, nonceServer, NONCE_LEN);
    memcpy(hkdfSalt + NONCE_LEN, nonceDevice, NONCE_LEN);

    const size_t derivedKeyMaterialLen = 32 + IV_BASE_LEN + SESSION_ID_LEN + 32 + IV_BASE_LEN;
    uint8_t derivedKeyMaterial[derivedKeyMaterialLen];
    constexpr size_t infoLabelLen = sizeof(DATA_CHANNEL_HKDF_INFO) - 1;
    uint8_t hkdfInfo[infoLabelLen + sizeof(deviceSignatureHash)];
    memcpy(hkdfInfo, DATA_CHANNEL_HKDF_INFO, infoLabelLen);
    memcpy(hkdfInfo + infoLabelLen, deviceSignatureHash, sizeof(deviceSignatureHash));
    int hkdfRet = hkdfSha256(hkdfSalt, sizeof(hkdfSalt),
                              hybridSecret, sizeof(hybridSecret),
                              hkdfInfo, sizeof(hkdfInfo),
                              derivedKeyMaterial, derivedKeyMaterialLen);
    memset(hybridSecret, 0, sizeof(hybridSecret));
    if (hkdfRet != 0)
    {
      DEBUG_PRINT(String("data_channel: HKDF failed: ") + hkdfRet);
      memset(derivedKeyMaterial, 0, sizeof(derivedKeyMaterial));
      return false;
    }

    memcpy(_state.sessionKey, derivedKeyMaterial, 32);
    memcpy(_state.ivBase, derivedKeyMaterial + 32, IV_BASE_LEN);
    memcpy(_state.sessionId, derivedKeyMaterial + 32 + IV_BASE_LEN, SESSION_ID_LEN);

    uint8_t downstreamKey[32];
    memcpy(downstreamKey, derivedKeyMaterial + 32 + IV_BASE_LEN + SESSION_ID_LEN, 32);
    memcpy(_state.dnIvBase, derivedKeyMaterial + 32 + IV_BASE_LEN + SESSION_ID_LEN + 32, IV_BASE_LEN);
    memset(derivedKeyMaterial, 0, sizeof(derivedKeyMaterial));

    esp_aes_gcm_init(&_state.gcm);
    if (esp_aes_gcm_setkey(&_state.gcm, MBEDTLS_CIPHER_ID_AES, _state.sessionKey, 256) != 0)
    {
      DEBUG_PRINT("data_channel: gcm_setkey failed");
      esp_aes_gcm_free(&_state.gcm);
      memset(downstreamKey, 0, sizeof(downstreamKey));
      return false;
    }
    _gcmReady = true;

    esp_aes_gcm_init(&_dnGcm);
    if (esp_aes_gcm_setkey(&_dnGcm, MBEDTLS_CIPHER_ID_AES, downstreamKey, 256) != 0)
    {
      DEBUG_PRINT("data_channel: downstream gcm_setkey failed");
      esp_aes_gcm_free(&_dnGcm);
      memset(downstreamKey, 0, sizeof(downstreamKey));
      return false;
    }
    _dnGcmReady = true;
    memset(downstreamKey, 0, sizeof(downstreamKey));

    _state.seq = 0;
    _dnSeq = 0;
    _state.startedAtMs = millis();
    _state.active = true;

    DEBUG_PRINT("data_channel: handshake complete");
    return true;
  }

  bool Begin(const DeviceCredentials &creds, uint16_t serverPort)
  {
    End();

    if (creds.serverIp.length() == 0 || creds.deviceId.length() == 0
        || creds.privateKey.length() == 0 || creds.serverIdentityPubKey.length() == 0)
    {
      DEBUG_PRINT("data_channel: incomplete credentials");
      return false;
    }

    DEBUG_PRINT("data_channel: connecting to " + creds.serverIp + ":" + String(serverPort));
    _state.client.setNoDelay(true);
    if (!_state.client.connect(creds.serverIp.c_str(), serverPort))
    {
      DEBUG_PRINT("data_channel: TCP connect failed");
      return false;
    }
    _state.client.setNoDelay(true);

    if (!performHandshake(creds))
    {
      resetState();
      return false;
    }

    if (!initSenderResources())
    {
      DEBUG_PRINT("data_channel: failed to init sender resources");
      resetState();
      return false;
    }

    return true;
  }

  void SetMessageHandler(MessageHandler handler)
  {
    _messageHandler = handler;
  }

  bool IsActive()
  {
    if (!_state.active) return false;
    if (!_senderOk)
    {
      DEBUG_PRINT("data_channel: sender task reported failure");
      resetState();
      return false;
    }
    if (!_state.client.connected())
    {
      resetState();
      return false;
    }
    if (millis() - _state.startedAtMs > DATA_CHANNEL_MAX_SESSION_DURATION_MS)
    {
      DEBUG_PRINT("data_channel: session expired by time");
      resetState();
      return false;
    }
    if (_state.seq >= DATA_CHANNEL_MAX_SESSION_MESSAGES)
    {
      DEBUG_PRINT("data_channel: session expired by frame count");
      resetState();
      return false;
    }
    return true;
  }

  bool SendSegments(const Segment *segments, size_t segmentCount, SendTiming *timing)
  {
    if (timing != nullptr)
    {
      timing->encryptUs = 0;
      timing->sendUs = 0;
    }

    if (!IsActive()) return false;
    if (segments == nullptr || segmentCount == 0) return false;
    if (_freeSlots == nullptr || _readyMessages == nullptr) return false;

    size_t plainLen = 0;
    for (size_t i = 0; i < segmentCount; ++i)
    {
      if (segments[i].len == 0) continue;
      if (segments[i].data == nullptr) return false;
      plainLen += segments[i].len;
    }
    if (plainLen == 0 || plainLen > DATA_CHANNEL_BUFFER_SIZE) return false;

    size_t slot;
    if (xQueueReceive(_freeSlots, &slot, pdMS_TO_TICKS(DATA_CHANNEL_SEND_TIMEOUT_MS)) != pdTRUE)
    {
      DEBUG_PRINT("data_channel: timed out waiting for free encryption slot");
      return false;
    }

    OutgoingMessage message;
    message.buf = _encPool[slot];
    message.poolIdx = slot;
    message.cipherLen = plainLen;

    size_t offset = 0;
    for (size_t i = 0; i < segmentCount; ++i)
    {
      if (segments[i].len == 0) continue;
      memcpy(message.buf + offset, segments[i].data, segments[i].len);
      offset += segments[i].len;
    }

    _state.seq++;
    message.seq = _state.seq;

    uint8_t iv[GCM_IV_LEN];
    memcpy(iv, _state.ivBase, IV_BASE_LEN);
    writeBE64(iv + IV_BASE_LEN, message.seq);

    uint8_t aad[SESSION_ID_LEN + DEVICE_ID_LEN + SEQ_LEN];
    memcpy(aad, _state.sessionId, SESSION_ID_LEN);
    memcpy(aad + SESSION_ID_LEN, _state.deviceIdRaw, DEVICE_ID_LEN);
    writeBE64(aad + SESSION_ID_LEN + DEVICE_ID_LEN, message.seq);

    unsigned long encryptStartUs = micros();
    int ret = esp_aes_gcm_crypt_and_tag(&_state.gcm, MBEDTLS_GCM_ENCRYPT,
                                        plainLen,
                                        iv, GCM_IV_LEN,
                                        aad, sizeof(aad),
                                        message.buf, message.buf,
                                        GCM_TAG_LEN, message.tag);
    if (timing != nullptr)
    {
      timing->encryptUs = (uint32_t)(micros() - encryptStartUs);
    }
    if (ret != 0)
    {
      xQueueSend(_freeSlots, &slot, 0);
      DEBUG_PRINT(String("data_channel: gcm encrypt failed: ") + ret);
      resetState();
      return false;
    }

    if (xQueueSend(_readyMessages, &message, pdMS_TO_TICKS(DATA_CHANNEL_SEND_TIMEOUT_MS)) != pdTRUE)
    {
      xQueueSend(_freeSlots, &slot, 0);
      DEBUG_PRINT("data_channel: failed to enqueue encrypted message");
      return false;
    }

    if (timing != nullptr)
    {
      timing->sendUs = _lastSendUs;
    }
    return true;
  }

  bool Send(const uint8_t *data, size_t len, SendTiming *timing)
  {
    Segment segment = {data, len};
    return SendSegments(&segment, 1, timing);
  }

  bool Receive(uint8_t *out, size_t outCap, size_t &outLen)
  {
    outLen = 0;

    if (out == nullptr || _receivedMessages == nullptr) return false;

    ReceivedMessage message;
    if (xQueueReceive(_receivedMessages, &message, 0) != pdTRUE) return false;

    if (message.len > outCap)
    {
      DEBUG_PRINT("data_channel: receive buffer too small, dropping message");
      return false;
    }

    memcpy(out, message.data, message.len);
    outLen = message.len;
    return true;
  }

  void End()
  {
    resetState();
  }
}
