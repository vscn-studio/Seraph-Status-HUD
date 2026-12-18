# 素材与授权 / Asset Credits and Licensing

Seraph Status HUD 是由玩家制作的非官方 Vintage Story 模组，与 Anego Studios 无隶属关系。Vintage Story 相关素材的权利归其原权利人所有。

根目录的 [MIT 许可证](LICENSE)适用于项目代码。下列授权按素材来源分别适用，合成图标及[预览图](icons/preview.png)中的各部分保留各自的权利。中英文说明见 [NOTICE.txt](NOTICE.txt)。

## 状态图标

- `icons/status/ch4Ver/` 中的原始状态图标由 ch4Ver 创作，依照 MIT 许可证使用。发行贴图及逐文件来源、SHA-256 校验值见 `assets/seraphstatushud/textures/gui/status/ch4ver/attribution.json`。完整许可证见 `THIRD-PARTY-NOTICES/Status-Icons-MIT.txt`。
- [CC0 1.0](THIRD-PARTY-NOTICES/CC0-1.0.txt) 仅适用于 `icons/status/HansJack/` 下五张图标中 HansJack 有权放弃权利的原创部分。贫血、骨骼支持不足和酮症图标分别使用游戏的生红肉、骨头和动物脂肪模型。两张暗适应图标参考 Seraph 眼睛模型和配色。游戏素材及 ch4Ver 的警告标记均不在 CC0 范围内。详见[模型来源](icons/status/HansJack/models.json)和[逐图声明](assets/seraphstatushud/textures/gui/status/hansjack/attribution.json)。

## 四个模组的接入图标

HansJack 为以下模组制作了 15 张 48 × 48 图标。各目录的 `svg/` 保存绘制稿，`models.json` 记录模型、纹理和 SVG 的来源。清单中的 `herbalinfusions/` 指本项目的 `icons/herbalinfusions/svg/`。

- [SlowTox](icons/status/slowtox/models.json) 使用陶壶、酒杯、野兔和增减益标记。
- [Progressive Bleeding](icons/status/progressivebleeding/models.json) 使用绷带和一至三道血痕表示层数。
- [Downed](icons/status/downed/models.json) 参考 Seraph 人物模型，配合救援、警告和昏迷标记。
- [Smoke and Scent](icons/status/smokescent/models.json) 使用篝火、生红肉、动物和烟气元素。

游戏衍生部分保留 Anego Studios 和相关作者的权利。沿用本项目 Herbal Infusions 图标的部分见下方说明，ch4Ver 标记适用 `THIRD-PARTY-NOTICES/Status-Icons-MIT.txt`。各组发行目录内的 `COPYRIGHT.txt` 和 `attribution.json` 记录署名、源文件及校验值。Opttage IA 和 Real Smoke 复用这组篝火、生肉和烟雾图标。双端使用同一个 ZIP，只有客户端绘制图标。

## Herbal Infusions 图标

`icons/herbalinfusions/` 中的图标是 48 × 48 SVG 绘制稿及其 PNG 导出。部分外观参考 Vintage Story 1.22.7 的游戏物品、方块、植物和生物模型。酒杯和茶壶参考 Herbal Infusions 1.47.0 的模型。详见[逐图来源](icons/herbalinfusions/models.json)和[素材署名](icons/herbalinfusions/CREDITS.txt)。

效果名称和属性提示优先读取已安装的 Herbal Infusions 在当前语言下的译文。缺少译文时，HUD 会使用自己的本地化提示。运行时读取的第三方译文由原权利人保留权利。

这些图标属于游戏衍生素材，分别受 Vintage Story 与相关素材作者的权利约束。项目 MIT 许可证不涵盖这些素材。发布包只包含导出的图标，不包含原版模型文件、纹理图集或 Herbal Infusions 模组代码。

## 图标导出

[图标总览](icons/preview.png)收录了 64 种不同图案。`drunk-deep` 和 `overintoxicated` 使用相同图案，发行包保留两个资源路径。三个独立角标在原始 48 × 48 画布上保留了叠加位置。

修改 SVG 后，在仓库根目录运行以下命令。首次导出需要安装 Node.js 依赖。给导出命令加上 `--check` 可校验现有 PNG。

```powershell
npm ci --prefix icons/herbalinfusions
node icons/status/render.cjs
node icons/herbalinfusions/render.cjs
```

## 发行包中的声明

`build.ps1` 将适用的许可证、署名文件和逐文件清单一并写入 HUD ZIP。发布或重新分发素材时，请保留相应声明。
