# A 松林场景与物件 v1

已选择 A 灰绿松林，B / C / D 概念图继续保存在 [原四版方案](../v1/README.md)。本轮把效果图拆为真实游戏资源并接入两个可玩场景，没有把概念图直接当作背景贴在镜头上。

## 游戏表现

- 灰绿、土褐色地面使用世界坐标贴图，镜头移动时不会随屏幕滑动。
- 两种松树、白桦、苔石、碎石、树桩、荆棘、枯枝和草丛，共9种独立预制体。
- 树干、石头和树桩具备实体碰撞与掩体体积，能阻挡角色移动、位移和子弹；草丛与灌木为可穿行装饰。
- 场景物件与角色按脚下深度遮挡，树冠遮住玩家时淡化至30%，树干碰撞仍然有效。
- 敌人会绕开树干和岩石；远程怪物被景物遮住射线时会重新寻找射击位置。
- 出生点保留战斗空地；远处松林按12米区块加载，保持5×5区块窗口，场景生成物件上限243个，往返同一地区复现相同布局。
- 原有技能、升级、刷怪、受击反馈及多方向分件动画继续保留。旧示例方块和直线道路已停用，原资源没有删除。

本轮实现景物、遮挡、碰撞与导航，尚未加入砍树、采矿或资源采集玩法。

## 实机截图

![松林空地](forest-overview.png)

![松林中的战斗](forest-battle.png)

![树冠遮挡玩家时淡化](forest-canopy-fade.png)

## 工程资源

- 地面和物件源图：`Assets/Art/Environments/Pine`。
- 材质、精灵、阴影网格和场景资源表：`Assets/Resources/Environments/Pine`。
- 可复用预制体：`Assets/Prefabs/Environments/Pine`。
- 已更新场景：`Assets/Scenes/GASDemo.unity` 与 `Assets/Scenes/RogueLike25D.unity`。
- `Woodland` 物件层使用空闲的第8层，原有层名称保留。
- 原图由内置 `image_gen.imagegen` 通过 imagegen 技能生成。参考图为选定A方案，仅作风格与物件形状参考；源PNG保持原样，由Unity导入并按透明轮廓生成精灵。地面使用混合取样减少重复接缝。
- [本轮完整生成提示词](art-generation.json)。

## 验证

[完整Windows实机报告](Verification/warrior-result.json) 共354项检查通过：原有326项加上28项场景检查。测试先在清空景物的固定战斗区域运行旧回归，再恢复完整松林检查实体碰撞、位移阻挡、六类掩体、子弹正反对照、近战/远程绕行、树冠淡化与碰撞保留、加载数量、往返复现、独立随机流及真实刷怪位置。

[分件姿态报告](Verification/pose-audit-result.json) 的4800组采样仍通过；[Unity构建结果](Verification/editor-result.json) 为Windows64 Mono，构建错误0。
