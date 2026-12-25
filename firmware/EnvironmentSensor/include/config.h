#pragma once

#define FIRMWARE_VERSION "1.0.0"

#define I2C_SDA_PIN 8
#define I2C_SCL_PIN 9
// The SEN55 supports standard mode only.
#define I2C_CLOCK_HZ 100000

#define SENSOR_BOOT_MS 100
#define SENSOR_POLL_INTERVAL_MS 1000
#define SENSOR_RESTART_INTERVAL_MS 5000
#define SENSOR_MAX_FAILURES 3
#define SENSOR_READING_MAX_AGE_MS 30000
// The gas index algorithm accepts a saved state only after a short interruption.
#define VOC_STATE_MAX_AGE_MS 600000

// Drives the base of a 2N2222 through 1 kiloohm, high turns the buzzer on.
#define BUZZER_PIN 10

#define RESET_BUTTON_PIN 7
#define RESET_BUTTON_HOLD_MS 5000

// The nitrogen oxide output is not available during the first 11 seconds.
#define FIRST_REPORT_DELAY_MS 15000
// The server raises an alert after 20 reports in a row, so changing this changes the alert delay.
#define REPORT_INTERVAL_MS 15000
#define CONNECT_RETRY_DELAY_MS 30000
#define RECONNECT_DELAY_MS 3000
// A command is followed by an early report, so its result shows up on the server without a long wait.
#define REPORT_AFTER_COMMAND_DELAY_MS 3000

#define NVS_NAMESPACE "settings"

#define WIFI_CONNECT_TIMEOUT_MS 20000

#define PROVISION_AP_SSID_PREFIX "Environment-Setup-"
#define PROVISION_AP_PASSWORD "campsetup1234"
#define PROVISION_AP_CHANNEL 6
#define PROVISION_AP_HIDDEN false
#define PROVISION_AP_MAX_CLIENTS 4
#define PROVISION_HTTP_PORT 80

// must match the server, do not change per device
#define DOMAIN_TAG "campr-provision-v1"
#define DATA_CHANNEL_DOMAIN_TAG "CAMPR-STREAM-V2"
#define DATA_CHANNEL_HKDF_INFO "CAMPR-STREAM-V2-derived"

#define DATA_CHANNEL_BUFFER_SIZE 4096
#define DATA_CHANNEL_HANDSHAKE_TIMEOUT_MS 10000
#define DATA_CHANNEL_SEND_TIMEOUT_MS 5000
#define DATA_CHANNEL_MAX_MESSAGE_SIZE 256

#define DEVICE_COMMAND_VERSION 1
#define ENVIRONMENT_PAYLOAD_VERSION 1

#define ServerHttpsPort 7010
#define ServerTcpPort 7000

#define DEBUG_ON false

// Prints every reading to the serial monitor without pairing or contacting a server. Needs DEBUG_ON.
#define NO_SERVER false

#define DEBUG_PRINT(x)   \
  do                     \
  {                      \
    if (DEBUG_ON)        \
      Serial.println(x); \
  } while (0)
