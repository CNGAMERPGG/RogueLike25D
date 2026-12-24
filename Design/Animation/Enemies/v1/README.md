# M1 / R1 多方向纸片动画 v1

已选近战M1荆棘鬣犬、远程R1余烬鸦巫，并替换生存刷怪中的胶囊占位形象。其他四版候选与两张选定原画全部原样保留在[人设目录](../../../Concepts/Enemies/v1/README.md)。

## 素材与方向

内置imagegen以用户选定的M1/R1人设为参考，分别制作正面、右前、右侧、右后、背面5张透明分件图。每张3×3网格包含9个部件，共10张原始RGBA图、90个Sprite引用；左右方向通过镜像补齐8方向。

完整提示词见[image-prompts.json](image-prompts.json)。原始PNG位于Assets/Art/Enemies/SourceSheets/M1和R1；生成的Sprite、材质和动画库位于Assets/Resources/Enemies/ThornHound及EmberCrow。源图保留真实透明通道，使用无压缩、无mipmap、双线性采样，避免纸张背景与粗糙噪点进入游戏。

M1分件：头、躯干、短尾、双臂、绳结、双腿、背鬃。R1分件：带兜帽的头、袍身、树枝法杖、双臂、羽领、双腿、余烬。动画以分件骨架连续采样，保持同一方向各帧造型稳定。

## 动画与战斗

- 待机：呼吸、头部轻动、鬣犬尾鬃摆动、鸦巫余烬浮动。
- 移动：独立腿部交替迈步、手臂摆动与身体起伏；追击使用实际移动方向。远程后退时仍面向玩家。
- 近战攻击：0.3秒前摇抬爪，命中后挥爪跟进和回收，与现有GAS近战攻击事件连接。
- 远程攻击：0.45秒蓄势抬手、余烬变化、发弹和收势，与瞄准线和实际子弹生成连接；受击打断会取消施法动作。
- 死亡：冻结当前姿态，沿用逐片消散和碎屑；受击闪白与击退、击飞、无敌/单位穿透、经验掉落继续工作。

视觉节点抵消原占位碰撞体的非均匀缩放，然后朝向相机，保证纸片不被压扁。隐藏占位网格、移除旧术士球体/圆帽装饰，保留碰撞体和AI逻辑。血条、伤害数字和碎屑位置根据新形象高度调整。屏幕外出生边距增至0.28，容纳更高的兜帽与耳朵。

## 验证与预览

Unity 6000.7.1f1 Windows64 Mono构建成功。全部232项实机检查通过：保留原有怪物/技能检查，并增加两套库的5×9引用、隐藏占位形象、8方向映射、镜像、实际追击走路、独立腿部运动、近战前摇/命中、远程蓄势/实际发弹同步、相机朝向和48帧预览导出。

- [实机报告](Verification/warrior-result.json)、[构建报告](Verification/editor-result.json)。
- [4秒无声动画预览](enemy-animation-preview.mp4)：先展示8方向移动，再展示挥爪/施法。视频由Unity逐帧渲染并用原生MediaEncoder编码。
- [待机方向图](Verification/eight-directions-idle.png)、[移动方向图](Verification/eight-directions-walk.png)、[攻击方向图](Verification/eight-directions-attack.png)。
- [游戏实机形象](Verification/selected-enemies-in-game.png)。
- 运行验证：SootGAS.exe -warrior-verify <输出目录> -logFile <日志>。原有Core逻辑未改动。

![8方向待机](Verification/eight-directions-idle.png)
![8方向挥爪与施法](Verification/eight-directions-attack.png)
![游戏内形象](Verification/selected-enemies-in-game.png)

本局经验与卡牌仍只在当前运行中保存。未选人设继续保留，后续可以扩展其他怪物类别。
