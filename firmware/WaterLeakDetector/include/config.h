#pragma once

#define FIRMWARE_VERSION "1.0.0"

#define BATTERY_ADC_PIN 1
#define BATTERY_DIVIDER_GROUND_PIN 6
#define BATTERY_DIVIDER_RATIO 2.0f
#define BATTERY_CALIBRATION_FACTOR 1.0f
#define BATTERY_SETTLE_MS 3
#define BATTERY_SAMPLE_COUNT 32

// The sense pin sits between a 4.7 megaohm pull-up to the excite pin and the rope,
// which goes back to the return pin. A wet rope pulls the sense pin low, which is
// the deep sleep wake. Both rope leads have a 1 kiloohm series resistor.
#define ROPE_SENSE_PIN 4
#define ROPE_EXCITE_PIN 8
#define ROPE_RETURN_PIN 9
#define ROPE_PULL_UP_OHMS 4700000.0f
#define ROPE_SERIES_OHMS 1000.0f
#define ROPE_EXCITE_MILLIVOLTS 3300.0f

// The time constant measured on the board is about 130 milliseconds, so this is about five of them.
#define ROPE_SETTLE_MS 750
#define ROPE_SAMPLE_COUNT 32
#define ROPE_LOW_RANGE_LIMIT_MILLIVOLTS 900
#define ROPE_OPEN_CIRCUIT_MILLIVOLTS 3050

// While a leak is active the rope is not powered during sleep, so the device checks
// it on a timer instead and reports the leak cleared after several dry checks in a row.
#define LEAK_CHECK_SLEEP_SECONDS 60
#define LEAK_CLEAR_DRY_CHECKS 5

// The 5 volt pin is not dead on battery, it back-feeds to roughly 3 volts, so a
// digital level cannot tell battery from charger. Measure it instead. The divider
// is 10k over 15k, so the ratio back to the pin voltage is 25/15.
#define CHARGE_SENSE_PIN 5
#define CHARGE_SENSE_DIVIDER_RATIO 1.6667f
#define CHARGE_SENSE_THRESHOLD_VOLTS 4.0f
#define CHARGE_SENSE_THRESHOLD_EPSILON_VOLTS 0.005f
#define CHARGE_SENSE_SAMPLE_COUNT 16

#define RESET_BUTTON_PIN 7
#define RESET_BUTTON_HOLD_MS 5000
#define RESET_BUTTON_WINDOW_MS 6000

#define SLEEP_INTERVAL_SECONDS 1800
#define WELFARE_INTERVAL_SECONDS 86400

#define NVS_NAMESPACE "settings"

#define WIFI_CONNECT_TIMEOUT_MS 20000

#define PROVISION_AP_SSID_PREFIX "WaterLeak-Setup-"
#define PROVISION_AP_PASSWORD "campsetup1234"
#define PROVISION_AP_CHANNEL 6
#define PROVISION_AP_HIDDEN false
#define PROVISION_AP_MAX_CLIENTS 4
#define PROVISION_HTTP_PORT 80
#define PREPROVISION_RETRY_DELAY_MS 30000

// must match the server, do not change per device
#define DOMAIN_TAG "campr-provision-v1"
#define DATA_CHANNEL_DOMAIN_TAG "CAMPR-STREAM-V2"
#define DATA_CHANNEL_HKDF_INFO "CAMPR-STREAM-V2-derived"

#define DATA_CHANNEL_BUFFER_SIZE 4096
#define DATA_CHANNEL_HANDSHAKE_TIMEOUT_MS 10000
#define DATA_CHANNEL_SEND_TIMEOUT_MS 5000
#define DATA_CHANNEL_MAX_MESSAGE_SIZE 256

#define DEVICE_COMMAND_VERSION 1
#define DETECTOR_PAYLOAD_VERSION 1
// The device waits for the server to confirm the payload before sleeping, so a
// report is only counted as delivered once it has actually been parsed.
#define ACK_TIMEOUT_MS 5000
#define SEND_RETRY_DELAY_MS 10000
#define MAX_SEND_ATTEMPTS 3

#define ServerHttpsPort 7010
#define ServerTcpPort 7000

// client.write() only reaches the TCP send buffer and stop() does not linger, so
// powering the radio down immediately discards anything still queued. Give the
// stack time to transmit and be acknowledged before tearing Wi-Fi down.
#define NETWORK_SETTLE_MS 500

// Hardware serial hands bytes to a background task rather than the wire, so a
// short wake can reach deep sleep with the last lines still queued. Debug builds
// wait for that task to drain.
#define SERIAL_DRAIN_MS 150

#define DEBUG_ON false

//used for testing to display all of the functionallity in the Serial monitor by skipping preprovision and not sending anything to a server
#define NO_SERVER false

#define DEBUG_PRINT(x)   \
  do                     \
  {                      \
    if (DEBUG_ON)        \
      Serial.println(x); \
  } while (0)
