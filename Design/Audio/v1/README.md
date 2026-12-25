# 初版音效与原创BGM

原先生成的Sound音频已成功保存，接入游戏。此前下载直连出现ECONNRESET；本次使用电脑已运行的本地代理完成原文件下载，未改变系统代理、系统音量或静音状态。原始WAV和对应续作文件均已保存，未重新生成或更换服务。

## 试听

![森林BGM](../../../Assets/Resources/Audio/ForestBgm.wav)

[BGM WAV](../../../Assets/Resources/Audio/ForestBgm.wav) · [BGM MP3](Previews/ForestBgm.mp3)

![八种战斗音效试听](Previews/CombatPreview.wav)

[音效合集 WAV](Previews/CombatPreview.wav) · [音效合集 MP3](Previews/CombatPreview.mp3)

音效试听依次为：拔刀、弧斩、旋风、突进、大招、命中、玩家受伤、怪物消散。合集中间加入短间隔，方便逐个辨认；游戏按实际事件单独播放。

## 游戏接入

- 成功释放直线拔刀、弧斩/蓄力、第三刀旋风、位移和大招时触发对应音效；被冷却拒绝的施放不发声。
- 有效命中、玩家受伤、怪物死亡触发。流血不重复播放普通刀刃命中声，同一时刻的多目标命中受到短间隔限制。
- 十二个复用声源，轻度空间定位和距离衰减；音乐与音效音量独立。音调变化使用局部序列，保留战斗随机数状态。
- BGM使用两个2D声源、两秒等功率交叉淡化持续播放。升级选择期间降低音乐音量，游戏时间暂停不会截断音乐。
- 八个短音效预解码为单声道PCM，BGM以立体声Vorbis流式读取。场景保持唯一AudioListener。

## 素材处理与检查

Sound原24秒合集包含八个相隔约三秒的音效。按实际波形起止裁去空白，保留衰减尾音、对齐触发起点，边缘做4毫秒渐变并分别调节增益。BGM保持原60秒内容和顺序，仅整体提高增益。没有编写旋律、合成替代音频或补齐缺失片段。

处理后的WAV无削波，MP3在独立解码器中完整解码成功；BGM MP3为60.02秒、音效合集MP3为11.59秒，与WAV只相差编码填充。原文件校验、实际裁切时间、增益与峰值见[edit-manifest.json](edit-manifest.json)，原生成要求见[audio-provenance.json](audio-provenance.json)。

当前环境无法通过模型音频输入做听感复核；已完成文件解码、波形、时长、静音、峰值及游戏实际播放信号检查。音色和音乐风格请直接试听初版文件。

运行验证报告见[Verification/warrior-result.json](Verification/warrior-result.json)，覆盖音频资源打包、Mono PCM短音效、立体声流式BGM、实时输出样本、防叠响、随机数隔离和真实首尾循环；同时保留完整战斗与HUD回归。

## 素材路径

`Assets/Resources/Audio/Combat/` 下分别为`iaido`、`arc`、`whirlwind`、`dash`、`ultimate`、`hit`、`hurt`、`death`。音乐为`Assets/Resources/Audio/ForestBgm.wav`。续作文件与包含临时下载凭据的记录保存在本地工作目录，不上传仓库。
