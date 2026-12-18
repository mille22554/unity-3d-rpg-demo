Unity 3D 動作 RPG Demo 規格書（最小版）
用途：Unity 求職作品集。目標是證明能獨立完成 3D 角色控制、戰鬥、敵人 AI 與完整遊戲流程。
總預算：約 18 小時（15–20 小時可接受）。範圍鎖定，禁止自行擴充功能。
>
給 opencode 的第一步：先評估並回報，不要直接開工。回報內容：
1. 本機 Unity 版本與套件（URP / Cinemachine / Input System）相容性
2. 素材匯入風險（Rig、動畫、材質）
3. 時數估計是否合理，哪一步最可能超時
4. 有無規格矛盾或缺漏
等使用者確認後再實作。
>
v1.1 決策（2026-12-18，opencode 評估後定案）：Unity 用 6000.0.58f2（6.0 LTS）；素材由使用者手動下載 5 包 zip（KayKit ×2、Kenney ×3）放 repo 外的 Downloads/，opencode 只負責匯入；受擊閃白改用材質切換／MaterialPropertyBlock，不做 Shader Graph（有餘裕才加）；Timeline 開場超過 30 分鐘做不完就改程式鏡頭移動；未定義數值依 §12 預設值；repo 根目錄即 Unity 專案根目錄；第一個 commit 先提交 SPEC.md 與 .gitignore。

1. 技術棧
Unity 6000.0.58f2（6.0 LTS，本機已安裝；用 CLI 指定 Unity.exe 路徑開啟，Hub 看不到此版本）
套件版本以 Package Manager 對此編輯器解析出的版本為準，不要硬釘本機快取版本
URP：單一 Directional Light 開陰影、霧效、少量後處理（Bloom / Vignette）
Cinemachine：第三人稱跟隨相機（注意 Unity 6 對應 Cinemachine 3.x，API 與 2.x 不同，先查版本）
Input System：只做鍵盤滑鼠，Actions = Move / Look / Attack / Dodge / Skill / Restart
TextMeshPro：UI 全英文（避免中文字型設定）
平台：Windows build only。不做手機版、不做手把
2. 場景
單一競技場，約 30×30 公尺，牆壁圍住，玩家與敵人不能離開
4 個敵人生成點（四角附近）
開場 Timeline 約 3 秒鏡頭環繞，期間鎖輸入，任意鍵可跳過
不做探索地圖、不做關卡切換、不做佈景細節
3. 玩家
項目
規格
HP
100
移動
WASD 相機相對移動，速度 5.5 m/s，角色朝移動方向平滑轉向
相機
滑鼠軌道控制，距離約 6 m，俯仰角限制 -20°～60°
閃避
Shift 或空白鍵；方向 = 當前輸入方向，無輸入則朝角色前方；位移速度 12 m/s、持續 0.35 秒、全程無敵幀、冷卻 0.8 秒
普攻
滑鼠左鍵三連擊，傷害 10 / 12 / 18
連擊規則
輸入緩衝 0.25 秒（上一段結束前按鍵可預存下一段）；攻擊中鎖移動，每段向前小踏步約 0.3 m；第三段附擊退
命中判定
Animation Event 在揮擊幀觸發 OverlapSphere：中心在角色前方 1 m、半徑 1.2 m；同一次揮擊每個敵人只結算一次（HashSet 去重）
技能
Q 鍵旋風斬：半徑 3 m 範圍傷害 25 + 擊退，施放鎖移動約 0.8 秒，冷卻 6 秒，附粒子環與鏡頭震動
受擊
閃白 + 音效 + 血條變化；死亡播死亡動畫後顯示失敗畫面
移動由程式驅動（CharacterController），Root Motion 關閉
攻擊判定用 Layer Mask 區分 Player / Enemy，禁止用 Tag 掃全場找目標
4. 敵人（只做 1 種）
項目
規格
HP
40（一套完整三連擊剛好擊殺）
總數
共 8 隻，同時最多 3 隻在場，死亡後從生成點補上
移動速度
3.2 m/s，朝玩家直線追擊（競技場平坦，不用 NavMesh）
攻擊
距離 ≤ 1.6 m 觸發；前搖 0.6 秒（閃爍或音效提示）→ 揮擊：前方半徑 1.4 m、傷害 10 → 後搖 0.8 秒 → 冷卻 1.2 秒
受擊
硬直 0.3 秒，可打斷攻擊前搖；閃白 + 音效
死亡
死亡動畫，1 秒後回收進物件池，擊殺計數 +1
敵人間距
簡單互相推開，避免重疊成一團
AI 用狀態機（enum + switch 即可）：Spawn / Chase / Windup / Attack / Recover / HitStun / Dead。
不做行為樹、不做巡邏、不做第二種敵人、不做 Boss。
5. UI 與流程
左下：玩家血條
右下：技能圖示，冷卻以 fill 遮罩顯示，標註 Q
右上：擊殺計數 Kills 0/8
中央訊息：開場提示（操作說明）、Victory / Defeat
結束畫面：重新開始按鈕 + R 鍵重開
流程：開場 Timeline → 戰鬥 → 擊殺滿 8 隻勝利 / 玩家 HP 歸零失敗 → 重開
6. 回饋與效能
音效：揮擊、命中、受傷、敵人死亡、技能、勝利、UI 點擊。不做 BGM
受擊閃白：0.08 秒切換為共用白色材質後還原，或用 MaterialPropertyBlock 調 _EmissionColor；不做 Shader Graph（完成核心後有餘裕才加，屬選配）
物件池：敵人與命中特效走池；戰鬥中不 Instantiate / Destroy
目標 Windows 60 FPS；完成後附一張 Profiler 截圖進 README
7. 程式架構（建議拆分，名稱可調整但職責不要合併成上帝類別）
PlayerController：移動、轉向、閃避、輸入
PlayerCombat：連擊狀態、輸入緩衝、命中判定、技能冷卻
Health + IDamageable：血量、受傷、無敵幀、死亡事件（玩家與敵人共用）
EnemyAI：狀態機、追擊、攻擊節奏
EnemySpawner：生成節奏、總數控制、物件池
GameManager：勝負判定、擊殺計數、重開
HUD：血條、技能冷卻、計數、結束畫面
HitFlash、AudioManager（簡單版即可）
所有可調數值（傷害、速度、冷卻、距離）用 [SerializeField] 暴露在 Inspector，不要寫死在邏輯裡
Animator 參數建議：Speed（float）、Attack（trigger）、AttackIndex（int）、Dodge / Skill / Hit / Dead（trigger）
8. 素材（全部免費，CC0 優先，確保 GitHub 可公開）
用途
素材
授權
玩家與敵人角色
KayKit Adventurers 免費版（玩家 Knight，敵人 Barbarian 或 Rogue 改紅色系材質）https://kaylousberg.itch.io/kaykit-adventurers
CC0
補充動畫
KayKit Character Animations（補三連擊、閃避、受擊、死亡）https://kaylousberg.itch.io/kaykit-character-animations
CC0
競技場
Kenney Modular Dungeon Kit（只用地板、牆、柱子、少量道具）https://kenney.nl/assets/modular-dungeon-kit
CC0
音效
Kenney RPG Audio https://kenney.nl/assets/rpg-audio ＋ Impact Sounds https://kenney.nl/assets/impact-sounds
CC0
特效 / UI
Unity Particle System、Trail Renderer、TextMeshPro 自製
—
下載分工：5 包 zip（KayKit Adventurers、KayKit Character Animations、Kenney Modular Dungeon Kit、Kenney RPG Audio、Kenney Impact Sounds）由使用者手動下載放 repo 外的 Downloads/，zip 不進 repo；opencode 只匯入實際用到的檔案到 Assets/ThirdParty/
動畫檢查優先：匯入後先列出可用 clip 清單對照需求（idle/run/三段攻擊/閃避/受擊/死亡/技能）；缺閃避翻滾動畫時用快速位移＋身體傾斜代替，不因此改用 Mixamo
Mixamo 僅作備案：動畫品質較好，但原始檔不可再散布，若使用則 repo 必須設為 private
README 必須列出素材來源與授權，不要讓人誤以為模型是自製的
停損規則：角色 Rig / 動畫匯入卡超過 1 小時，直接換備案素材，不要硬修
9. 開發順序與時數（合計約 18 小時）
專案與場景（URP、匯入素材、競技場、燈光）— 1.5 小時
移動與相機（CharacterController、Cinemachine）— 2 小時
Animator 與閃避（Blend Tree、無敵幀）— 2 小時
三連擊（輸入緩衝、Animation Event 判定、傷害結算）— 3 小時
技能（範圍判定、冷卻、特效、鏡頭震動）— 2 小時
敵人 AI 與生成（狀態機、物件池、8 隻分批）— 3 小時
UI 與流程（血條、計數、勝負、重開、Timeline 開場）— 1.5 小時
回饋與效能（音效、材質切換閃白、Profiler 檢查）— 1.5 小時
打包與作品集（Windows build、錄影、README）— 1.5 小時
每個里程碑完成就 commit 一次，訊息寫清楚該步完成什麼。
10. 明確不做（禁止自行擴充）
背包、裝備、升級、任務、對話、存檔
第二種敵人、Boss、鎖定系統、行為樹
開放地圖、程序生成、關卡切換
多人連線、Addressables、手機版、手把支援
自製角色模型、複雜自訂 Shader、劇情演出
11. 驗收清單
Windows build 可執行，Console 無錯誤
WASD 移動方向與相機朝向一致，角色轉向平滑
三連擊可連段，輸入緩衝有效，第三段有擊退
閃避可躲掉敵人攻擊（無敵幀生效），冷卻正確
技能範圍、傷害、冷卻與 UI 顯示一致
敵人會追擊、前搖有提示、攻擊可被打斷、死亡計數正確
同時在場敵人不超過 3 隻，總數 8 隻，殺滿顯示 Victory
玩家死亡顯示 Defeat，按鈕與 R 鍵都能重開且狀態完全重置
受擊閃白、命中音效、鏡頭震動都有效
戰鬥中無 Instantiate / Destroy（物件池生效）
README 含：操作說明、架構說明、技術清單、素材來源與授權、Profiler 截圖、影片或 GIF 連結
錄製 60–90 秒操作影片：移動 → 三連擊殺一隻 → 閃避躲攻擊 → 技能清場 → 勝利畫面
12. 預設值（v1.1 補齊，全部做成 Inspector 可調）
項目
預設值
第三段擊退
4 m/s 初速，0.2 秒衰減至 0
技能擊退
6 m/s 初速，0.25 秒衰減至 0
敵人攻擊判定
球心在敵人前方 1.0 m、半徑 1.4 m（與玩家同規格）
敵人補位延遲
死亡後 1.0 秒生成下一隻；生成後 0.5 秒無碰撞、不可攻擊
連擊重置
每段動畫結束後 0.15 秒寬限內未輸入下一段，連擊索引歸零
閃避冷卻起算
閃避結束後起算 0.8 秒
受擊打斷後
硬直結束回 Chase；被打斷的敵人攻擊冷卻設為 0.6 秒，避免立刻再攻
Victory 處理
鎖玩家輸入，在場敵人停用 AI 原地待機，不回收、不再攻擊
重開
SceneManager.LoadScene 重載場景；全專案禁止 DontDestroyOnLoad，AudioManager 與物件池皆為場景內物件
攻擊小踏步
程式在每段攻擊時段內推 CharacterController，總位移約 0.3 m，不用 Root Motion