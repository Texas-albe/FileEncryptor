#pragma once
#include <QLatin1String>

// 成就触发事件名。三处必须对得上：
//   shared/pack.json 的 criteria.trigger
//   shared/csharp/AchievementLogic.cs 的 AdvEvents（WinUI / Android 用）
//   这里（Qt 用）
// 对不上就是成就静默不触发 —— 名字写错没人报错，成就不亮。
// 改了一边记得同步另两边。

namespace AchievementEvents {

inline constexpr QLatin1String Encrypt{"fileencryptor:encrypt"};
inline constexpr QLatin1String Decrypt{"fileencryptor:decrypt"};
inline constexpr QLatin1String DecryptFailed{"fileencryptor:decrypt_failed"};
inline constexpr QLatin1String Mount{"fileencryptor:mount"};
inline constexpr QLatin1String SnapshotCreated{"fileencryptor:snapshot_created"};
inline constexpr QLatin1String ShareCreated{"fileencryptor:share_created"};
inline constexpr QLatin1String PqcEnabled{"fileencryptor:pqc_enabled"};
inline constexpr QLatin1String MusicPlay{"fileencryptor:music_play"};
inline constexpr QLatin1String MusicComplete{"fileencryptor:music_complete"};
inline constexpr QLatin1String Tick{"fileencryptor:tick"};

}  // namespace AchievementEvents
