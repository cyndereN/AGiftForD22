# A Gift for D22

《解忧录音室》是一款第一人称声音探索游戏。你带着一台录音机，走过唱片店、胡同和 D22，帮三个留在记忆里的人完成心愿。

A first-person game about listening. Carry a recorder through a record shop, a hutong and D22 to help three people fulfil a wish.

## 这是什么

D22 是北京五道口一间 2012 年歇业的小酒吧，也是当年地下乐队过夜的地方。这支游戏不把那条街做成博物馆，而是让你走进三间被声音记住的房间：唱片店、胡同、Livehouse。

主菜单选「开始」，听完老头的委托就进唱片店。「旧海报」里可以拼回演出海报，读一读 D22 的往事。

### 怎么玩

用 WASD 走动，点击画面后移动鼠标环顾。按 V 进入暗影，靠近声源并对准它，按住 R 录满 3 秒。一次只录一段，完成或中断后松开 R。按 E 交谈或行动，Tab 查看心愿纸条，Esc 关闭面板或暂停。暂停时可分别调整总音量和背景音乐。

1. **唱片店。** 替店主看一会儿店。录下倒酒声，在柜台边按 1 给他倒一杯。听见有人叫「老板」就回头看看。
2. **胡同。** 读门上的便条，录下蛐蛐、磨刀和鸽哨。回板凳旁放给小满听。听推窗声，看她转向哪扇窗。对准窗户按 E，再回头看看小满。想重听时，在暗影里对着她按 E。
3. **Livehouse。** 听完鼓手的请求，录下三件乐器，给他留一个台下的位置，再上台起拍。
4. **演出。** 回票根旁和鼓手一起听演出。按 Tab 可以随时加入演奏或回到观众模式。曲终对白自动推进，也可点击「继续」。音乐在致谢时恢复，字幕滚完后自动回到菜单。

录音机的红灯亮起时，磁带开始转动。录满后，对应的数字槽会亮起。右上角显示本章录音数，按 Tab 或在鼠标解锁时点击「心愿纸条」，可以查看还缺哪些声音和下一步要做的事。

暗影里，没录过的声源由青色光点勾出轮廓。按住 R，实体从下往上显现。提前松开或失去目标会退回点云。录满后，回到普通视野也能看到复原的物件。鸽子在录音前后都会扇翅、滑翔和转弯。

每录好一段，暗影里就会多一点颜色。人物对白用字幕呈现，戴耳机更容易辨认窗闩、碗筷和鼓棒声的方向。

跳关只用于调试。正常游玩时，完成当前心愿后才能前往下一站。

## What it is

D22 was a small bar in Beijing's Wudaokou. It closed in 2012, and it was where the underground bands stayed until morning. This game does not turn that street into a museum. It lets you walk three rooms that the sound still remembers: a record shop, a hutong, and a livehouse.

Start takes you to the record shop after a short request. The old poster on the main menu opens an optional puzzle and a brief history of D22.

### How it plays

Walk with WASD and click the scene to look around. Press V to see the echoes. Aim at a sound and hold R for three seconds. Release R after each take. Press E to interact, Tab to check the wish, and Esc to close a panel or pause. The pause menu has separate master and music controls.

1. **Record shop.** Mind the shop for a few minutes. Record the pour and press 1 at the counter to serve the owner. Turn around when someone calls you “boss.”
2. **Hutong.** Read the note and record the cricket, the sharpener and the pigeon whistle. Play them back by Xiaoman's bench. Listen for the sliding window and follow her gaze. Press E facing the window, then look back at Xiaoman. To replay the call, face her in echo vision and press E.
3. **Livehouse.** Record three instruments, save the drummer a place in the crowd and count the band in.
4. **Performance.** Return to the ticket stub and listen with the drummer. Tab lets you join in or go back to listening. The closing lines advance automatically. Music resumes during the credits, then the game returns to the menu.

The recorder's red light comes on as the reels turn. When the take is complete, its numbered slot lights up. The counter at the top right tracks the current chapter. Press Tab or click the note with the cursor unlocked to check missing sounds and the next step.

In echo vision, unrecorded sounds appear as blue points. Hold R to reveal the object from the bottom up. An interrupted take returns it to points. A completed take keeps it visible in normal vision. The pigeons keep flying throughout.

Each recording brings a little colour back to echo vision. Dialogue appears in subtitles. Headphones help you locate the window latch, dishes and drumsticks by ear.

Chapter skips are for debugging. Complete the wish to move on.

## 局部点云

七组声源的点云从对应模型表面采样，保存在 `assets/D22/Art/Resources/D22Clouds`。替换模型后，检查 `D22CloudBake.cs` 中的资源路径与节点名，在 Unity 中执行 **D22 → Game → Bake Sound Clouds**。鸽子使用原模型的局部坐标和肩部位置，更换模型时也需校准 `D22PigeonFlock` 与 `D22Sweep.hlsl`。

唱片店、胡同和 Livehouse 探索使用实体场景。只有终章 `D22_Performance` 使用整场 3DGS 扫描，依赖 `assets/D22/Scans/performance` 和 Gaussian Splatting 渲染包。开发者漫游中的「演出」可直接预览终章。

每个声源只读取自身的音频输出。减少晃动时保留亮度变化，关闭点的漂移。无声时仍可按录音进度完成复原。

## 游玩界面字体

游戏内的心愿纸条、对白与录音提示使用仓库自带的 [Noto Sans SC](assets/D22/UI/Fonts/OFL.txt) 中等字重子集。新增台词或界面用字后，用装有 `fonttools==4.59.1` 的 Python 3 环境运行 `python scripts/build_field_font.py` 重新生成。平时打开 Unity 无需执行这一步。

## 打开工程

仓库根目录就是 Unity 工程。用 Unity **6000.6.4f1** 打开。版本写在 `ProjectSettings/ProjectVersion.txt`。唯一保留的分支是 `main`。

```sh
git lfs install
git clone git@github.com:cyndereN/AGiftForD22.git
cd AGiftForD22
git lfs pull
git lfs fsck
```

已经克隆过的话：

```sh
git fetch origin
git switch main
git pull --ff-only
git lfs pull
```

如果模型或贴图打开后是以 `version https://git-lfs.github.com/spec/v1` 开头的文本，先再跑一次 `git lfs pull`，然后再开 Unity。

菜单 **D22 > Build > Windows x64** 或 **D22 > Build > macOS**。成品在 `builds/`，不进 Git。Windows 构建要连同 `builds/Windows` 里的 `_Data` 和 DLL 一起交出去，单个 exe 不能运行。

构建失败时保留 Console 里的第一条报错，并记下 Unity 版本和 `git lfs fsck` 是否通过。后面的报错常常只是第一条的后果。

从 Blender 更新 Livehouse 的说明在 `scripts/unity/README.md`。当前导出源是：

- Livehouse：`blender/source/D22_Balanced_Lighting_v18.blend`
- 唱片店：`blender/source/D22_RecordShop_v4_MeshyOnly.blend`
- 胡同：`blender/source/D22_HutongOutdoor_v4_LivedIn.blend`

Unity 里用 **D22 > Publish > Record Shop V4 Meshy Only** 和 **D22 > Publish > Update Art From Blender** 把导出写回正式场景。

## Open the project

The repository root is the Unity project. Open it in Unity **6000.6.4f1**. The version is recorded in `ProjectSettings/ProjectVersion.txt`. `main` is the only branch.

```sh
git lfs install
git clone git@github.com:cyndereN/AGiftForD22.git
cd AGiftForD22
git lfs pull
git lfs fsck
```

If you already have a clone:

```sh
git fetch origin
git switch main
git pull --ff-only
git lfs pull
```

An LFS model or texture must be a real binary. If it opens as text beginning with `version https://git-lfs.github.com/spec/v1`, run `git lfs pull` again before opening Unity.

Use **D22 > Build > Windows x64** or **D22 > Build > macOS**. Output goes to `builds/` and is ignored by Git. A Windows build needs the whole `builds/Windows` folder, including the `_Data` directory and the DLLs. The `.exe` alone is not a game.

When a build fails, keep the first Console error, the Unity version, and whether `git lfs fsck` passed. Later errors are usually fallout from the first one.

Livehouse export notes are in `scripts/unity/README.md`. The Blender files that still match the game are:

- Livehouse: `blender/source/D22_Balanced_Lighting_v18.blend`
- Record shop: `blender/source/D22_RecordShop_v4_MeshyOnly.blend`
- Hutong: `blender/source/D22_HutongOutdoor_v4_LivedIn.blend`

In Unity, **D22 > Publish > Record Shop V4 Meshy Only** and **D22 > Publish > Update Art From Blender** write those exports back into the scenes the game loads.
