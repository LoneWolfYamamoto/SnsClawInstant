# SnS Clutch Claw Instant Uppercut (SnsClawInstant) 1.0.1

With Sword & Shield, pressing the clutch claw during a dodge starts the Clutch Claw Uppercut at once. The uppercut wind-up plays at x2 speed and the tenderize stabs after latching on at x1.5 (each can be set from x0.1 to x5).

## What it does

- With Sword & Shield, pressing the clutch claw during a dodge starts the Clutch Claw Uppercut the moment you press it. Normally it comes out about 0.43 s after the dodge starts.
- It works from the normal dodge, the forward dodge after an attack, the left and right dodges and the back dodge. A press earlier than 0.10 s into the dodge starts the uppercut at 0.10 s.
- The uppercut wind-up plays at x2 speed and the tenderize stabs after latching on at x1.5 (each can be set from x0.1 to x5). The wind-up is also sped up on uppercuts the game starts by itself (ones the mod did not start early). The dodge itself is not sped up.
- It only acts while your own hunter has Sword & Shield equipped.

## Requirements

- Monster Hunter: World: Iceborne (PC / Steam), game version 15.23 (build 421810).
- SharpPluginLoader 2.0.0 (https://github.com/Fexty12573/SharpPluginLoader) and the .NET 8 runtime. With another version of SharpPluginLoader some features may switch themselves off.

## Installation

1. Install SharpPluginLoader 2.0.0 first.
2. Extract the zip into the game folder (the folder that contains `MonsterHunterWorld.exe`), so that `nativePC\plugins\CSharp\SnsClawInstant\SnsClawInstant.dll` exists.
3. The config file `nativePC\plugins\CSharp\SnsClawInstant\SnsClawInstant.json` is created on the first start. Edit it while the game is closed.

## Usage

Press the clutch claw during a dodge as usual.

- Controller: the default button is `L2`.
- Keyboard / mouse: there is no default key. First, do the uppercut twice in a row the usual way (clutch claw during a dodge). If exactly one candidate input was pressed both times, the mod learns it, writes it to the config file and uses it from then on.
  - Only these inputs are candidates: mouse `Left`, `Right`, `Middle`, `XButton1`, `XButton2` and the keys `C`, `E`, `F`, `G`, `Q`, `R`, `T`, `V`, `X`, `Z`, `Tab`, `CapsLock`, `LeftShift`, `LeftControl`, `LeftAlt`.
  - If your clutch claw is on another key, or learning does not finish, write it in `ClawKeys` or `ClawMouseButtons` yourself.

## Settings

Action numbers are written as `"set:id"` (for example `"3:65"`) or as a range `"set:first-last"` (for example `"3:18-22"`); set 3 is the Sword & Shield action list.

| Setting | Default | Description |
|---|---|---|
| `Name` | `"SnsClawInstant"` | Config name. Do not change. |
| `Version` | `"1"` | SharpPluginLoader's config-format field, not the mod version. Do not change. |
| `Enabled` | `true` | `false` stops only the instant uppercut; the speed changes and AutoLearn keep working. |
| `ClawButtons` | `["L2"]` | Controller buttons that count as the clutch claw, in PS4 style (`L2`, `R1`, ...). `[]` = no controller input. |
| `ClawKeys` | `[]` | Keyboard keys that count as the clutch claw (SharpPluginLoader key names: `C`, `Q`, `LeftShift`, `LeftControl`, ...). |
| `ClawMouseButtons` | `[]` | Mouse buttons that count as the clutch claw: `Left`, `Right`, `Middle`, `XButton1` (back), `XButton2` (forward). |
| `AutoLearn` | `true` | While `ClawKeys` and `ClawMouseButtons` are both empty, learn the clutch-claw key or mouse button from the candidates (see Usage) and save it to the config. Learning stops once either list has an entry, or with `false`. |
| `LearnNeeded` | `2` | How many uppercuts in a row, started by the game, must show the same single candidate before it is learned. Minimum `1`. |
| `AllowFrom` | `["3:18-22"]` | Actions during which a clutch-claw press starts the uppercut (by default the dodges listed in What it does). Adding `"3:94"` (the end of the dodge) also allows it there, but then the clutch claw competes with the slinger. Slinger aiming and the uppercut itself are always excluded. |
| `MinDelay` | `0.1` | Seconds after the dodge starts before the uppercut may start. Lower = earlier, but less of the dodge (invulnerability and distance) is used. Negative values count as `0`. |
| `KeepEarlyPress` | `true` | A press before `MinDelay` is kept, and the uppercut starts when `MinDelay` is reached. `false` = too-early presses do nothing. |
| `UpperAction` | `"3:65"` | The action that is started (the Clutch Claw Uppercut). It must be a single action in set 0-3; anything else is ignored with a warning and `"3:65"` is used. |
| `WriteLog` | `false` | `true` = write this mod's own log file (a new `logs\SnsClawInstant_<date>_<time>.log` in the plugin folder on each game start) with the actions around dodges and uppercuts. It never contains raw key, mouse or pad input. `false` = no log file and no `logs` folder. |
| `LogAllActions` | `false` | With `WriteLog` on, also log every action of your hunter while Sword & Shield is out. |
| `WindupSpeed` | `2.0` | Speed multiplier for the uppercut wind-up. Below `1` slows it down; if slowed too much, it goes back to normal speed partway through (`WindupMaxFrames`). `1`, values below `0.1` and values above `5` leave the speed unchanged. If you raise it and the claw often misses, try a lower value. |
| `WindupActions` | `["3:65"]` | Actions sped up by `WindupSpeed`. `"3:66"` (the claw shot) can be added. Dodges are never sped up. |
| `WindupMaxFrames` | `120` | Safety limit: the wind-up speed goes back to normal after this many frames even if no other action has started. Minimum `1`. |
| `TenderizeSpeed` | `1.5` | Speed multiplier for the tenderize stabs. Same range as `WindupSpeed`; if slowed too much, it goes back to normal speed partway through (`TenderizeMaxSeconds`). Values far above `2.5` make it only a little shorter. |
| `TenderizeActions` | `["3:42"]` | Actions sped up by `TenderizeSpeed`. Dodges are never sped up. |
| `TenderizeMaxSeconds` | `6.0` | Safety limit: the tenderize speed goes back to normal after this many seconds even if no other action has started. Minimum `0.5`. |
| `DefaultsVersion` | `3` | Internal marker written by the plugin. Do not change. |

## Multiplayer

- The mod works in multiplayer too and gives a clear advantage. It changes only your own hunter's actions and speed, and does nothing to other players' hunters.
- There is no setting that turns it off only online. To turn it off completely, set `Enabled` and `AutoLearn` to `false` and `WindupSpeed` and `TenderizeSpeed` to `1`.

## Known issues

- Each listed key or button is checked on its own; bindings that need two inputs at once are not supported. With the controller default `L2`, just aiming the slinger with L2 during a dodge can start an uppercut. If that is a problem, set `ClawButtons` to `[]` (the speed changes keep working).
- Moving into the uppercut during the dodge's invulnerable frames gives up the rest of the dodge: you are easier to hit and travel a shorter distance.
- Pressing near the end of a dodge (about 0.59 s or later) can coincide with the game's own switch to the end of the dodge, so the uppercut may not come out.
- If your clutch claw is on a key that is not a candidate, and in two uppercuts in a row from a dodge you happened to press the same other candidate both times (for example mouse `Left`, often used for attacks), that input is learned as the clutch claw. After that, pressing it during a dodge starts the uppercut. Check the learned input in `SnsClawInstant.json` and correct it if it is wrong.

## Works well with

- SnsQuickGuard (start a guard at once, even in the middle of an attack or a dodge): during a dodge you can go straight into either a guard or the uppercut. If you press both at almost the same time, the later press wins.
- The author's other Sword & Shield mods also work together with it: SnsBurstFirst (the slinger starts in Slinger Burst mode), SnsNoMount (your attacks no longer build up mount) and SnsLongReach (attack hitboxes reach further). Their default keys do not overlap.

## Compatibility

- Sword & Shield moveset mods that replace `wp01_action.fsm`: this mod changes no game file, so it can be used with them as long as the Sword & Shield action numbers keep their meaning.

## Uninstallation

Close the game and delete the folder `nativePC\plugins\CSharp\SnsClawInstant`.

## Disclaimer

- This is an unofficial mod. It is not affiliated with Capcom or Nexus Mods. Monster Hunter is a trademark of Capcom Co., Ltd.
- The mod reads and writes values in the game's memory while the game runs. Back up your save data and use it at your own risk.
- The software is provided "as is", without warranty of any kind (see `LICENSE`). The author is not responsible for any damage resulting from its use.

## Credits

- SharpPluginLoader by Fexty (MIT License): https://github.com/Fexty12573/SharpPluginLoader
- Swift SnS (Version 2) by Jipus: the Sword & Shield moveset mod used while making this mod. It is not included and not required.

## Building from source

1. Install the .NET 8 SDK.
2. Copy `SharpPluginLoader.Core.dll` from `<game>\nativePC\plugins\CSharp\Loader\` into a folder named `ref` next to `SnsClawInstant.csproj` (or pass the folder with `-p:SplRefDir=<folder>/`).
3. Run `dotnet build -c Release`. The plugin is written to `bin\Release\net8.0\SnsClawInstant.dll`.

## License

MIT License, Copyright (c) 2026 LoneWolfYamamoto. See `LICENSE` (`LICENSE.txt` in the zip).

Source: https://github.com/LoneWolfYamamoto/SnsClawInstant

## 日本語

**片手剣 回避からクラッチクローの昇竜を即発動**

片手剣で回避中にクラッチクローを押すと、その瞬間に昇竜が出ます。昇竜の振りかぶりを 2 倍速、しがみついた後の傷つけ攻撃を 1.5 倍速にします（どちらも 0.1〜5 倍で変更可）。

### 概要

- 片手剣で回避中にクラッチクローを押すと、押した瞬間に昇竜が出ます。通常は回避開始から約 0.43 秒後に出ます。
- 対象は通常の回避、攻撃後の前方回避、左右回避、後方回避です。回避開始から 0.10 秒より前に押したときは、0.10 秒の時点で出します。
- 昇竜の振りかぶりを 2 倍速、しがみついた後の傷つけ攻撃を 1.5 倍速にします（どちらも 0.1〜5 倍で変更可）。振りかぶりは、ゲームが自分で出した昇竜（MOD が早めなかったもの）でも速くなります。回避そのものは速くしません。
- 動くのは、自分のハンターが片手剣を持っているときだけです。

### 使い方

回避中に、いつもどおりクラッチクローを押します。

- パッド：初期キーは `L2` です。
- キーボード・マウス：初期キーはありません。最初に、いつもどおり回避中のクラッチクローで昇竜を 2 回出してください。2 回とも押していた候補が 1 つだけなら、それを覚えて設定ファイルに書き、以後はそれで動きます。
  - 覚える候補は、マウス `Left` `Right` `Middle` `XButton1` `XButton2` と、キー `C` `E` `F` `G` `Q` `R` `T` `V` `X` `Z` `Tab` `CapsLock` `LeftShift` `LeftControl` `LeftAlt` だけです。
  - クラッチクローをこれ以外のキーに割り当てているときや、なかなか覚えないときは、`ClawKeys` か `ClawMouseButtons` に直接書いてください。

### 主な設定

- `Enabled`（初期値 `true`）：`false` にすると昇竜の即発動だけ止まり、速さの変更とキーの自動学習は残ります。
- `ClawButtons`（初期値 `["L2"]`）：クラッチクローとして見るパッドのボタンで、`L2`、`R1` のように PS4 の表記で書きます。`[]` にするとパッドの入力を見ません。
- `ClawKeys`、`ClawMouseButtons`（初期値はどちらも `[]`）：クラッチクローとして見るキーとマウスボタンです。どちらかに書くか、`AutoLearn`（初期値 `true`）を `false` にすると、キーを自動で覚えなくなります。
- `WindupSpeed`（初期値 `2.0`）：振りかぶりの速さの倍率です。`1`、0.1 未満、5 より大きい値では速さを変えません。1 より小さくすると遅くなります（遅くしすぎると、途中でふつうの速さに戻ります）。上げて爪がよく外れるなら、下げてみてください。
- `TenderizeSpeed`（初期値 `1.5`）：傷つけ攻撃の速さの倍率です。`1`、0.1 未満、5 より大きい値では速さを変えません。1 より小さくすると遅くなります（遅くしすぎると、途中でふつうの速さに戻ります）。2.5 倍よりずっと上げても、あまり短くなりません。

全設定は上の英語の Settings の表にあります。

### マルチプレイ

- マルチプレイでも動き、はっきり有利になります。変わるのは自分のハンターの動作と速さだけで、ほかの人のハンターには何もしません。
- オンラインのときだけ止める設定はありません。完全に止めるには、`Enabled` と `AutoLearn` を `false`、`WindupSpeed` と `TenderizeSpeed` を `1` にします。

### 注意点

- キーやボタンは 1 つずつ見ていて、同時押しの割り当てには対応していません。パッドの初期値 `L2` のままだと、回避中に L2 でスリンガーを構えただけで昇竜が出ることがあります。困るときは `ClawButtons` を `[]` にしてください（速さの変更は残ります）。
- 回避の無敵時間中に昇竜へ移ると、残りの回避を捨てることになり、被弾しやすく、移動距離も短くなります。
- 回避の終わりごろ（開始から約 0.59 秒以降）に押すと、ゲームの回避終わりへの切り替えと重なり、昇竜が出ないことがあります。
- クラッチクローを候補にないキーに割り当てていると、回避から続けて 2 回昇竜を出したとき、その両方でたまたま同じ別の候補（例：攻撃によく使うマウス `Left`）を押していた場合に、それをクラッチクローとして覚えます。以後は回避中にそれを押すだけで昇竜が出ます。覚えたキーは `SnsClawInstant.json` で確かめ、違っていたら直してください。

### おすすめの組み合わせ

- SnsQuickGuard（攻撃や回避の最中でもすぐガードに移る）：回避中に、ガードと昇竜のどちらもすぐ出せます。ほぼ同時に押すと、後に押したほうが優先されます。
- 同じ作者のほかの片手剣の MOD（SnsBurstFirst、SnsNoMount、SnsLongReach）とも一緒に使えます。初期キーも重なりません。

### 他の MOD との併用

- 片手剣のモーション MOD（`wp01_action.fsm` を置き換えるもの）：片手剣の動作の番号の意味が変わらないものなら、一緒に使えます。

### クレジット

- SharpPluginLoader（Fexty、MIT License）：https://github.com/Fexty12573/SharpPluginLoader
- Swift SnS (Version 2)（Jipus）：開発に使った片手剣のモーション MOD です。同梱しておらず、必須ではありません。

### 必要なもの

- Monster Hunter: World: Iceborne（PC / Steam）ver. 15.23（build 421810）
- SharpPluginLoader 2.0.0（https://github.com/Fexty12573/SharpPluginLoader）と .NET 8 ランタイム。ほかの版では一部の機能が止まることがあります。

### 導入

- SharpPluginLoader 2.0.0 を先に導入します。
- zip をゲームフォルダ（`MonsterHunterWorld.exe` のある場所）に展開し、`nativePC\plugins\CSharp\SnsClawInstant\SnsClawInstant.dll` の位置に置かれるようにします。
- 設定ファイル `nativePC\plugins\CSharp\SnsClawInstant\SnsClawInstant.json` は初回起動時に作られます。編集はゲームを閉じてから行ってください。

### 削除

- ゲームを閉じて `nativePC\plugins\CSharp\SnsClawInstant` フォルダを削除します。

### 注意

- 非公式の MOD です。Capcom および Nexus Mods とは関係ありません。Monster Hunter は株式会社カプコンの商標です。
- ゲームの実行中にメモリ上の値を読み書きします。セーブデータのバックアップを取り、自己責任でお使いください。
- 無保証です。使用によって生じた損害について、作者は責任を負いません。

### ライセンス

- MIT License（Copyright (c) 2026 LoneWolfYamamoto）。ソース：https://github.com/LoneWolfYamamoto/SnsClawInstant
