#pragma once
#include <cstdint>

void init_rate_limiter(uint64_t max_bytes_per_sec);

// 消费 n 字节配额。超限时休眠补足（最小 1ms 粒度，避免忙等抖动）。
void fe_throttle_consume(uint64_t n);
