// 音频后端接口
// 播放器本体（MusicPlayer）只管状态：曲目表、当前索引、播放模式、成就触发。
// 真正出声的那层平台相关，抽到这里：
//   Windows 走 MCI（Media Command Interface）
//   Linux/其他走 QtMultimedia
// 两边行为必须一致 —— 成就（music_play / music_complete）在哪个平台
// 什么时候触发都得一样，不然三端进度会分叉。
#pragma once

#include <QString>
#include <memory>

class AudioBackend {
public:
    virtual ~AudioBackend() = default;

    // 这平台有没有可用后端。
    // 没有的话别让用户对着空列表发呆，界面直接显示"不支持播放"。
    virtual bool available() const = 0;

    // 打开一路音。失败返回 false，调用方置失败态。
    virtual bool open(const QString& path) = 0;

    // 这路源是不是出了解码问题（文件坏、后端缺插件）。
    // MCI 那边是靠轮询状态位问出来的，问不出来就当没事。
    virtual bool failed() const { return false; }

    // 关掉当前源
    virtual void close() = 0;

    virtual void play() = 0;
    virtual void pause() = 0;

    // 跳到指定位置（毫秒）
    virtual void seek(qint64 ms) = 0;

    // 当前是不是在出声
    virtual bool isPlaying() const = 0;

    // 这一路是不是已经播到头了。
    // 别用"播放位置接近末尾"去猜 —— 用户暂停在末尾附近会被误判成播完，
    // 白白触发一次成就。QtMultimedia 那边有明确的 EndOfMedia 状态，
    // MCI 那边只能靠 status 问出来的 mode 标志。
    virtual bool finished() const = 0;

    // 播放位置（毫秒）。后端刚开、还不知道时长时返回 0。
    virtual qint64 position() const = 0;

    // 总时长（毫秒）。还没读出来时返回 0。
    virtual qint64 duration() const = 0;
};

// 造一个当前平台的后端。
// 该平台没有可用后端时返回 nullptr —— 调用方要能处理这个情况，
// 别直接解引用崩了。
std::unique_ptr<AudioBackend> makeAudioBackend();
