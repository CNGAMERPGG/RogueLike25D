# 右前方向身体错位修复

右前（SE）源图的头部胡须越过了三列图集的单元边界，原裁切把这少量独立线条算进了身体的包围盒。身体精灵因此向右偏移；镜像的左前（SW）方向也受影响。

现在身体裁切先找到主体的连通轮廓，再保留其附近的细节，排除远处的相邻分件线条。五个源方向均已检查，只有 front_right_Torso 需要重新生成。该精灵的裁切宽度从313像素恢复为186像素，高度和每单位像素数不变；没有通过缩放人物来掩盖错位。

- [待机前后对比：左旧，右新](soot-alignment-idle.png)
- [行走前后对比：左旧，右新](soot-alignment-walk.png)
- [八方向待机](player-idle-directions.png)
- [八方向行走](player-walk-directions.png)
- [裁切回归报告](Verification/soot-alignment-result.json)
- [Windows游戏回归报告](Verification/warrior-result.json)

修复保留原始PNG、精灵GUID和所有角色候选素材。编辑器导入流程与命令行构建都包含修复，已有场景、预制体和技能引用会继续使用同一资源。

验证包含5项裁切检查：排除邻图线条、保留附近细节、拒绝空分件、真实右前身体宽度、原GUID不变。Windows实机的278项战斗/动画整合检查全部通过，技能预览视频和动作截图也已刷新。
