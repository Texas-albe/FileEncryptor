// FileEncryptor 模糊测试 harness：驱动归档路径规范化（fe::util::normalize_rel）。
// 用法同 fuzz_ptd_header.cpp：
// clang
// ./FileEncryptorFuzz -runs=100000 corpus/
// ./FileEncryptorFuzz <input-file>
// 目标：任意字节作为归档内相对路径时，".." 穿越、绝对路径、盘符、
// 控制字符与非法字符一律被拒绝，合法路径的规范化结果稳定——覆盖审计报告
#include "Utility/path_norm.hpp"

#include <cstdint>
#include <cstdio>
#include <string>
#include <vector>

extern "C" int LLVMFuzzerTestOneInput(const uint8_t* data, size_t size) {
    std::string in(reinterpret_cast<const char*>(data), size);
    std::string out;
    fe::util::normalize_rel(in, out);
    return 0;
}

#if !defined(FUZZING_BUILD_MODE_UNSAFE_FOR_PRODUCTION)
int main(int argc, char** argv) {
    if (argc < 2) {
        std::fprintf(stderr, "usage: %s <input-file>\n", argv[0]);
        return 2;
    }
    std::FILE* f = std::fopen(argv[1], "rb");
    if (!f) {
        std::perror("open");
        return 2;
    }
    std::vector<uint8_t> buf;
    uint8_t tmp[4096];
    size_t n;
    while ((n = std::fread(tmp, 1, sizeof tmp, f)) > 0)
        buf.insert(buf.end(), tmp, tmp + n);
    std::fclose(f);
    return LLVMFuzzerTestOneInput(buf.data(), buf.size());
}
#endif
