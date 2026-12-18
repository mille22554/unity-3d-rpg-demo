# Unity 3D 動作 RPG Demo

一個以 **Unity 6（6000.0.58f2）+ URP** 製作的第三人稱 3D 動作 RPG 求職作品集 Demo：單一競技場、三連擊、閃避無敵幀、Q 旋風斬、8 隻敵人分波生成、Victory / Defeat 與重開流程。

> 🎮 **試玩**：到 [Releases](../../releases) 下載 `RPGDemo-Windows.zip`，解壓執行 `RPGDemo.exe`（操作見下方玩法表）
>
> 📊 **Profiler 截圖**：`[待補：Docs/profiler_screenshot.png，於互動 Editor 的 Profiler 視窗擷取]`

![開場](Docs/screenshot_intro.png)
![戰鬥](Docs/screenshot_combat.png)
![技能](Docs/screenshot_skill.png)

---

## English Summary

A compact third-person action RPG demo built with **Unity 6 (6000.0.58f2) + URP**, intended as a job-portfolio piece. Features a single 30×30 m walled arena, a 3-hit melee combo with 0.25 s input buffering and soft auto-aim, a dodge roll with full i-frames (0.35 s) and a 0.8 s cooldown, a Q whirlwind skill (3 m radius, 25 damage, 6 s cooldown), one enemy type (Barbarian) driven by an enum state machine with 8 total spawns (max 3 alive) from a 3-object pool, hit-flash via `MaterialPropertyBlock`, pooled hit sparks, procedural AudioManager (8 `AudioSource` pool, `PlayOneShot`), a 3-second programmatic intro orbit camera with any-key skip, an English TMP HUD, and Victory/Defeat flow with full scene reload. All assets are CC0 (KayKit + Kenney + SpritePilot). Performance was measured headlessly with `ProfilerRecorder` (see [效能數據](#效能數據profiler)); Play Mode smoke tests live in `Assets/Editor/Tests/`.

---

## 玩法與操作

| 按鍵 | 動作 |
|---|---|
| `W` `A` `S` `D` | 相機相對移動（5.5 m/s，平滑轉向） |
| 滑鼠移動 | 軌道相機（距離 10 m、FOV 55、預設俯角 25°、俯仰 -20°～60°；Cinemachine Deoccluder 避免牆柱遮擋鏡頭） |
| 滑鼠左鍵 | 三連擊（傷害 10 / 12 / 18，第三段擊退 4 m/s・0.2s；輸入緩衝 0.25s；判定幀後可用閃避或技能取消後搖） |
| `Shift` / `Space` | 閃避（12 m/s・0.35s・全程無敵幀・結束後冷卻 0.8s；判定幀前不可用於取消攻擊） |
| `Q` | 旋風斬（施放後 0.25s 單次結算；半徑 3m・傷害 25・擊退 6 m/s・0.25s；鎖移動 0.8s；冷卻 6s；粒子環 + 鏡頭震動） |
| `R` | Victory / Defeat 畫面重新開始（或點擊 Restart 按鈕） |
| 任意鍵 | 跳過 3 秒開場鏡頭 |
| `Esc` / `P` | 暫停／繼續（暫停選單：Resume / Restart，期間 `Time.timeScale=0` 並解鎖游標；Victory / Defeat / 開場不可暫停） |

流程：開場鏡頭（3s，可跳過）→ 戰鬥（共 8 隻敵人，同時最多 3 隻，可隨時 Esc/P 暫停）→ 擊殺 8 隻 Victory／玩家 HP 歸零 Defeat → 重開（整場景重載）。

---

## 技術重點

- **敵人 AI 狀態機**：`Spawn → Chase → Windup(0.6s，材質紅橘脈動提示) → Attack(前方 1.0m 球心、半徑 1.4m、傷害 10) → Recover(0.8s) → 冷卻(1.2s)`，外掛 `HitStun(0.3s，可打斷 Windup 並使冷卻變 0.6s)` 與 `Dead`；enum + switch，無行為樹。
- **物件池**：`EnemySpawner` 預建 3 隻 `Enemy` 池，死亡 1 秒後回收＋補位（總生成上限 8、4 個生成點隨機不重複挑選未佔用點）；重用時完整重置 Health、CC、Animator（`Rebind` + `Spawn` trigger）、HitFlash、狀態機與擊退計時。命中特效同為池化（4 個 ParticleSystem 輪替）。戰鬥中不 `Instantiate` / `Destroy`。
- **Animation Event 判定**：三連擊 clip（`Melee_1H_Attack_Chop / Slice_Diagonal / Slice_Horizontal`，Animator speed 1.7×）以 `ModelImporterClipAnimation.events` 在 normalizedTime 0.4 植入 `OnHitFrame`，由 `PlayerAnimationEvents` 轉發 `PlayerCombat.OnHitFrame()`；事件時間隨播放速度同步縮放。敵人命中則由 AI 計時（Attack 動畫調速 0.711 對齊前搖 0.6s 的命中幀）。
- **輸入緩衝與連擊**：按鍵先記錄時間戳，上一段結束前 ≤0.25s 內按鍵自動接段；結束後 0.15s 寬限內未接續則索引歸零；每段攻擊以程式推 CharacterController 小踏步 0.3m。
- **軟性索敵**：每段攻擊起手在 3m、前方 60° 扇形內找最近存活敵人面向它；否則面向輸入方向或維持原朝向。
- **閃避取消 / 無敵幀**：`PlayerController.IsDodgeReady` 在 `MovementLocked` 時僅於 `PlayerCombat.CanDodgeCancel`（判定幀之後）放行；閃避全程 `Health.Invulnerable=true`，敵人攻擊命中時 `TakeDamage` 會回傳 false。
- **Cinemachine 3.x**：`CinemachineCamera` + `CinemachineOrbitalFollow`（Sphere，半徑 10，垂直 -20°～60°，預設俯角 25°，FOV 55）+ `CinemachineRotationComposer` + `CinemachineDeoccluder`（AvoidObstacles 開啟、CameraRadius 0.2、Damping 0.45／0.2；牆、柱與地板會將鏡頭拉近避免遮擋）；`ThirdPersonCamera` 直接改寫軌道軸（水平軸 wrap 到 ±180°）。技能鏡頭震動用 `CinemachineImpulseSource`（Uniform/Recoil）＋ `CinemachineImpulseListener`。
- **受擊閃白（MPB）**：`HitFlash` 用 `MaterialPropertyBlock` 設 `_EmissionColor`（不複製材質）；0.08s 白色閃白覆蓋 Windup 脈動，結束還原基底（脈動或黑色），不殘留；玩家與敵人共用。
- **NonAlloc 查詢**：命中/技能/軟性索敵/敵人攻擊/分離推開全部用 `Physics.OverlapSphereNonAlloc` + 預配置 buffer / 集合重用；HUD 冷卻秒數字串預先配置；HUD 只在數值變動時更新文字。
- **流程與游標**：`GameManager` 管理 `Intro → Playing → Victory / Defeat`、暫停（Esc/P，`Time.timeScale=0`、解鎖游標、Resume/Restart 按鈕）、游標鎖定、擊殺計數、R / 按鈕重開（`SceneManager.LoadScene`；全專案無 `DontDestroyOnLoad`）。畫面使用淺藍灰天空與同色霧效；HUD 為矩形框線風格（白邊框＋深底、TMP 描邊）確保亮背景可讀；玩家右手（`handslot.r`）掛 `sword_1handed`、敵人右手掛 `axe_2handed`，隨骨架動畫跟隨。
- **報表/流程工具**：開場鏡頭與 HUD 皆由 Editor 腳本可重現建立（`Assets/Editor/*SceneBuilder.cs`、`HudSetup.cs`、`FeedbackSetup.cs`、`EnemySetup.cs`），場景 `Assets/Scenes/Arena.unity`。

---

## 程式架構

```
                       ┌───────────────┐
                       │  GameManager  │  Phase(Intro/Playing/Victory/Defeat), Kills, 游標, 重開
                       └──┬────┬────┬──┘
        OnDied/InputLocked│    │    │ OnVictory/OnDefeat/OnKillsChanged
                          ▼    ▼    ▼
 ┌──────────────┐  lock  ┌──────────┐   ┌─────────────┐   ┌─────────────┐
 │ PlayerController│◄───│ HUD      │   │ AudioManager│   │ EnemySpawner│
 │ 移動/轉向/閃避   │    └──────────┘   │ 8xSource 池  │   │ 池(3)/8 總數  │
 └───┬─────┬────┘          ▲           └──────▲──────┘   └──────┬──────┘
     │     │ combat        │ Health/Combat        │音效事件        │ spawn / NotifyEnemyDied
     ▼     ▼               │                      │               ▼
 ┌────────────┐      ┌─────────┐          ┌──────────────┐  ┌────────────┐
 │ GameInput  │─────►│PlayerCombat│       │HitSparkPool  │  │  EnemyAI   │
 │ 6 Actions  │      │連擊/緩衝/技能│        │ 4 PS 輪替    │  │ 狀態機/擊退  │
 └────────────┘      └────┬────┘          └──────────────┘  └─────┬──────┘
                          │ TakeDamage                          │ TakeDamage
                          ▼                                     ▼
                     ┌──────────┐  IDamageable / 事件  ┌──────────┐
                     │  Health  │◄────────────────────│  Health  │ (敵人)
                     └──────────┘                     └──────────┘
  CinemachineBrain + CinemachineCamera(OrbitalFollow/RotationComposer/ImpulseListener)
  IntroCamera ──(3s 環繞 / 任意鍵跳過 / 0.6s 收斂)──► Main Camera
  ThirdPersonCamera 讀 GameInput.Look 驅動 OrbitalFollow 軸
```

- `Health + IDamageable`：血量、無敵旗標、擊退資訊（`LastKnockbackDirection/Force/Duration`）、`OnHealthChanged/OnDamaged/OnDied`；玩家與敵人共用。
- `GameInput`：包裝 `Assets/Settings/GameControls.inputactions`（Move / Look / Attack / Dodge / Skill / Restart），另提供任意鍵、Esc、左鍵、游標鎖定攻擊閘門。
- `HitFlash`：MaterialPropertyBlock 發光控制；`AudioManager`：音效群組＋8 source 池；`HUD`：血條 fill、技能 Radial360 冷卻 fill＋秒數、擊殺計數、開場提示、結束畫面。
- 所有可調數值（傷害、速度、冷卻、距離、半徑、擊退、音高/音量…）皆 `[SerializeField]` 暴露於 Inspector。

---

## 效能數據（Profiler）

`Assets/Editor/Tests/PlayModeProfiler.cs` 以批次 Play Mode 執行：5 秒待機 baseline（敵人 AI 停用）＋ 25 秒自駕戰鬥（每 1.1s 攻擊、技能就緒即放、每 2.3s 閃避、補血維持 3 隻敵人同時存活），以 `ProfilerRecorder`（`GC Allocated In Frame`、`Draw Calls Count`、`SetPass Calls Count`、`Batches Count`、`Main Thread`）取樣。

| 項目 | BASELINE（5s 待機） | COMBAT（25s 戰鬥） |
|---|---|---|
| 取樣 frames | 5,600 | 44,816 |
| 平均幀時間 | 0.87 ms | 0.56 ms |
| avg FPS（batchmode 不限幀） | 1150 | 1793 |
| GC Alloc / frame | 9,052 B | 8,615 B |
| DrawCalls / SetPass / Batches（recorder） | 0 / 0 / 0 | 0 / 0 / 0 |
| Main Thread（last） | — | 0.51 ms |
| 同時存活敵人 | — | 3（kills 0，自駕補血維持戰鬥） |

- **GC 解讀**：待機 baseline 的 ~9 KB/frame 來自批次模式 Editor 迴圈本身；戰鬥平均值（8.6 KB）**低於** baseline、差異在噪音內 → 戰鬥邏輯沒有持續 GC 配置（NonAlloc 查詢、集合重用、HUD 冷卻字串預先配置；事件字串僅在血量/擊殺變動時更新）。
- **DrawCall 限制**：`-batchmode` 無 Game View 渲染，URP 不進行畫面繪製（手動 `Camera.Render()` 探測 1,162 次同樣為 0），因此 headless 無法量測實際 DrawCall。改附戰鬥中 active Renderer 統計：MeshRenderer 107（104 個 static-batched 競技場件 + 3 把斧頭）、SkinnedMeshRenderer 30（Knight 9 + 3 敵人 × 7）、ParticleSystemRenderer 5。實際 DrawCall 與 Profiler 視窗截圖請在互動 Editor 取得（本 README 上方佔位）。
- 批次模式 FPS 不受 vsync 限制，僅供比較相對開銷；目標為 Windows 60 FPS（本機 RTX 3060 + 32GB RAM）。

---

## 素材來源與授權

**所有 3D 模型、骨架動畫與音效皆為第三方免費 CC0 素材，非本人自製**；原始授權檔隨素材放在 `Assets/ThirdParty/**/LICENSE_*.txt`。

| 用途 | 素材 | 作者 / 來源 | 授權 | 本專案使用的檔案（`Assets/ThirdParty/`） |
|---|---|---|---|---|
| 玩家角色 | KayKit Adventurers 2.0 FREE | Kay Lousberg — https://kaylousberg.itch.io/kaykit-adventurers | **CC0** | `KayKit/Adventurers/Characters/Knight.fbx`、`knight_texture.png`、`Props/sword_1handed.fbx`、`shield_round.fbx` |
| 敵人角色 | KayKit Adventurers 2.0 FREE | Kay Lousberg — 同上 | **CC0** | `Barbarian.fbx`、`barbarian_texture.png`、`Props/axe_2handed.fbx`（材質另以 `Assets/Art/Mat_BarbarianRed.mat` 紅色化） |
| 角色動畫 | KayKit Character Animations 1.1 | Kay Lousberg — https://kaylousberg.itch.io/kaykit-character-animations | **CC0** | `KayKit/Animations/Rig_Medium_General.fbx`、`_MovementBasic.fbx`、`_MovementAdvanced.fbx`、`_CombatMelee.fbx`（Idle/Run/Dodge×4/Hit/Death/Spawn/三連擊/旋風斬等 clips） |
| 競技場 | Kenney Modular Dungeon Kit 1.0 | Kenney — https://kenney.nl/assets/modular-dungeon-kit | **CC0** | `Kenney/ModularDungeon/`：`template-floor`、`template-floor-detail`、`template-wall`、`template-wall-detail-a`、`template-corner`、`template-detail`、`colormap.png` |
| 音效（RPG） | Kenney RPG Audio | Kenney — https://kenney.nl/assets/rpg-audio | **CC0** | `Kenney/Audio/`：`handleCoins.ogg`（Victory）、`chop.ogg`（Defeat）、`metalClick.ogg`（UI 點擊） |
| 音效（Impact） | Kenney Impact Sounds | Kenney — https://kenney.nl/assets/impact-sounds | **CC0** | `Kenney/Audio/`：`impactGeneric_light_000..003.ogg`（敵人死亡） |
| 戰鬥音效 | SpritePilot Sound Effects Pack: Combat | SpritePilot — https://spritepilot.com/free-game-assets/sound-effects/combat | **CC0**（LICENSE.txt 隨素材） | `SpritePilot/Combat/`：`sword-swing.ogg`（揮擊 pitch 0.95–1.08、技能 pitch 0.75）、`armor-hit.ogg`（命中主；玩家受擊 pitch 0.78–0.85）、`punch.ogg`（命中輔；玩家受擊同時疊加 pitch 0.85、音量 0.5） |

其他：UI 文字字型為 TextMeshPro 內建 Essential Resources（LiberationSans SDF，SIL OFL）；粒子特效、技能環、震動與 UI 皆為 Unity 內建系統自製。未使用 Mixamo（維持 repo 可公開）。

---

## Unity 版本與開啟方式

- **Unity 6000.0.58f2**（Unity 6.0 LTS，Windows）。repo 根目錄即 Unity 專案根目錄。
- 套件（`Packages/manifest.json`，由 Package Manager 對此編輯器解析）：URP 17.0.4（編輯器內建）、Cinemachine 3.1.8、Input System 1.14.2（`activeInputHandler` = Input System 新制）、uGUI/TextMeshPro 2.0.0、Test Framework 1.5.1、Visual Studio 整合。
- **開啟**：Unity Hub → Add project from disk 選此資料夾（或 CLI `Unity.exe -projectPath <repo>`）；開啟 `Assets/Scenes/Arena.unity` 按 Play。若 Hub 看不到 6000.0.58f2，直接用該版本 `Unity.exe` 指定 `-projectPath`。
- **專案結構**：`Assets/Scripts`（執行期程式）、`Assets/Editor`（場景/資產建構器、`BuildScript.cs`、`Tools/CaptureScreenshots.cs`）、`Assets/Editor/Tests`（Play Mode 煙霧測試）、`Assets/Animations`（Player/Enemy Animator Controller）、`Assets/Prefabs/Enemy.prefab`、`Assets/Art`（材質）、`Assets/ThirdParty`（CC0 素材）、`Docs/`（截圖）、`SPEC.md`（v1.1 規格）。
- **建置**：`Unity.exe -batchmode -quit -projectPath . -executeMethod BuildScript.BuildWindows -buildTarget StandaloneWindows64` → 輸出 `Builds/RPGDemo.exe`（`Builds/` 不進 repo）。

### Play Mode 煙霧測試

`Assets/Editor/Tests/` 內含以批次模式進入 Play Mode 的自動驗證腳本（不需手動操作），例如：

```
Unity.exe -batchmode -projectPath . -executeMethod PlayModeSmoke.RunStep3Smoke
Unity.exe -batchmode -projectPath . -executeMethod PlayModeSmoke6.RunStep6Combat        # 敵人 AI / 閃避 / 打斷 / 補位 / Defeat
Unity.exe -batchmode -projectPath . -executeMethod PlayModeSmoke6Victory.RunStep6Victory # 8 殺 Victory
Unity.exe -batchmode -projectPath . -executeMethod PlayModeSmoke7.RunStep7Smoke          # HUD / 開場 / 暫停 / 游標 / 重開
Unity.exe -batchmode -projectPath . -executeMethod PlayModeSmoke8.RunStep8Smoke          # 音效 / 閃白 / 粒子池
Unity.exe -batchmode -projectPath . -executeMethod PlayModeProfiler.Run                  # 30s Profiler
```

（`PlayModeSmoke` 覆蓋移動/相機/閃避無敵幀；三連擊 10/12/18 與技能半徑/擊退/冷卻/限制由步驟 4、5 的煙霧測試驗證，該兩支腳本依賴的臨時測試靶已於步驟 6 移除。）
