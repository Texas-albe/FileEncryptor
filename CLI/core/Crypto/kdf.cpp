#include "kdf.hpp"
#include "config.hpp"
#include <cstdio>
#include <vector>
#include <mutex>
#include <condition_variable>
#include <atomic>
#include <thread>
#include <algorithm>

namespace {

struct KdfSemaphore {
    std::mutex mtx;
    std::condition_variable cv;
    size_t budget=0;      // 没初始化的时候是 0
    size_t used=0;
    bool   inited=false;

    void ensure() {
        std::lock_guard<std::mutex> lk(mtx);
        if(inited) return;
        uint64_t b=global_config().max_memory_bytes;
        budget = b ? (size_t)b : KDF_BUDGET_DEFAULT_BYTES;
        inited=true;
    }
    void acquire(size_t need) {
        std::unique_lock<std::mutex> lk(mtx);
        cv.wait(lk,[&]{ return used==0 || used+need<=budget; });
        used+=need;
    }
    void release(size_t need) {
        {
            std::lock_guard<std::mutex> lk(mtx);
            used = (used>=need) ? used-need : 0;
        }
        cv.notify_all();
    }
    size_t get_budget() {
        std::lock_guard<std::mutex> lk(mtx);
        return budget;
    }
};

KdfSemaphore g_kdf_sem;

}

void kdf_preset_params(int preset, unsigned int& ops, unsigned int& mem_kb) {
    switch(preset) {
        case 0:  ops=3; mem_kb=64*1024;   break;
        case 2:  ops=6; mem_kb=512*1024;  break;
        case 1:
        default: ops=ARGON2_OPS_DEFAULT; mem_kb=ARGON2_MEM_DEFAULT_KB; break;
    }
}

bool derive_key(const unsigned char* password, size_t pwd_len,
    const unsigned char* salt,
    unsigned char* key,
    unsigned int opslimit,
    size_t memlimit,
    size_t key_len) {
    // 参数超界直接拒
    // 这俩数在文件头里, 攻击者说了算, 不卡死就是白送他几 G 内存
    if(opslimit>KDF_OPS_LIMIT_MAX||memlimit>KDF_MEM_LIMIT_MAX_BYTES) {
        fprintf(stderr,
            "Refusing to process file: KDF parameters in the header are out of range "
            "(opslimit=%u > %u or memlimit=%llu > %llu bytes). "
            "The file is corrupt or deliberately crafted.\n",
            opslimit,KDF_OPS_LIMIT_MAX,
            (unsigned long long)memlimit,(unsigned long long)KDF_MEM_LIMIT_MAX_BYTES);
        return false;
    }
    if(opslimit<KDF_OPS_LIMIT_MIN||memlimit<KDF_MEM_LIMIT_MIN_BYTES) {
        fprintf(stderr,
            "Refusing to process file: KDF parameters below the security minimum "
            "(opslimit=%u < %u or memlimit=%llu < %llu bytes). "
            "The file uses dangerously weak key protection.\n",
            opslimit,KDF_OPS_LIMIT_MIN,
            (unsigned long long)memlimit,(unsigned long long)KDF_MEM_LIMIT_MIN_BYTES);
        return false;
    }
    g_kdf_sem.ensure();
    g_kdf_sem.acquire(memlimit);
    int rc=crypto_pwhash(key,key_len,
        reinterpret_cast<const char*>(password),pwd_len,
        salt,
        opslimit,
        memlimit,
        crypto_pwhash_ALG_ARGON2ID13);
    g_kdf_sem.release(memlimit);
    if(rc!=0) {
        fprintf(stderr,"crypto_pwhash failed\n");
        return false;
    }
    return true;
}

int kdf_max_concurrency() {
    g_kdf_sem.ensure();
    size_t budget=g_kdf_sem.get_budget();
    // 粗估: 按 128MB 一份算, 批量线程就按这个数开
    size_t n=budget/(128ULL*1024*1024);
    if(n<1) n=1;
    if(n>64) n=64;
    return (int)n;
}

void derive_progress_auth_key(const unsigned char* master_key,
    unsigned char auth_key[crypto_auth_KEYBYTES]) {
    const char tag[]="FE_progress_auth_v3";
    std::vector<unsigned char> in(tag, tag+sizeof(tag)-1);
    in.insert(in.end(), master_key, master_key+ARGON2_OUTPUT_LEN);
    crypto_generichash(auth_key, crypto_auth_KEYBYTES, in.data(), in.size(), nullptr, 0);
    sodium_memzero(in.data(), in.size());
}

void derive_header_auth_key(const unsigned char* master_key,
    unsigned char auth_key[HEADER_HMAC_SIZE]) {
    const char tag[]="FE_header_auth_v4";
    std::vector<unsigned char> in(tag, tag+sizeof(tag)-1);
    in.insert(in.end(), master_key, master_key+ARGON2_OUTPUT_LEN);
    crypto_generichash(auth_key, HEADER_HMAC_SIZE, in.data(), in.size(), nullptr, 0);
    sodium_memzero(in.data(), in.size());
}

void derive_plain_hash_key(const unsigned char* master_key,
    unsigned char hash_key[HASH_SIZE]) {
    const char tag[]="FE_plaintext_hash_v1";
    std::vector<unsigned char> in(tag, tag+sizeof(tag)-1);
    in.insert(in.end(), master_key, master_key+ARGON2_OUTPUT_LEN);
    crypto_generichash(hash_key, HASH_SIZE, in.data(), in.size(), nullptr, 0);
    sodium_memzero(in.data(), in.size());
}
