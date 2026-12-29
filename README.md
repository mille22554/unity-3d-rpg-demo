# Unity 3D 動作 RPG Demo

一個以 **Unity 6（6000.0.58f2）+ URP** 製作的第三人稱 3D 動作 RPG 求職作品集 Demo：單一競技場、三連擊、閃避無敵幀、Q 旋風斬、8 隻敵人分波生成、Victory / Defeat 與重開流程。

> 🎮 **線上試玩**：[https://mille22554.github.io/unity-3d-rpg-demo/](https://mille22554.github.io/unity-3d-rpg-demo/)（瀏覽器直接玩）；Windows 版到 [Releases](../../releases) 下載 `RPGDemo-Windows.zip`，解壓執行 `RPGDemo.exe`（操作見下方玩法表）。

![開場](Docs/screenshot_intro.png)
![戰鬥](Docs/screenshot_combat.png)
![技能](Docs/screenshot_skill.png)

---

## English Summary

Playable online via GitHub Pages: [https://mille22554.github.io/unity-3d-rpg-demo/](https://mille22554.github.io/unity-3d-rpg-demo/) (Windows build available from [Releases](../../releases)).

A compact third-person action RPG demo built with **Unity 6 (6000.0.58f2) + URP**, intended as a job-portfolio piece. Features a single walled arena, a 3-hit melee combo with 0.25 s input buffering and soft auto-aim, a dodge roll with full i-frames (0.35 s) and a 0.8 s cooldown, a Q whirlwind skill (3 m radius, 25 damage, 6 s cooldown), one enemy type (Barbarian) driven by an enum state machine with 8 total spawns (max 3 alive) from a pool sized by data, hit-flash via `MaterialPropertyBlock`, pooled hit sparks, AudioManager (8 `AudioSource` pool, `PlayOneShot`), a 3-second programmatic intro orbit camera with any-key skip, an English TMP HUD, and Victory/Defeat flow with full scene reload. Gameplay tuning is data-driven through ScriptableObject assets (`Assets/Data/EnemyData.asset`, `PlayerData.asset`, `SpawnerData.asset`); `Health` values are injected from those assets, and the runtime never writes back to the SO assets. Pointer Lock loss is edge-triggered into pause with a 0.25 s Esc guard, and clicking to re-lock never triggers an attack. Both Windows and WebGL builds are scripted (`BuildScript.cs`). All assets are CC0 (KayKit + Kenney + SpritePilot). Performance was measured headlessly with `ProfilerRecorder` (see [效能數據](#效能數據profiler)); Play Mode smoke tests live in `Assets/Editor/Tests/`.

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
| `Esc` / `P` | 暫停／繼續（暫停選單：Resume / Restart，期間 `Time.timeScale=0` 並解鎖游標；Victory / Defeat / 開場不可暫停）。Pointer Lock 遺失（例如瀏覽器 Esc 解鎖）以 edge-triggered 方式自動暫停，其後 0.25s 內忽略 Esc toggle（P 鍵與 Resume 按鈕不受限）；Playing 且游標未鎖定時點擊畫面會重新鎖定且該次點擊不觸發普攻 |

流程：開場鏡頭（3s，可跳過；第一次點擊或按鍵同時解鎖 WebGL 音效）→ 戰鬥（共 8 隻敵人，同時最多 3 隻，可隨時 Esc/P 暫停）→ 擊殺 8 隻 Victory／玩家 HP 歸零 Defeat → 重開（整場景重載）。

---

## 技術重點

- **ScriptableObject 資料驅動**：`Assets/Scripts/Data/` 定義 `EnemyData`、`PlayerData`、`SpawnerData`（`[CreateAssetMenu]`、`[Header]`、`[Tooltip]`、`OnValidate` 防呆，不 throw）；`Assets/Data/` 存放三份資產。`EnemyAI`、`PlayerCombat`、`PlayerController`、`EnemySpawner` 只讀參照 SO，執行期狀態留在元件欄位，不寫回 SO；`Health` 由 `Initialize(maxHealth)` 注入（玩家 PlayerData、敵人 EnemyData，敵人池每次 Spawn 前確保已注入才 `ResetHealth`），HUD 訂閱 `OnHealthChanged` 時主動讀取目前血量且 max<=0 時 fill=0。資料參照為 null 時 `Debug.LogError` 指明缺少哪份資料並停用該元件，不以寫死值 fallback。`DataAssetSetup` 冪等建立／綁定資產與場景、prefab 參照（已存在資產不覆蓋數值），`OnValidate` 會 clamp 陣列長度與數值。
- **敵人 AI 狀態機**：`Spawn → Chase → Windup(0.6s，材質紅橘脈動提示) → Attack(前方 1.0m 球心、半徑 1.4m、傷害 10) → Recover(0.8s) → 冷卻(1.2s)`，外掛 `HitStun(0.3s，可打斷 Windup 並使冷卻變 0.6s)` 與 `Dead`；enum + switch，無行為樹。數值全部來自 `EnemyData`（含額外遷移的 `attackStateDuration`、`attackHitHeight`）。
- **物件池與生成**：`EnemySpawner` 依 `SpawnerData.maxAlive` 預建池（不寫死 3），死亡後依 `respawnDelay` 回收＋補位，總生成上限 `totalCount`；4 個生成點隨機不重複挑選未佔用點（空點不足回傳 null 不重疊，無窮迴圈防護），`maxAlive > 生成點數量` 時 clamp 同時生成數並 LogWarning 一次；池耗盡時明確 LogWarning 並延後生成，不會 NullRef。重用時完整重置 Health（先確保 `Initialize(enemyData.maxHealth)`）、CC、Animator（`Rebind` + `Spawn` trigger）、HitFlash、狀態機與擊退計時。命中特效同為池化（4 個 ParticleSystem 輪替）。戰鬥中不 `Instantiate` / `Destroy`。
- **Animation Event 判定**：三連擊 clip（`Melee_1H_Attack_Chop / Slice_Diagonal / Slice_Horizontal`，Animator speed 1.7×）以 `ModelImporterClipAnimation.events` 在 normalizedTime 0.4 植入 `OnHitFrame`，由 `PlayerAnimationEvents` 轉發 `PlayerCombat.OnHitFrame()`；事件時間隨播放速度同步縮放。敵人命中則由 AI 計時（Attack 動畫調速 0.711 對齊前搖 0.6s 的命中幀）。
- **輸入緩衝與連擊**：按鍵先記錄時間戳，上一段結束前 ≤0.25s 內按鍵自動接段；結束後 0.15s 寬限內未接續則索引歸零；每段攻擊以程式推 CharacterController 小踏步 0.3m。
- **軟性索敵**：每段攻擊起手在 3m、前方 60° 扇形內找最近存活敵人面向它；否則面向輸入方向或維持原朝向。
- **閃避取消 / 無敵幀**：`PlayerController.IsDodgeReady` 在 `MovementLocked` 時僅於 `PlayerCombat.CanDodgeCancel`（判定幀之後）放行；閃避全程 `Health.Invulnerable=true`，敵人攻擊命中時 `TakeDamage` 會回傳 false。
- **Cinemachine 3.x**：`CinemachineCamera` + `CinemachineOrbitalFollow`（Sphere，半徑 10，垂直 -20°～60°，預設俯角 25°，FOV 55）+ `CinemachineRotationComposer` + `CinemachineDeoccluder`（AvoidObstacles 開啟、CameraRadius 0.2、Damping 0.45／0.2；牆、柱與地板會將鏡頭拉近避免遮擋）；`ThirdPersonCamera` 直接改寫軌道軸（水平軸 wrap 到 ±180°）。技能鏡頭震動用 `CinemachineImpulseSource`（Uniform/Recoil）＋ `CinemachineImpulseListener`。
- **受擊閃白（MPB）**：`HitFlash` 用 `MaterialPropertyBlock` 設 `_EmissionColor`（不複製材質）；0.08s 白色閃白覆蓋 Windup 脈動，結束還原基底（脈動或黑色），不殘留；玩家與敵人共用。
- **NonAlloc 查詢**：命中/技能/軟性索敵/敵人攻擊/分離推開全部用 `Physics.OverlapSphereNonAlloc` + 預配置 buffer / 集合重用；HUD 冷卻秒數字串預先配置；HUD 只在數值變動時更新文字。
- **流程與游標**：`GameManager` 管理 `Intro → Playing → Victory / Defeat`、暫停（Esc/P，`Time.timeScale=0`、解鎖游標、Resume/Restart 按鈕）、游標鎖定、擊殺計數、R / 按鈕重開（`SceneManager.LoadScene`；全專案無 `DontDestroyOnLoad`）。`_wasCursorLocked` 記錄上幀實際 `Cursor.lockState`，僅「上幀 Locked → 本幀未鎖定」且 Phase==Playing 才觸發自動暫停；記錄 falling-edge 的 unscaled 時間，後續 0.25s 只忽略 Esc toggle，P 鍵與 Resume 按鈕照常運作。Playing 且游標未鎖定時點擊畫面重新鎖定，`LockCursor()` 呼叫 `GameInput.SuppressAttackThisFrame()` 確保鎖定點擊不觸發普攻；跳過開場與 Resume 的鎖定亦同。`AudioManager` 在第一次使用者互動前不播放，避免 WebGL autoplay Console 警告（不使用 `#if UNITY_WEBGL` 分叉）。畫面使用淺藍灰天空與同色霧效；HUD 為矩形框線風格（白邊框＋深底、TMP 描邊）確保亮背景可讀；玩家右手（`handslot.r`）掛 `sword_1handed`、敵人右手掛 `axe_2handed`，隨骨架動畫跟隨。
- **WebGL / Windows 建置**：`Assets/Editor/BuildScript.cs` 提供 `BuildWindows`（`Builds/Windows/RPGDemo.exe`）與 `BuildWebGL`（`Builds/WebGL/`）；建置前各別清空輸出目錄、確認 `EditorBuildSettings` 含 `Arena.unity`，WebGL 明確確認 Active Build Target 為 WebGL 並套用 Brotli 壓縮 + Decompression Fallback（輸出 `.unityweb`）、Default template、1280×720，最後驗證 `index.html` 與 `.unityweb` 存在。另停用 Unity Analytics 啟動連線（`submitAnalytics: 0`、`UnityAnalyticsSettings.m_InitializeOnStartup: 0`），避免無網路或隱私環境下 WebGL Console 出現連線紅字；兩個輸出目錄分離，`Builds/` 已在 `.gitignore`。
- **報表/流程工具**：開場鏡頭、HUD、回饋與資料資產皆由 Editor 腳本可重現建立（`Assets/Editor/*SceneBuilder.cs`、`HudSetup.cs`、`FeedbackSetup.cs`、`EnemySetup.cs`、`DataAssetSetup.cs`），場景 `Assets/Scenes/Arena.unity`。

---

## 技術對照

| 項目 | 實作位置 | 說明 |
|---|---|---|
| Unity 6 / C# | `ProjectSettings/ProjectVersion.txt`、`Assets/Scripts/` | Unity 6000.0.58f2；執行期 C# 腳本分層（流程、輸入、戰鬥、AI、生成、HUD、回饋） |
| Animator 狀態機 + Animation Event 判定幀 | `Assets/Animations/PlayerAnimator.controller`、`EnemyAnimator.controller`、`Assets/Editor/AnimationImportSetup.cs`、`Assets/Scripts/PlayerAnimationEvents.cs`、`PlayerCombat.OnHitFrame` | 三連擊 clip 以 Animation Event 在 normalizedTime 0.4 觸發命中；敵人 Attack clip 調速對齊前搖 0.6s 的判定幀 |
| ScriptableObject 資料驅動 | `Assets/Scripts/Data/{EnemyData,PlayerData,SpawnerData}.cs`、`Assets/Data/{EnemyData,PlayerData,SpawnerData}.asset`、`Assets/Editor/DataAssetSetup.cs` | `OnValidate` clamp 防呆；元件唯讀 SO、執行期不寫回；`Health.Initialize` 注入 maxHealth；`EnemySpawner` 池容量跟隨 `maxAlive`；資料參照缺失時 LogError + 停用元件 |
| URP 17.0.4 | `Packages/manifest.json`、`Assets/Settings/PC_RPAsset.asset`、`ProjectSettings/GraphicsSettings.asset` | URP Render Pipeline Asset、Volume 後處理、燈光／霧效；PC/Mobile RP Asset `m_UseSRPBatcher: 1`（已啟用） |
| Cinemachine 3.1.8 | `Assets/Scripts/ThirdPersonCamera.cs`、`IntroCamera.cs`、`PlayerSceneBuilder.cs` | `CinemachineCamera` + `OrbitalFollow`（半徑 10、FOV 55、俯角 25°）+ `RotationComposer` + `Deoccluder` + `ImpulseSource/Listener` |
| Input System（New only） | `ProjectSettings/ProjectSettings.asset`（`activeInputHandler: 1`）、`Assets/Settings/GameControls.inputactions`、`Assets/Scripts/GameInput.cs` | Move/Look/Attack/Dodge/Skill/Restart actions；Esc/P 由鍵盤讀取；Pointer Lock 邊緣暫停與鎖定點擊抑制普攻 |
| 物件池 + NonAlloc + Profiler | `Assets/Scripts/EnemySpawner.cs`、`HitSparkPool.cs`、`Assets/Editor/Tests/PlayModeProfiler.cs` | 敵人與命中粒子池化；`Physics.OverlapSphereNonAlloc` 預配置 buffer；`ProfilerRecorder` 批次量測（見 [效能數據](#效能數據profiler) 與限制） |
| Git | `.gitignore`、commit 歷史 | 建置輸出 `Builds/`、`Library/`、`Temp/` 等不進版控；功能以 commit 分段 |
| Windows / WebGL 雙 build | `Assets/Editor/BuildScript.cs` | Windows：`Builds/Windows/RPGDemo.exe`；WebGL：`Builds/WebGL/index.html`（Brotli + Decompression Fallback、Default template、1280×720、`.unityweb`） |

---

## 企劃／美術協作設計

- **SO 設定層**：`Assets/Data/` 三份 ScriptableObject 資產把敵人、玩家、生成數值從程式碼與場景中抽出；企劃可調整數值並由 `OnValidate` 防呆，不需修改邏輯程式；`DataAssetSetup` 冪等建立（已存在只載入，不覆蓋手調數值）並自動綁定場景／prefab 參照。
- **Editor 自動化場景建置腳本**：`ArenaSceneBuilder`（場景／燈光／霧／生成點）、`PlayerSceneBuilder`（玩家／Cinemachine）、`EnemySetup`（Enemy prefab／生成器）、`HudSetup`（HUD／開場鏡頭）、`FeedbackSetup`（HitFlash／音效池／粒子池）、`Step10Setup`（相機／天空霧色／武器掛點）、`SwingAudioSetup`（音效群組）、`DataAssetSetup`（SO 資產）；可用 CLI `-executeMethod` 重現主要場景內容。
- **骨架武器掛點**：使用 KayKit 骨架的 `handslot.r` 掛點固定武器，玩家 `sword_1handed` 與敵人 `axe_2handed` 隨動畫骨骼跟隨，不需要逐 frame 對位或自製動畫。
- **CC0 授權表**：素材來源與授權清單見下方 [素材來源與授權](#素材來源與授權)；模型／動畫／音效全為 CC0（KayKit、Kenney、SpritePilot），UI 字型為 TMP 內建 LiberationSans SDF（SIL OFL）。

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

- `Health + IDamageable`：血量、無敵旗標、擊退資訊（`LastKnockbackDirection/Force/Duration`）、`OnHealthChanged/OnDamaged/OnDied`；玩家與敵人共用；`maxHealth` 由外部 `Initialize(maxHealth)` 注入（玩家 `PlayerData`、敵人 `EnemyData`），注入後才推送初始血量事件，池重用前確保已注入。
- `GameInput`：包裝 `Assets/Settings/GameControls.inputactions`（Move / Look / Attack / Dodge / Skill / Restart），另提供任意鍵、Esc/P 分開讀取、左鍵、游標鎖定攻擊閘門、鎖定點擊同幀抑制普攻與第一次使用者互動旗標（供音效解鎖）。
- `HitFlash`：MaterialPropertyBlock 發光控制；`AudioManager`：音效群組＋8 source Pool＋首次互動前靜音閘門；`HUD`：血條 fill（max<=0 時 0）、技能 Radial360 冷卻 fill＋秒數、擊殺計數、開場提示、結束畫面（訂閱後主動讀取目前血量）。
- **資料驅動**：戰鬥、玩家、生成平衡數值集中在 `Assets/Data/` 三份 ScriptableObject（`EnemyData`、`PlayerData`、`SpawnerData`），由 `EnemyAI`／`PlayerCombat`／`PlayerController`／`EnemySpawner` 讀取；參照、LayerMask、AnimationClip、粒子／震動來源等非資料欄位留在元件。重力（`-20`）等物理常數與前搖視覺參數（`windupEmission`／`windupBlinkSpeed`）保留在元件，不重複放進 SO；`GameManager.totalEnemies` 為主流程擊殺目標（8，與 `SpawnerData.totalCount` 一致）。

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
- **DrawCall 限制**：`-batchmode` 無 Game View 渲染，URP 不進行畫面繪製（手動 `Camera.Render()` 探測 1,162 次同樣為 0），因此 headless 無法量測實際 DrawCall。改附戰鬥中 active Renderer 統計：MeshRenderer 107（104 個 static-batched 競技場件 + 3 把斧頭）、SkinnedMeshRenderer 30（Knight 9 + 3 敵人 × 7）、ParticleSystemRenderer 5。本輪未捏造互動 Editor 的 DrawCall／Profiler 視窗數據，實際數字需在互動 Editor 取得。
- **URP Asset 與 SRP Batcher 權衡**：`Assets/Settings/PC_RPAsset.asset` 與 `Mobile_RPAsset.asset` 的 `m_UseSRPBatcher: 1`，SRP Batcher 已開啟。受擊閃白／前搖脈動使用 `MaterialPropertyBlock` 寫 `_EmissionColor`；依 URP 規則，被 MPB 覆寫的 Renderer 會脫離 SRP Batcher 批次（相容性判定改變），但可避免 `renderer.material` 複製材質實例。本 demo 同屏最多 3 隻敵人＋玩家，受影響 Renderer 數量少，優先選擇 MPB 避免材質複製；若未來敵人數量或材質種類增加，應再評估共用材質變體或 GPU Instancing 的取捨。
- **批次模式 FPS**：不受 vsync 限制，僅供比較相對開銷；目標為 Windows 60 FPS（本機 RTX 3060 + 32GB RAM）。GC Alloc/frame 的 baseline 包含 Editor 迴圈本身，僅能用「戰鬥平均 vs 待機平均」看相對差異，不宣稱絕對值。

---

## 已知限制

- 單一競技場、單一敵人種類（Barbarian）、固定 8 隻擊殺目標；無存檔、關卡切換、裝備或第二語言；HUD 維持英文（LiberationSans SDF，避免中文字型依賴）。
- 本專案為求職 demo，玩法數值集中在 `Assets/Data/` 三份 ScriptableObject；`OnValidate` 只做基本 clamp 防呆，執行期不寫回 SO（避免 play mode 汙染資產）。
- `EnemySpawner` 在 `maxAlive > 生成點數量` 時 clamp 同時生成數並只警告一次；池耗盡時明確警告並延後生成，不保證即時補滿。
- WebGL 建置需透過靜態 HTTP 伺服器開啟（`file://` 無法載入）；首次點擊／按鍵前音效保持靜音（瀏覽器 autoplay 政策），Pointer Lock 與音效解鎖需在實際瀏覽器手動驗證。本機 batchmode 以模擬 falling edge 覆蓋 Pointer Lock 暫停／保護窗邏輯，真實瀏覽器 Esc 解鎖與完整戰鬥流程仍建議在 Chrome 親測。
- 本機最後一次建置 WebGL 後，Unity Editor 的 Active Build Target 會停在 WebGL（`Library/` 不進版控）；若要直接在 Editor 測試 Windows 版，請手動切回 StandaloneWindows64。
- 效能數據來自 batchmode `ProfilerRecorder`，DrawCalls／SetPass／Batches 為 0 是 headless 無渲染的限制，不等於實機為 0；互動式 Profiler 截圖與操作影片／GIF 尚未納入 repo（不捏造、不留佔位連結）。
- 線上試玩使用 GitHub Pages（gh-pages 分支根目錄）：[https://mille22554.github.io/unity-3d-rpg-demo/](https://mille22554.github.io/unity-3d-rpg-demo/)；Windows 版透過 Releases 下載。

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
- **專案結構**：`Assets/Scripts`（執行期程式）、`Assets/Scripts/Data`（SO 類別）、`Assets/Data`（EnemyData / PlayerData / SpawnerData 資產）、`Assets/Editor`（場景/資產建構器、`DataAssetSetup.cs`、`BuildScript.cs`、`Tools/CaptureScreenshots.cs`）、`Assets/Editor/Tests`（Play Mode 煙霧測試）、`Assets/Animations`（Player/Enemy Animator Controller）、`Assets/Prefabs/Enemy.prefab`、`Assets/Art`（材質）、`Assets/ThirdParty`（CC0 素材）、`Docs/`（截圖）、`SPEC.md`（v1.2 規格）。
- **建置（Windows 先、WebGL 後）**：
  - Windows：`Unity.exe -batchmode -quit -projectPath . -executeMethod BuildScript.BuildWindows -buildTarget StandaloneWindows64` → 清空並輸出 `Builds/Windows/RPGDemo.exe`（含 `RPGDemo_Data/` 等）。
  - WebGL：`Unity.exe -batchmode -quit -projectPath . -executeMethod BuildScript.BuildWebGL -buildTarget WebGL` → 清空並輸出 `Builds/WebGL/`；`BuildWebGL` 會先確認 Active Build Target 為 WebGL（必要時呼叫 `EditorUserBuildSettings.SwitchActiveBuildTarget`）、套用 Brotli 壓縮 + Decompression Fallback（驗證 `.unityweb`）、Default template、1280×720，並檢查 `EditorBuildSettings` 含 `Assets/Scenes/Arena.unity`；`Builds/` 不進 repo，兩輸出目錄不混放。
  - 注意：WebGL 建置後本機 Active Build Target 停在 WebGL（存在 `Library/`，不進版控）；回 Editor 測 Windows 版需手動切回 StandaloneWindows64。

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

（`PlayModeSmoke` 覆蓋移動/相機/閃避無敵幀；`PlayModeSmoke6` 新增 SO 資產關鍵值斷言（combo 10/12/18、敵人 HP 40／傷害 10、技能傷害 25／冷卻 6、總量 8／同時 3）與敵人池重用後血量回 `EnemyData.maxHealth`；`PlayModeSmoke7` 新增 Pointer Lock falling-edge 自動暫停、0.25s Esc 保護窗、P 鍵／Resume 按鈕不受限與點擊鎖定不觸發普攻的模擬斷言。三連擊 10/12/18 與技能半徑/擊退/冷卻/限制於步驟 4、5 的煙霧測試驗證，該兩支腳本依賴的臨時測試靶已於步驟 6 移除。）
