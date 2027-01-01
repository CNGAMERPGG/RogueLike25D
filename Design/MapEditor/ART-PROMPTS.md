# M2 · P06 碧火圣堂

以下两张素材由内置 imagegen 生成，原始文件直接接入 [碧火圣堂配置](../../Assets/Resources/EclipseRoom/Atlas-碧火圣堂.json)。

## [JadeFlame](../../Assets/Resources/EclipseRoom/JadeFlame.png)

透明背景 1254 × 1254，四格。以 alpha 大于 50 为阈值，四格分界处没有可见像素，各帧底部在本格内的第 547～548 像素。

A square transparent PNG image, precisely aligned 2x2 animation sprite sheet of four frames of ONE small magical mint green ghost flame for an isometric pixel art lunar temple. Only four isolated free-floating luminous flames with no stone, no torch, no base, no lamp, no characters, no ground, no borders or text, no numbers. Strict even 2 columns by 2 rows, one flame per perfectly square quadrant. Each flame base is at the horizontal center and 80% down within its own cell. All four have near identical size and color and base, maximum width 42% of cell and height 62% of cell, ample transparent gutters at all sides. Premium hand-pixelled fine clusters of jade green and bright turquoise with a pale buttery ivory luminous central core and two or three tiny sparks. Hard clear stepped pixel edges, not airbrushed. Animated loop in reading order: upright tip, tip weaving right, elongated tip with a detached spark, tip weaving left. Silhouette moves only slightly. Absolutely transparent outside the flames.

## [JadeStone](../../Assets/Resources/EclipseRoom/JadeStone.png)

不透明石材 1672 × 941，地砖和台阶共享采样。

Wide landscape 16:9 seamless flat surface material texture map, for an isometric RPG game. Hand painted fine-grain dark desaturated smoky jade slate stone intrinsic texture covering the entire canvas. Deep greenish almost charcoal mid-dark values, irregular fine mineral flecks in faded gold, a few faint short thin veins in muted turquoise. Soft mottled subtle painterly texture, atmospheric and subdued. Tileable flat material ALBEDO ONLY. Even color distribution across whole image, no geometry, absolutely NO individual tile outlines, NO border, no light or shading gradients, no objects, no grid or seams, no pattern, no markings or writing, no perspective. This single material will be applied to many cut stone pieces.

# M1 图集生成记录

使用内置 imagegen，透明背景。三个原始文件均为 1254 × 1254，未覆盖 A 原图。裁切按 EclipseSkin 的源像素矩形完成，纹理坐标从左上角换算。以下保留完整英文指令便于复做。

## [Chambers](../../Assets/Resources/EclipseRoom/Chambers.png)

Create one square transparent production SPRITE SHEET, 4x4 perfectly regular equal square cells, sixteen completely separate small game objects. EXACT centers x and y 12.5%,37.5%,62.5%,87.5%. Each object including any light must only fill the middle 70% of its cell. Extra generous fully transparent gutters. No grid, background, shadows, labels, outlines around cells, text, characters or people. Isometric orthographic 2:1 diamonds, slight overhead, facing lower right. Very detailed premium fine pixel-art props for a gothic lunar cathedral, near-black amethyst basalt, silver moon filigree, desaturated burgundy cloth, violet crystals and little warm candle flames. Thin dark contour, crisp hand-placed clusters, strong stone bevels, highlights from upper left. Row 1 Shop: merchant counter with coin scales; brass-bound chest; book stack with candle; potion barrel. Row 2 Elite: garnet obelisk; crossed-sword banner on stand; brazier red; sealed rune pedestal. Row 3 Boss: winged lunar throne; eclipse orrery on base; violet flame altar; ruined tall armored statue. Row 4 Passage: short chain post; small lantern pedestal; broken pillar; direction sign featuring crescent only. All anchored at base on invisible floor.

## [Jade](../../Assets/Resources/EclipseRoom/Jade.png)

One square transparent sprite atlas of 4 separate environment game assets on a regular 2x2 grid. Fine hand-inked gouache storybook style, watercolour and ink hatching, luminous teal jade and pale antique gold, hand painted, not pixel art, for an ancient forest moon shrine. No text, frames, labels, characters, UI, ground shadow, glow outside silhouettes or background. Leave generous transparent gutters separating all four quadrants, padding 8 percent in each cell. Top left: ONE isolated tall jade crystal pillar on plinth in perfect 2:1 isometric perspective, upright diamond base, centered. Top right: top-down orthographic straight rectangular forest green rug with deep gold moon embroidered design, seen directly from above, vertical, flat, NOT tilted. Bottom left: ONE torn turquoise pennant with silver crescent on a horizontal brass rod, frontal flat view, vertical. Bottom right: ONE compact low cluster of delicate fallen amber leaves and tiny mossy rocks on invisible ground, wide footprint, isometric. Exactly four objects, each centered within its own quadrant, fully enclosed by transparent empty space.

## [Architecture](../../Assets/Resources/EclipseRoom/Architecture.png)

One square transparent sprite atlas 4x4 perfectly regular grid of 16 separated isometric architectural dungeon objects. Center every item precisely at coordinates 12.5%,37.5%,62.5%,87.5% on both axes, with wide transparent gutters between them on all sides. Each asset should fit only 72% of its cell. No background, no text, no grid lines, no characters or people. Game-ready detailed premium fine pixel art, very dark desaturated violet gothic moon cathedral, silver trim, purple crystal lamps, antique gold moon symbols, precise stone blockwork and chipped edges. Top light from upper left. Isometric orthographic 2:1 view, all upright objects on diamond footprint, all face lower right. First row: FOUR different ornate free-standing portal doorways each complete with arched stone frames: shuttered iron gate, sealed moon gate, violet open portal, broken arch. Second row: FOUR different short gothic wall corner pieces at 90 degrees, one carved, one ivy, one ruined, one with crystal lamp. Third row: FOUR separate short low stone platform blocks with diamond top faces, varied trim, carved borders, cracks, drainage grates. Fourth row: FOUR separate squat architectural base plinths with diamond top faces, one rubble, one runic, one with gold sun inlay, one with stairs. No shadows cast on background. Strictly sixteen isolated objects with separate silhouettes.
