#include "resume.hpp"

#include <cstdio>
#include <fstream>
#include <vector>
#include <sys/stat.h>

#ifdef _WIN32
#include <io.h>
#include <fcntl.h>
#else
#include <fcntl.h>
#include <unistd.h>
#endif

#include <sodium.h>

#include "FileEncryptor.hpp"    // open_stream / ProgressInfo /
#include "fileio_util.hpp"      // fe_file_size / fe_normalize_path_lexical
#include "ptd_format.hpp"       

static std::string file_content_token(const std::string& path) {
    int64_t sz = fe_file_size(path);
    if (sz < 0) return std::string();
    std::ifstream f;
    if (!open_stream(f, path, std::ios::binary)) return std::string();
    crypto_generichash_state st;
    crypto_generichash_init(&st, nullptr, 0, crypto_generichash_BYTES);
    std::vector<unsigned char> buf(1u << 20);
    for (;;) {
        f.read(reinterpret_cast<char*>(buf.data()), (std::streamsize)buf.size());
        std::streamsize got = f.gcount();
        if (got > 0) crypto_generichash_update(&st, buf.data(), (size_t)got);
        if (got < (std::streamsize)buf.size()) break;
    }
    bool bad = f.bad();
    f.close();
    if (bad) return std::string();
    unsigned char out[crypto_generichash_BYTES];
    crypto_generichash_final(&st, out, sizeof(out));
    char hex[crypto_generichash_BYTES * 2 + 1];
    sodium_bin2hex(hex, sizeof(hex), out, sizeof(out));
    char sizeb[24];
    snprintf(sizeb, sizeof(sizeb), "%llx", (unsigned long long)sz);
    return std::string(hex) + std::string(sizeb);
}

// 输出头尾做锚
static bool compute_output_tag(const std::string& path,
                               const unsigned char* auth_key,
                               unsigned char tag[16],
                               uint64_t* size_out) {
    int64_t sz = fe_file_size(path);
    if (sz < 0) return false;
    // 头尾各抓一段做锚, 续传前先确认输出没被换过
    // 整文件哈希太贵, 大文件只认头尾
    // 十几 G 的文件你哈希一遍试试, 等到天亮
    if (size_out) *size_out = (uint64_t)sz;
    std::ifstream f;
    if (!open_stream(f, path, std::ios::binary)) return false;
    std::vector<unsigned char> buf(1u << 16);
    crypto_generichash_state st;
    crypto_generichash_init(&st, auth_key, crypto_auth_KEYBYTES, 16);
    const size_t head = (size_t)std::min<int64_t>(64, sz);
    f.read(reinterpret_cast<char*>(buf.data()), (std::streamsize)head);
    if (f.gcount() != (std::streamsize)head) return false;
    crypto_generichash_update(&st, buf.data(), head);
    const size_t tail = (size_t)std::min<int64_t>(1u << 16, sz);
    if (tail > head) {
        f.clear();
        f.seekg(-(std::streamoff)tail, std::ios::end);
        f.read(reinterpret_cast<char*>(buf.data()), (std::streamsize)tail);
        if (f.gcount() != (std::streamsize)tail) return false;
        crypto_generichash_update(&st, buf.data(), tail);
    }
    crypto_generichash_final(&st, tag, 16);
    return true;
}

std::string fe_compute_progress_binding(const std::string& in_path) {
    // 使含中文/Emoji 的 UTF-8 路径抛异常（历史缺陷：中文路径加密必崩溃）。
    const std::string norm = fe_normalize_path_lexical(in_path);
    int64_t sz = fe_file_size(in_path);
    int64_t mt = 0;
#ifdef _WIN32
    struct _stat64 st;
    if (_wstat64(utf8_to_wstring(in_path).c_str(), &st) == 0) mt = (int64_t)st.st_mtime;
#else
    struct stat st;
    if (stat(in_path.c_str(), &st) == 0) mt = (int64_t)st.st_mtime;
#endif
    std::string token = file_content_token(in_path);
    // 用 std::string 拼接，避免 snprintf 返回超长时按返回值构造 std::string 的越界读。
    return "|" + norm + "|" + std::to_string(sz) + "|" + std::to_string(mt) + "|" + token;
}

bool fe_is_file_valid(const std::string& path) {
    std::ifstream f;
    if (!open_stream(f, path, std::ios::binary)) return false;
    unsigned char hbuf[HEADER_SIZE_V6];
    f.read(reinterpret_cast<char*>(hbuf), HEADER_SIZE_V6);
    if (f.gcount() < 5) return false;
    unsigned char ver = hbuf[4];
    uint64_t need = header_size_for_version(ver);
    if ((uint64_t)f.gcount() < need) return false;
    return (memcmp(hbuf, MAGIC, 4) == 0 && (ver == 1 || ver == 2 || ver == 3 || ver == 5 || ver == 6 || ver == VERSION));
}

bool fe_is_complete_output(const std::string& out_path, bool encrypt, const std::string& in_path,
                           int64_t in_size_hint, bool* header_ok) {
    if (header_ok) *header_ok = false;
    int64_t cur = fe_file_size(out_path);
    if (cur < 0) return false;
    if (encrypt) {
        int64_t in_sz = in_size_hint;
        if (in_sz < 0) in_sz = fe_file_size(in_path);
        if (in_sz < 0) return false;
        // 读取输出头部的 version / mode 以确定头部大小与 tag 长度
        std::ifstream hf;
        unsigned char ver = 0; CryptoMode m = CryptoMode::XCHACHA20;
        uint32_t cs_stored = CHUNK_SIZE;   // 文件头里
        if (open_stream(hf, out_path, std::ios::binary)) {
            // 一次读到最大头长：既取 version/mode，也据实际读到的字节数判头是否完整
            unsigned char hb[HEADER_SIZE_V6];
            hf.read(reinterpret_cast<char*>(hb), HEADER_SIZE_V6);
            std::streamsize got = hf.gcount();
            if (got >= 6 && memcmp(hb, MAGIC, 4) == 0) {
                ver = hb[4]; m = static_cast<CryptoMode>(hb[5]);
                if (header_ok && (uint64_t)got >= header_size_for_version(ver)
                    && (ver == 1 || ver == 2 || ver == 3 || ver == 5 || ver == 6 || ver == VERSION)) *header_ok = true;
            }
            hf.clear();   // 首读可能撞 EOF 置位
            uint64_t recip_meta = 0;
            if (ver == 6 && (uint64_t)got >= HEADER_SIZE_V6) {
                FileHeaderV6 hv = load_header<FileHeaderV6>(hb);
                recip_meta = get_recip_len(hv.reserved);
            }
            if (hf.seekg((std::streamoff)(header_size_for_version(ver) + recip_meta), std::ios::beg)) {
                uint32_t cs_raw = 0;
                if (hf.read(reinterpret_cast<char*>(&cs_raw), 4)
                    && cs_raw >= MIN_CHUNK_SIZE && cs_raw <= MAX_CHUNK_SIZE) cs_stored = cs_raw;
            }
            hf.close();
        }
        uint64_t hdr = header_size_for_version(ver);
        size_t tag = tag_size_for_mode(m);
        uint64_t cs = cs_stored;
        uint64_t expected;
        if (in_sz == 0) {
            expected = hdr + 4 + 4 + 8;
        } else {
            uint64_t tc = ((uint64_t)in_sz + cs - 1) / cs;
            uint64_t last = (uint64_t)in_sz - (tc - 1) * cs;
            expected = hdr + 4 + 4 + 8 + (tc - 1) * (cs + tag) + (last + tag);
        }
        uint64_t fl = 0;
        fe_peek_name_footer_len(out_path, fl);   // 新格式总带加密
        expected += fl;
        return (uint64_t)cur == expected;
    } else {
        // 解密产物：从源 .ptd 头读取 orig_size 与当前输出尺寸比较
        std::ifstream f;
        if (!open_stream(f, in_path, std::ios::binary)) return false;
        unsigned char verbuf[5];
        if (!f.read(reinterpret_cast<char*>(verbuf), 5)) return false;
        unsigned char ver = verbuf[4];
        uint64_t hdr_size = header_size_for_version(ver);
        uint64_t orig = 0;
        uint64_t recip_len_meta = 0;
        if (ver == 6) {
            unsigned char h6[HEADER_SIZE_V6];
            f.seekg(0, std::ios::beg);
            if (f.read(reinterpret_cast<char*>(h6), HEADER_SIZE_V6) &&
                (size_t)f.gcount() == HEADER_SIZE_V6) {
                FileHeaderV6 hv = load_header<FileHeaderV6>(h6);
                recip_len_meta = get_recip_len(hv.reserved);
            }
        }
        f.seekg((std::streamoff)(hdr_size + recip_len_meta + 4 + 4), std::ios::beg);
        if (!f.read(reinterpret_cast<char*>(&orig), 8)) return false;
        return (uint64_t)cur == orig;
    }
}

bool fe_load_progress(const std::string& out_path, ProgressInfo& info) {
    std::string prog_path = out_path + ".prs";
    std::ifstream f;
    if (!open_stream(f, prog_path, std::ios::binary)) return false;
    f.read(reinterpret_cast<char*>(&info), sizeof(info));
    if (f.gcount() != sizeof(info)) return false;
    if (info.magic != PROGRESS_MAGIC || info.version != PROGRESS_VERSION) {
        return false;
    }
    return true;
}

bool fe_verify_progress_hmac(const ProgressInfo& info, const unsigned char* auth_key,
                             const std::string& binding) {
    std::vector<unsigned char> msg;
    msg.reserve(PROGRESS_HMAC_PREFIX + binding.size());
    msg.insert(msg.end(), reinterpret_cast<const unsigned char*>(&info),
        reinterpret_cast<const unsigned char*>(&info) + PROGRESS_HMAC_PREFIX);
    msg.insert(msg.end(), binding.begin(), binding.end());
    return crypto_auth_verify(info.hmac, msg.data(), msg.size(), auth_key) == 0;
}

bool fe_verify_progress_anchor(const ProgressInfo& info, const unsigned char* auth_key,
                               const std::string& anchor_path) {
    if (anchor_path.empty()) return false;
    unsigned char tag[16];
    uint64_t size_now = 0;
    if (!compute_output_tag(anchor_path, auth_key, tag, &size_now)) return false;
    if (size_now != info.output_size_at_save) return false;
    return sodium_memcmp(tag, info.output_tag, sizeof(tag)) == 0;
}

bool fe_save_progress(const std::string& out_path, uint64_t processed_chunks,
                      uint64_t processed_bytes, const unsigned char* auth_key,
                      const std::string& binding,
                      const std::string& anchor_path) {
    ProgressInfo info{};
    info.magic = PROGRESS_MAGIC;
    info.version = PROGRESS_VERSION;
    info.processed_chunks = processed_chunks;
    info.processed_bytes = processed_bytes;
    const std::string& anchor = anchor_path.empty() ? out_path : anchor_path;
    if (!compute_output_tag(anchor, auth_key, info.output_tag, &info.output_size_at_save))
        return false;
    std::vector<unsigned char> msg;
    msg.reserve(PROGRESS_HMAC_PREFIX + binding.size());
    msg.insert(msg.end(), reinterpret_cast<const unsigned char*>(&info),
        reinterpret_cast<const unsigned char*>(&info) + PROGRESS_HMAC_PREFIX);
    msg.insert(msg.end(), binding.begin(), binding.end());
    crypto_auth(info.hmac, msg.data(), msg.size(), auth_key);

    std::string prog_path = out_path + ".prs";
    std::string temp_prog = prog_path + ".tmp";
    // ofstream
    // 不会写穿（Windows 无 O_NOFOLLOW，两阶段之间竞态的残留风险在此标注）。
    remove_file_utf8(temp_prog);
    int pfd = -1;
#ifdef _WIN32
    pfd = _wopen(utf8_to_wstring(temp_prog).c_str(),
                 _O_WRONLY | _O_CREAT | _O_EXCL | _O_BINARY, _S_IREAD | _S_IWRITE);
#else
    pfd = ::open(temp_prog.c_str(), O_WRONLY | O_CREAT | O_EXCL | O_NOFOLLOW, 0600);
#endif
    if (pfd < 0) return false;
    bool wrote = false;
#ifdef _WIN32
    wrote = _write(pfd, &info, (unsigned int)sizeof(info)) == (int)sizeof(info);
    _close(pfd);
#else
    wrote = ::write(pfd, &info, sizeof(info)) == (ssize_t)sizeof(info);
    ::close(pfd);
#endif
    if (!wrote) {
        remove_file_utf8(temp_prog);
        return false;
    }
    // 关键：Windows std::rename 在目标已存在时失败(EEXIST)，改用 replace_file_utf8()
    // 保证每块
    if (!replace_file_utf8(temp_prog, prog_path)) {
        remove_file_utf8(temp_prog);
        return false;
    }
    return true;
}

void fe_remove_progress(const std::string& out_path) {
    if(out_path.empty()) return;   // 流输出
    std::string prog_path = out_path + ".prs";
    remove_file_utf8(prog_path);
}
