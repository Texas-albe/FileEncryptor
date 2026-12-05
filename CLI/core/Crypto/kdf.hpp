#pragma once
#include <cstddef>
#include <sodium.h>
#include "ptd_format.hpp"   // HEADER_HMAC_SIZE

inline constexpr size_t ARGON2_OUTPUT_LEN = 32;

// Argon2id 参数
inline constexpr unsigned int ARGON2_OPS_LEGACY    = 3;
inline constexpr unsigned int ARGON2_MEM_LEGACY_KB = (unsigned int)(crypto_pwhash_MEMLIMIT_INTERACTIVE/1024);
inline constexpr unsigned int ARGON2_OPS_DEFAULT   = 4;
inline constexpr unsigned int ARGON2_MEM_DEFAULT_KB = 128*1024;

// 单次上限卡死: 512MiB / 6 轮
inline constexpr unsigned int KDF_OPS_LIMIT_MAX     = 6;
inline constexpr size_t       KDF_MEM_LIMIT_MAX_BYTES = size_t(512)<<20;   // 512 MiB

// 下限: 太弱的密文直接不认
inline constexpr unsigned int KDF_OPS_LIMIT_MIN      = 2;
inline constexpr size_t       KDF_MEM_LIMIT_MIN_BYTES = 8ULL*1024*1024;  // 8 MiB

inline constexpr size_t       KDF_BUDGET_DEFAULT_BYTES = size_t(1)<<30;   // 1 GiB

void kdf_preset_params(int preset, unsigned int& ops, unsigned int& mem_kb);

// 主密钥派生
bool derive_key(const unsigned char* password, size_t pwd_len,
    const unsigned char* salt,
    unsigned char* key,
    unsigned int opslimit,
    size_t memlimit,
    size_t key_len=ARGON2_OUTPUT_LEN);

int kdf_max_concurrency();

void derive_progress_auth_key(const unsigned char* master_key,
    unsigned char auth_key[crypto_auth_KEYBYTES]);

void derive_header_auth_key(const unsigned char* master_key,
    unsigned char auth_key[HEADER_HMAC_SIZE]);

// 明文哈希密钥 (keyed BLAKE2b)
void derive_plain_hash_key(const unsigned char* master_key,
    unsigned char hash_key[HASH_SIZE]);
