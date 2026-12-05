// 音频后端工厂
// 两个后端各管各的平台：
//   AudioBackendMci            Windows，走 MCI
//   AudioBackendQtMultimedia   Linux/macOS，走 QMediaPlayer
// 工厂只管挑一个，不掺和平台判断。
#include "AudioBackend.h"

// 各平台后端的构造入口。哪个能用取决于编译宏和平台。
std::unique_ptr<AudioBackend> createMciBackend();
std::unique_ptr<AudioBackend> createQtMultimediaBackend();

std::unique_ptr<AudioBackend> makeAudioBackend() {
#if defined(Q_OS_WIN)
    return createMciBackend();
#else
    return createQtMultimediaBackend();
#endif
}
