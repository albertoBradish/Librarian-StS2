# 图书管理员 · Librarian

[**下载 V2.0.0 / Download**](https://github.com/albertoBradish/Librarian-StS2/releases/tag/v2.0.0) · [Steam 创意工坊 / Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3801958367) · [更新说明 / Patch notes](RELEASE_NOTES.txt) · [反馈 / Issues](https://github.com/albertoBradish/Librarian-StS2/issues/new/choose)

<p align="center"><img src="assets/librarian-avatar.png" alt="图书管理员 / Librarian" width="200"></p>

《杀戮尖塔 2》原创角色。操控一本浮空的魔法书，轮换烈焰、波涛和翠叶法球，决定何时注魔、锁定或结算。角色拥有 91 张卡牌、9 件遗物和 3 种药水。

V2.0.0 新增起始牌组练习战斗，重绘全部 91 张卡牌、衍生牌《修行笔记》和七张时间线插图。可在设置中切换经典版与重绘版。

Play as a floating spellbook in **Slay the Spire 2**. Rotate Fire, Tide and Growth Orbs and choose when to activate, lock or settle them. The Librarian has 91 cards, 9 relics and 3 potions. V2.0.0 adds a practice fight with the starting deck and new illustrations for every card, Study Notes and the seven timeline chapters. Choose classic or redrawn art in Settings.

## Install / 安装

**前置 / Required** · [RitsuLib 0.6.23+](https://steamcommunity.com/sharedfiles/filedetails/?id=3747602295)

工坊订阅会按游戏分支下载。手动安装时，从下表选一行下载 DLL 和 JSON，再下载[通用资源 Librarian.pck](https://github.com/albertoBradish/Librarian-StS2/releases/download/v2.0.0/Librarian.pck)。

Workshop selects your branch automatically. For a manual install, choose **one row** and download both files plus the shared [Librarian.pck](https://github.com/albertoBradish/Librarian-StS2/releases/download/v2.0.0/Librarian.pck).

| 游戏分支 / Game branch | 游戏版本 / Game | DLL | JSON |
| --- | --- | --- | --- |
| 正式版 public | 0.111.1 | [0.111.1-Librarian.dll](https://github.com/albertoBradish/Librarian-StS2/releases/download/v2.0.0/0.111.1-Librarian.dll) | [0.111.1-Librarian.json](https://github.com/albertoBradish/Librarian-StS2/releases/download/v2.0.0/0.111.1-Librarian.json) |
| 公开测试版 public-beta | 0.115.0 | [0.115.0-Librarian.dll](https://github.com/albertoBradish/Librarian-StS2/releases/download/v2.0.0/0.115.0-Librarian.dll) | [0.115.0-Librarian.json](https://github.com/albertoBradish/Librarian-StS2/releases/download/v2.0.0/0.115.0-Librarian.json) |

退出游戏，备份存档，将旧手动版移出 `mods`。去掉 DLL 和 JSON 文件名的版本前缀，把下列三个文件放进新的 `mods/Librarian/`。切换分支时同时更换 DLL 和 JSON。请勿同时启用手动版与工坊版。

Quit the game, back up your saves and move any old manual copy out of `mods`. Verify [SHA256SUMS.txt](https://github.com/albertoBradish/Librarian-StS2/releases/download/v2.0.0/SHA256SUMS.txt) before renaming. Remove the version prefix and hyphen from both files. Switch both together when changing branches. Use only one installation.

```text
mods/Librarian/
├── Librarian.dll
├── Librarian.json
└── Librarian.pck
```

支持简中、英、日、韩、西、法六种语言。正式版的模组偏好在本次运行有效。公开测试版支持保存偏好、外置翻译和日志导出。真实多客户端联机尚未完成验证。

Simplified Chinese, English, Japanese, Korean, Spanish and French are included. On public, preferences last for the current session. Public-beta supports persistent preferences, custom translations and log export. Multi-client play remains unverified.

[构建 / Build](BUILDING.md) · [翻译包 / Translations](TRANSLATIONS.md) · [版本记录 / History](RELEASE-BATCHES.md) · [文件校验 / Checksums](release-metadata.json) · [发版 / Releasing](RELEASING.md) · [参与反馈 / Contributing](CONTRIBUTING.md)

## A story in seven chapters / 七章原创时间线

七章中英故事随现有解锁进度逐步展开，搭配七张章节插图、原生多色文字强调与少量文字动效。从旧藏书馆中的沉睡，到独自整理散卷、研究药剂，浮空书体用自己的方式记录旅程。故事属于模组原创补叙；阅读章节不增加新的解锁要求。

Seven original chapters in Simplified Chinese and English unfold through the existing unlock progression. Seven illustrations, native colored emphasis and restrained text animation accompany a floating book's journey through scattered records and practical experiments. This is original mod fiction, with no additional chapter-unlock requirements.

<p align="center"><img src="src/Librarian.Mod/Librarian/images/timeline/redrawn/epoch-01.webp" alt="入馆：旧藏书馆中的浮空书体 / Entry: the floating book in an old archive" width="760"></p>

### Three elements, scattered scrolls / 三元素与散落书卷

烈焰、波涛、翠叶通过注魔、结算与锁定相互配合。锁定显示可选默认的红色负数回合、旧回合显示，或球心原值加下方回合；显示方式不改变法球规则。

Activate, Settle and Lock Fire, Tide and Growth Orbs. Choose red negative lock turns, the old turn counter, or the original value with turns below. These display choices leave orb rules unchanged.

<p align="center"><img src="src/Librarian.Mod/Librarian/images/timeline/redrawn/epoch-03.webp" alt="随身藏品：散落书卷中的元素魔法 / Carried Collection: elemental magic from scattered scrolls" width="760"></p>

### Notes, experiments and choices / 笔记、实验与选择

药剂笔记以手与器物讲述故事。显示、声音和语言设置可从主页右上角的 RitsuLib 页面进入；恢复默认设置保留解锁与游玩进度。开始提示的“确定”仅关闭本次，选择“不再显示”才停止当前版本的自动提示。

Potion notes tell their story through hands and objects. Open Librarian's display, audio and language settings from RitsuLib at the top right of the main menu. Restoring defaults preserves unlock and play progress. “OK” closes the current introduction; “Don't show again” disables automatic introductions for that version.

<p align="center"><img src="src/Librarian.Mod/Librarian/images/timeline/redrawn/epoch-04.webp" alt="药剂笔记：分离双手试验药水 / Potion Notes: detached hands testing potions" width="760"></p>

## Feedback / 反馈

Use an [issue template](https://github.com/albertoBradish/Librarian-StS2/issues/new/choose)
and include game branch/build, mod and dependency versions, installation channel,
other mods, reproduction steps, expected/actual behavior, and screenshots/logs
where useful. Review logs for account names, save data and tokens before posting.

## 鸣谢 / Acknowledgments

<details>
<summary>简体中文</summary>

<p lang="zh-Hans">以下致谢名单不分先后：@XLZC，@Evolto，@shuyushuyu，@Wakazu，@Emily，@Xianyu，@Optics，@冬冬，@OrangePig，@Pengonut（The Flaw角色作者），@Quanthon，@hotwords123（Random Foreseer作者），@after.story，@yyqy，@Comic Chess(女王与知识恶魔角色作者）与所有游玩过，无论给出好评还是差评的大家，还有现在也许已经订阅游玩的你</p>

</details>

<details>
<summary>English</summary>

<p lang="en">My thanks, in no particular order, go to @XLZC, @Evolto, @shuyushuyu, @Wakazu, @Emily, @Xianyu, @Optics, @冬冬, @OrangePig, @Pengonut (creator of the character The Flaw), @Quanthon, @hotwords123 (creator of Random Foreseer), @after.story, @yyqy, and @Comic Chess (creator of the characters The Queen and Knowledge Demon). A heartfelt thank-you to everyone who has played and to everyone who left a review, positive or negative. And thank you for reading this far. Maybe you’re already subscribed and playing!</p>

</details>

<details>
<summary>日本語</summary>

<p lang="ja">順不同で、@XLZC、@Evolto、@shuyushuyu、@Wakazu、@Emily、@Xianyu、@Optics、@冬冬、@OrangePig、@Pengonut（キャラクター「The Flaw」の作者）、@Quanthon、@hotwords123（「Random Foreseer」の作者）、@after.story、@yyqy、@Comic Chess（キャラクター「The Queen」と「Knowledge Demon」の作者）に感謝します。遊んでくださった皆さん、好評・不評を問わずレビューを寄せてくださった皆さん、そしてここまで読んでくださったあなたにも、心から感謝しています。もしかすると、もうサブスクライブして遊んでくださっているかもしれませんね。</p>

</details>

<details>
<summary>한국어</summary>

<p lang="ko">순서와 관계없이 @XLZC, @Evolto, @shuyushuyu, @Wakazu, @Emily, @Xianyu, @Optics, @冬冬, @OrangePig, @Pengonut(The Flaw 캐릭터 제작자), @Quanthon, @hotwords123(Random Foreseer 제작자), @after.story, @yyqy, @Comic Chess(The Queen 및 Knowledge Demon 캐릭터 제작자)에게 감사드립니다. 플레이해 주신 모든 분, 긍정적이든 부정적이든 평가를 남겨 주신 모든 분께 진심으로 감사드립니다. 그리고 지금 이 글을 읽는 분께도 감사드립니다. 어쩌면 이미 구독하고 즐겨 주고 계실지도 모르겠네요!</p>

</details>

<details>
<summary>Español</summary>

<p lang="es">Mi agradecimiento, sin ningún orden en particular, a @XLZC, @Evolto, @shuyushuyu, @Wakazu, @Emily, @Xianyu, @Optics, @冬冬, @OrangePig, @Pengonut (creador del personaje The Flaw), @Quanthon, @hotwords123 (creador de Random Foreseer), @after.story, @yyqy y @Comic Chess (creador de los personajes The Queen y Knowledge Demon). Gracias de corazón a quienes han jugado y a quienes se han tomado el tiempo de dejar una reseña, positiva o negativa. Y gracias a ti por leer hasta aquí. ¡Quizá ya te hayas suscrito y estés jugando!</p>

</details>

<details>
<summary>Français</summary>

<p lang="fr">Je tiens à remercier, sans ordre particulier, @XLZC, @Evolto, @shuyushuyu, @Wakazu, @Emily, @Xianyu, @Optics, @冬冬, @OrangePig, @Pengonut (créateur du personnage The Flaw), @Quanthon, @hotwords123 (créateur de Random Foreseer), @after.story, @yyqy et @Comic Chess (créateur des personnages The Queen et Knowledge Demon). Merci du fond du cœur à toutes les personnes qui ont joué et à celles qui ont laissé un avis, positif ou négatif. Et merci à vous de m’avoir lu jusqu’ici. Peut-être êtes-vous déjà abonné au mod et en train d’y jouer !</p>

</details>

## License / 许可证

**Source-available, not open source.** Project-owned code, setting, writing and
artwork follow the [Librarian Personal Use and Original Content License](LICENSE).
Personal study/builds are permitted; unauthorized adaptation, redistribution,
commercial use and secondary monetization are prohibited. See [original asset
scope](ASSET-LICENSE.md). Upstream MIT portions retain their own permissions:
[notices](THIRD-PARTY-NOTICES.md), [license review](LICENSE-AUDIT.md).

源码公开可读，不代表开源或可自由二创。原创设定、美术、文案等未经书面许可不得
改编、再发布、商用或二次盈利。所有许可首先服从 Mega Crit 的模组政策，作者的
授权不能豁免官方禁止的盈利行为。
This is an unofficial community mod, not affiliated with or endorsed by Mega Crit.

开发与美术制作使用了 AI 辅助，内容由作者审阅并根据玩家反馈调整。
AI tools assisted programming and artwork production. The author reviews the content and revises it with player feedback.
