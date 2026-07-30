# 数字倒背真人发音资产（保留项 #6）

## 可用格式

**WAV 完全可用**（推荐）。浏览器 `AudioContext.decodeAudioData` 原生支持 WAV / MP3 / OGG 等。

当前仓库文件约定（已落地）：

| 文件名 | 用途 |
|--------|------|
| `0.wav` … `9.wav` | 普通话清晰读法 0–9 |
| `10.wav` | **不参与**倒背引擎（引擎仅用 0–9）；可作扩展素材 |

代码映射见 `Web/src/training-engine/runtime/audio.ts`：

```
/xinyi/audio/digits/0.wav
…
/xinyi/audio/digits/9.wav
```

## 建议规格

- 单声道、44.1kHz 或 48kHz
- 单字时长约 200–500ms，头尾静音尽量短
- 音量响度尽量一致（避免 3 比 8 忽大忽小）

## 降级策略

1. **buffer**（本目录 0–9 全部可加载）→ 样本级精确播放  
2. **TTS**（`SpeechSynthesis`，zh-CN）  
3. **visual**（屏幕逐字 + 320ms 节拍）
