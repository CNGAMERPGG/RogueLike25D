# CRATER ARENA 001 Inspector 与测试清单

## 场景生成

1. 打开 Unity 6000.7.1f1 项目。
2. 确认现有 URP Pipeline Asset 仍在 Graphics 和 Quality 设置中生效。
3. 运行菜单 `RogueLike25D/Build Crater Arena 001`。
4. 确认 Console 输出 `CRATER ARENA 001 build completed`。
5. 打开 `Assets/Scenes/CraterArena001.unity`。

## Ground Prefab

| Inspector 项目 | 配置 |
|---|---|
| MeshFilter | `CraterGround_24m` |
| MeshRenderer | `CraterGround` 材质 |
| MeshCollider | Shared Mesh 为 `CraterGround_24m`，Convex 关闭 |
| Transform | Position `(0,0,0)`，Rotation `(0,0,0)`，Scale `(1,1,1)` |

检查地面顶面连续，边界侧面有可见厚度，中央区域没有大型遮挡物。

## Rock Prefab

| Inspector 项目 | 配置 |
|---|---|
| Ink outline MeshFilter | 使用同一岩石网格 |
| Ink outline Transform | Scale 约 `1.045`，用于轮廓背壳 |
| Hand painted body MeshFilter | 对应 Rock A/B/C/D 网格 |
| Hand painted body MeshRenderer | `CraterRock` 或 `CraterRockLight` |
| MeshCollider | Shared Mesh 为对应岩石网格，Convex 关闭 |

检查岩石与地面接触，轮廓没有闪烁，背壳没有穿出主体正面。

## Stump、Root、Grass 和 Bush Prefab

- `CraterStump` 使用 `CraterBark`，带 MeshCollider。
- `CraterRoot` 使用 `CraterBark`，根部与地面接触，不形成悬空缝隙。
- `CraterGrassTuft` 使用 `CraterGrass`，不添加阻挡玩家的碰撞体。
- `CraterBush` 使用 `CraterBush`，默认不阻挡玩家，边界读形需要时添加简化碰撞体。

## Player Placeholder

GameObject 名称为 `Player Placeholder - 1.7m`。

### CharacterController

- Height `1.7`
- Radius `0.32`
- Center `(0, 0.85, 0)`
- Step Offset `0.25`
- Slope Limit `45`
- Skin Width 使用 Unity 默认值或 `0.08`

### PlayerMovement

- Move Speed `4.5`
- Gravity `-24`
- Grounded Stick `-2`
- 脚本使用 `Keyboard.current`
- WASD 和方向键映射到同一平面输入
- 输入通过 `Vector2.ClampMagnitude` 归一化
- Playable Half Extents `11.3 × 6.15`
- 走到外圈时，玩家位置保持在可玩区域边界内

## Playable Area 和 Unity 植被

- `Playable area boundary` 使用 `CraterPlayableArea`，Outer Radius 为 `10.55`。
- `Playable center landing zone` 标记中央落点区域。
- `Unity vegetation clusters` 至少包含 30 个枯草渲染器和 6 个荆棘灌木。
- 植被只布置在外圈，中央开放区保持可走和可读。
- `Concept art floor detail` 使用 `CraterArena001_ConceptFloor.png`，覆盖中央开放区域并保持概念图构图。
- Blender 导入对象的 Renderer 在概念图呈现模式下关闭，MeshCollider 保留，避免视觉层和碰撞层互相穿插。

## Camera

GameObject 名称为 `Crater Arena Camera`，Tag 为 `MainCamera`。

- Projection `Orthographic`
- Orthographic Size `13.5`
- Near Clip `0.1`
- Far Clip `100`
- CameraFollow Target 指向玩家
- Offset `(0, 15, -13)`
- Pitch `52`
- Follow Sharpness `7`
- Arena Half Extents `(11.2, 11.2)`
- Camera 不绑定自由旋转输入

## 运行验收

### Editor Play

1. 点击 Play，确认画面从固定斜俯视角开始。
2. 按住 W、A、S、D，确认玩家移动方向正确。
3. 按方向键重复检查，确认与 WASD 行为一致。
4. 同时按 W+D，确认对角线速度与单方向速度一致。
5. 走向岩石、树桩和地面边缘，确认 CharacterController 被挡住。
6. 走到地图四个方向，确认摄像机跟随平滑且位置受边界限制。
7. 观察中央地面色块、污渍、裂纹和碎石，确认它们在正常游戏距离仍可识别。
8. 观察外围，确认大型岩石、树桩、倒木和植被形成疏密变化。

### Standalone

1. 在 `File > Build Profiles` 中选择 Windows PC。
2. 把 `Assets/Scenes/CraterArena001.unity` 设为唯一测试场景。
3. 构建并启动 Standalone Player。
4. 重复 Editor Play 的移动、碰撞、摄像机和场景可读性检查。
5. 记录窗口分辨率、帧率、Console 报错和模型穿插问题。

## 已完成的验证

- Unity 6000.7.1f1 隔离批处理已生成 `Assets/Scenes/CraterArena001.unity`。
- `RogueLike25D.Editor.CraterArena001Verification.Verify` 已通过，报告位于 `Design/CraterArena001/Verification/editor-result.json`。
- Unity 编辑器相机渲染预览位于 `Design/CraterArena001/Verification/unity-crater-preview.png`。
- Windows Standalone 构建已成功生成，场景构建结果为 `Succeeded`。
- 第二轮验证新增了可玩范围、玩家边界限制和 Unity 植被数量检查，均已通过。
- 概念图最终呈现验证已通过，包含方形断崖、中央开放地面、枯树、草丛、碎石和碰撞层检查。

玩家进程的无图形启动检查已到达引擎初始化阶段。该检查使用 Null 图形设备后被定点停止，没有把它当成完整的可视化 Play 验收结果。
