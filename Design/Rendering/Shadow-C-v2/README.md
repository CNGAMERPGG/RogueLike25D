# C柔墨接触影 · 加深版（v21）

按反馈同步加深玩家、M1近战怪和R1远程怪的阴影。脚底接触区更深，外围浅灰墨影也更清楚，边缘继续柔和渐隐。

![加深后的玩家与AI阴影](shadow-player-and-AI.png)

![加深后的玩家近景](shadow-player.png)

参数调整：站地不透明度0.38→0.58，离地最低不透明度0.14→0.22，外围灰影权重0.42→0.50。基础浓度约提高53%，外围进一步增强。对比[首版C实机](../Shadow-C-v1/shadow-C-09-player-and-AI.png)可以查看此前效果。

本次运行81项既有显示专项，覆盖软边像素、八方向、技能动作、AI脚底对齐、击飞、受伤、死亡消散和清理。Windows构建和检查报告见[Verification](Verification/warrior-result.json)。完整435项战斗、19项Editor Play与4800组姿态报告保留在[v20验证目录](../Shadow-C-v1/Verification/warrior-result.json)；本轮仅调整阴影浓度，未重复执行完整战斗回归。