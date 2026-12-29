# 森林房间图块提示词

通用前缀

```text
original hand-painted 2D top-down forest roguelike game asset,
chunky ink contour, slightly irregular organic edges,
readable silhouette, layered cutout illustration,
Unity SpriteRenderer ready, consistent scale and lighting,
no text, no logo, no watermark, no characters, no enemies,
no copyrighted character or exact franchise imitation
```

所有地板图块追加 `seamless on all four edges, no painted pixels crossing the tile boundary`。

所有装饰图追加 `transparent background, isolated reusable prop, grounded contact shadow`。

## 参考效果拆解

目标是单屏战斗房间的阅读方式。画面四周先用连续的墙体和角块包住房间，门洞放在东西或南北边的中心位置。地面使用一张低对比度的连续基底，再叠加少量落叶、草、裂痕和湿痕，避免高对比度棋盘格。墙体需要有外缘、内缘阴影和转角，接缝保持在图块安全区内。

高清导出建议使用 256×256 或 512×512 图块，保留手绘笔触和软边缘。导入 Unity 时使用 Bilinear 采样，避免把素材压成明显的低分辨率像素点。装饰物集中在锚点和边缘，给角色与敌人留出中央战斗通道。

## 资源清单

1. `mossy soil floor tile, deep green moss, dark soil, tiny stones`
2. `forest floor tile with brown leaf litter and small yellow leaves`
3. `forest floor tile with exposed roots and soft moss patches`
4. `damp ground tile with subtle teal moisture marks`
5. `straight forest wall segment, bark soil wall, moss cap, clean tile edges`
6. `inner forest wall corner, moss cap, clean 90-degree corner connection`
7. `outer forest wall corner, bark and stone base, clean 90-degree corner connection`
8. `four-direction stone-and-wood doorway set, closed door and open door variants`
9. `flat doorway threshold tile, worn stones, roots, moss, walkable center`
10. `small fractured stone rubble blocker, readable collision footprint`
11. `large moss-covered boulder blocker, readable collision footprint`
12. `tall grass clump, layered blades, soft base shadow`
13. `fern cluster, cool green leaves, low profile`
14. `mossy old stump, mushrooms and exposed rings`
15. `fallen log obstacle, roots, moss, readable blocking shape`
16. `thorn bush obstacle, dark branches, red-brown thorns`
17. `leaf litter decal overlay, scattered autumn leaves`
18. `small muddy footprint decal trail, low contrast`
19. `shallow puddle overlay, irregular edge, muted teal reflection`
20. `glowing forest rune decal, amber light with moss border`

## 导入约定

- 地板和墙体采用统一像素尺寸与 PPU
- 基底图保持不透明
- 覆盖层和装饰使用透明背景
- 地板和墙体保留四边安全区
- 墙体碰撞单独配置，避免美术边缘影响角色移动
