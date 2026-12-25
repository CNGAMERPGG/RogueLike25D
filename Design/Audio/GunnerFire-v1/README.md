# 枪手独立发射音效

使用 Sound 插件分别生成原创机枪与霰弹单发效果，未生成或替换 BGM。完整提示与 SHA-256 见 [generation.json](generation.json)，剪裁、音量与格式记录见 [audio-edit-report.json](audio-edit-report.json)。原始 WAV 保留于 Originals；配对的继续生成状态保留在本地，不入库。

机枪短机械击发裁为0.22秒，霰弹厚重爆发裁为0.58秒。去除前导空白、合并单声道、归一化峰值并淡化首尾，输出48kHz/16位PCM。引擎采用不同采样、音高和音量。MP3 仅供试听，游戏使用 WAV。

[机枪 WAV](../../../Assets/Resources/Audio/Combat/machine-gun.wav) · [机枪 MP3](machine-gun.mp3)

[霰弹 WAV](../../../Assets/Resources/Audio/Combat/shotgun.wav) · [霰弹 MP3](shotgun.mp3)

已检查解码、起音、峰值、MP3 无削波与引擎分流播放；当前会话不支持直接听辨音频，未声称主观听音通过。
