# UI 頁面 ↔ 程式碼 功能關連說明（只依程式碼，2026-12-16）

> 主軸：UI 各頁面。來源：產品專案 SimpleSuperBIN_472 與其 DLL。不參考 PRODUCT_ENGINEERING_TERMINOLOGY.md。
> 搭配清單：position_inventory_code_only.md（變數與欄位明細）。行號為 2026-12-16 工作樹。
> 名詞：座標資料有「Stage 讀值」（ACS 讀回的機台座標）、「資料庫位置點」（Motion_Positions）、「RECIPE 頂點」（DXF／蛇行路徑的座標）三種，下面分開寫。

## 0. 跨頁面資料流總覽

```
ACS 軸控卡 ──(事件)──► MotionDashboardControlModel.StagePosX/Y/Z/R/T1/T2(+Value)   ← 所有「Stage 讀值」的唯一來源
		▲                      │
		│ MoveAxesToPoint /    ├─► Engineer 右側 Jog 區（顯示）
		│ MoveToPoint / Jog    ├─► Stage 子頁 Add / Set（寫入資料庫位置點）
		│                      ├─► SyncSpotLightToStage（Home/Recipe 預覽綠點 = Stage 讀值 − LaserOffset）
		│                      └─► To Camera / To Laser（目前 Stage 讀值 + 差值，再移動）
		│
資料庫 Motion_Positions ◄─► MainWindowViewModel.MotionPositionsDatas（Stage 子頁編輯、Save 同步回 DB）
   ├ XY_Pos_LaserOffset   ─► ①加工路徑頂點 + 此值 ②預覽光點 = 位置 − 此值 ③Recipe 頁 Position X/Y 預設值
   ├ XY_Pos_CameraOffset / PrecitechOffset ─► 僅 To Camera / To Laser / To Precitech 的位移量
   ├ XY_Pos_Unload        ─► Recipe 頁 UnLoad Pos 按鈕
   └ T1_Pos_P0 / P1       ─► 流程中 T1 軸移動；Jog 區 T1 的 P0/P1 單選鈕

Recipe 頁 RP_Diameter/PitchX/PitchY ─► WaferPathGenerator ─► SnakeRows ─► RecipeManager(s)
   └─(GeneratedRecipeManagers 變更，MainWindowViewModel L3693)─► RecipeManagerList + DXFSegmentsListItems
		  ├─► Home 頁：線段列表、預覽畫布
		  ├─► Canvas 頁：Recipe Information 列表、畫布
		  └─► AUTO RUN：EnabledRecipeManagers 的頂點 + LaserOffset ─► MovePathStep ─► AcsMoveTask ─► ACS

Canvas 頁 DXF（載入／Set／Add To Chuck）─► RecipeManager.ChuckOffsetX/Y、DXF PositionX/Y（畫布位置）
   └─ 目前只影響 Canvas 畫布位置與 Log；AUTO RUN 的路徑公式中沒有 ChuckOffset
```

## 1. Engineer 頁（共用右側 Jog 區）

位置：`MainWindow.xaml` Engineer 頁右欄，含 `MotionDashboard`（Win_ACSController）與 To Camera／To Laser。

| UI | 程式碼 | 效果 |
|---|---|---|
| Stage Pos X/Y/Z/R/T1/T2 文字框 | `MotionDashboardControlModel.StagePosX…`（顯示）；Enter 鍵 → `AxisFunction_MoveToPosition(tag, 輸入值)`（`MotionDashboard.xaml.cs` L428–440） | 平時顯示 ACS 讀值；在欄位輸入後 Enter 直接把該軸移到輸入的**絕對座標** |
| Speed / Step、X10、/10 | `StageSpeed`、`StageStep`、`StepChangedCommand` | 影響 Jog 方向鍵的速度與步距 |
| Enable 勾選、Home 單選、Halt、Enables、Kill | `AxisEnabledCommand`、`AxisHomeCommand`、`AxisHaltCommand`、`AxesEnabledCommand`、`KillCommand` | 軸使能／歸零／停止 |
| T1 的 P0／P1 | `AxisFunMove("T1,P0/P1")`，目標值 `AxisT1.TargetPosition_0/1` | 移到 T1 兩個預設位置；數值來自 DB `T1_Pos_P0/P1`（`Position_t1`），Save 時同步（L1920–1927） |
| To Camera／To Laser（To Precitech 隱藏） | `EngSubPageMotionCustomizeCommand`（L1952–2004） | 位移量 = 目標工具 Offset − 上一工具 Offset（Laser 視為 0）；移動到「目前 Stage 讀值 + 位移量」，是相對移動；並更新 `MotionToolLastMotion` |
| SupprtLine | `UseSupprtLine` → `VisionControlVM.UseSupportLine`（L2269） | 影像輔助線顯示 |
| Z Axis Enabled | `IsZAxisEnabled`（L5507） | **只有屬性，產品專案無任何讀取者** |

與其他頁面的關聯：Jog 區是「Stage 讀值」在畫面上唯一可見的地方（Home 的 Stage 列已 Collapsed）。Stage 子頁的 Add／Set 與 To Camera／To Laser 都以這裡的讀值為輸入。

## 2. Engineer → Stage 子頁

| UI | 程式碼 | 效果 |
|---|---|---|
| 位置清單（Name、Axis X/Y/Z/R/T1、Type、Deletable，全部可編輯） | `MotionPositionsDatas`（資料庫表 Motion_Positions 的記憶體副本） | 直接編輯記憶體；按 Save 才寫回 DB（`SyncMotionPositions`，L1918） |
| Add（先選類型下拉） | L1812–1823：以目前 Stage 讀值（X、Y、Z、R、T1）建立 `PointN` 並寫入 DB、重新載入 | 新增一個以當下位置命名的點 |
| Set | L1826–1878，**依 Name／Type 分三種寫法** | `XY_Pos_LaserOffset`：寫入 Stage 絕對讀值。`XY_Pos_CameraOffset`／`PrecitechOffset`：寫入「Stage 讀值 − LaserOffset」（差值）。其他：依 Type 1/2/3/4 分別寫入 XY／Z／R／T1 絕對讀值 |
| GO | L1881–1915 | Type 1：`MoveAxesToPoint(X, Y)`（名稱為 XY_Pos_LaserOffset 時順便記 `MotionToolLastMotion="Laser"`）。Type 2/3/4：`MoveToPoint` 到 Z／R／T1。**Type 為 0 或其他值時什麼都不做**。若 CameraOffset 列被設成 Type 1，GO 會把「差值」當絕對座標移動（不是相對移動）。**Debug 資料庫（`bin\x64\Debug\Files\superbcon.dat`）的 Motion_Positions 只有 5 列：XY_Pos_LaserOffset、XY_Pos_CameraOffset、XY_Pos_PrecitechOffset、T1_Pos_P0、T1_Pos_P1，Type 全部是 0、Deletable 全部是 0、數值全為 0；沒有 XY_Pos_Unload** |
| Save | `SyncMotionPositions`，並把 T1_Pos_P0/P1 同步到軸資料 | 寫入資料庫 |
| Renew／Delete | 重新載入／刪除 | |

與其他頁面的關聯：這裡的三個 OFFSET 列是全系統 XY 偏移的資料來源。LaserOffset 影響 Recipe 加工路徑、Home／Recipe 的預覽綠點與 Recipe 頁 Position 預設值；Camera／Precitech 只影響 To Camera 類按鈕；T1 點位影響加工流程與 Jog 區 P0/P1。

## 3. Engineer → Camera 子頁

| UI | 程式碼 | 效果 |
|---|---|---|
| 影像 + 紅色十字／圓／方框 | `VisionUserControl.xaml` L22–96：以 `ImageWidth/2`、`ImageHeight/2` 為中心繪製（圓 20px、方框 50×50、十字線中心留 ±30px 空隙） | 畫面十字 = 影像幾何中心，由程式畫出 |
| 滑鼠移動 | `Image_MouseMove` → `MousePositionX/Y`（影像像素）→ 主視窗 `VisionMouseX/Y` | 此資料只在隱藏的 2D Mapping 子頁顯示，Camera 子頁無綁定 |
| Snap／Live／Stop／Save／Zoom | `VisionGrabCommand` 等 | 取像；與位置運算無關 |
| 對焦框 | `VisionControlVM.FocusRect`：影像正中央 50×50（L3715，Camera 連線時） | 銳利度計算區域 |

程式沒有把「影像中心」換算成 Stage 座標的邏輯；Camera 與 Stage 的對應只靠 To Camera 的 Offset 位移（見第 1、2 節）。

## 4. Recipe 頁（`RecipeManagePage.xaml` ＋ `RecipeManagePageModel`）

| UI | 程式碼 | 效果 |
|---|---|---|
| Diameter、Pitch X、Pitch Y | `RP_Diameter/PitchX/PitchY_Value` | 蛇行路徑參數 |
| **Position X/Y (mm)** | `RP_PositionX/Y_Value`；進頁時被設為 `LaserOffset.Position_x/y`（`MainWindowViewModel.cs` L3478–3479） | 可輸入；**產品專案內沒有任何地方讀取後運算** |
| Delay (ms) | `RP_Delay_Value` | AUTO RUN 的 delayValue（L3172），不是位置 |
| S 型／U 型按鈕 | `SampleRecipeSnakeMotionCommand`（`RecipeManagePageModel.cs` L90–200） | SType：`WaferPathGenerator.GenerateCenterSnakeRowsWithAttenuators(PitchX, PitchY, Diameter…)`；UType：兩條水平線，座標 (0,0)–(PitchX, PitchY)（L146–153）。**兩者都沒有使用 Position X/Y** |
| Apply | `RecipeToolsCommand("Apply")` → `ApplyRecipe()`（L446） | 用目前 `SnakeRows`（含使用者勾選啟用／停用與修改的 Energy、BurstCount）重建 `GeneratedRecipeManagers` |
| Load／Save／Save As | `LoadRecipe`／`SaveRecipe`／`SaveRecipeAs` | Recipe 檔案存取 |
| 列表 Row Index、Position Y（`RowY`）、Points 數量、Attenuator／Energy／Burst | `SnakeRows` 的欄位 | 輸出。`RowY` 是 RECIPE 座標（以 (0,0) 為基準）的列 Y |
| LaserSettingName、Energy、Pulse、Burst… | `SelectedLaserSetting` | 雷射參數；Attenuator 由 PFC 換算（`TransferLaserEnergyToAttenuator`），與位置無關 |
| UnLoad Pos | `RecipePageStageCommand("XY_Pos_Unload")`（L301–310）：確認視窗 → 送 `AxisEventData{_msg}` → `HandleAxisEventDataMessage`（MainWindowViewModel L4261）→ 查 DB 同名點位 → `MoveAxesToPoint(X, Y)` | 移到資料庫名為 XY_Pos_Unload 的點，若 DB 找不到同名點則什麼都不做 |
| Vacuum ON／OFF | `RecipePageVacumnCommand` → `IOControlEventData{Port 2, Bit 0}` | DO 輸出；與位置無關 |
| 預覽畫布 | `DXFVM`（與 Home 共用同一個預覽模型），綠點位置 = Stage 讀值 − LaserOffset | |

與其他頁面的關聯：`GeneratedRecipeManagers` 一變更，MainWindowViewModel（L3693–3701）就把它複製成 `RecipeManagerList`，並展平成 `DXFSegmentsListItems`，供 Home 與 Canvas 頁顯示，也供 AUTO RUN 使用。

## 5. Home 頁

| UI | 程式碼 | 效果 |
|---|---|---|
| 線段列表（Segment、IDX、CAD X/Y、Offset X/Y、Laser Para、Control Para） | `DXFSegmentsListItems`（`DxfPathInfo`）；CAD X/Y＝`Center`，Offset X/Y＝`Offset` | 輸出。選取列會同步到 `SelectedDXFSegment` |
| 預覽畫布 | `DXFVM`；綠點 `SpotLightPosX/Y` | `SyncSpotLightToStage`（L5033）：Stage 讀值 − LaserOffset；`HandleACSTaskCommandMessage`（L4115）在流程移動時也依任務目標更新 |
| AUTO RUN | `FlowControlAutoRunCommand` → `FlowControl_Insert_AutoRun`（L3140 起） | 見下方「AUTO RUN 路徑」 |
| STOP | `FlowControlStopCommand` | 停所有軸、停雷射、重啟任務佇列 |
| CONTINUE MODE | `FlowControlContinueCommand`（L1260）；按鈕 `Visibility="Collapsed"` | 另一條「連續流程」，程式存在但按鈕隱藏 |
| Stage 位置列（X/Y/Z/R/T） | `StagePosXValue…` | **兩列都 `Visibility="Collapsed"`**，畫面上看不到 |

**AUTO RUN 路徑（位置相關部分）**
1. 取出 `EnabledRecipeManagers`（Recipe 頁列表中勾選啟用的列）；全部停用則跳警告並中止（L3157–3168）。
2. 讀取 DB 快照 `MotionPositionsDatas`，取 `XY_Pos_LaserOffset`、`T1_Pos_P0/P1`（L3183–3186）。
3. 建立 `pathProvider`（L3222）：對每個啟用 RecipeManager 的每個頂點，座標 = **頂點 X/Y + LaserOffset X/Y**，同時帶上該點的 Attenuator 與 BurstCount。**沒有 ChuckOffset，沒有 Recipe 頁 Position X/Y。**
4. 載入 `Files\Recipes\AutoRun.xaml`（執行目錄下），驗證、編譯成任務後送進 `_FlowControl`（L3265–3295）。
5. 隨附範本 `Recipes\AutoRun.xaml` 的內容：T1 `MoveTo_Position X=0`（寫死 0，不是 T1_Pos_P0）→ 雷射設定 → `Set_Velocity 200/200`（寫死）→ `MovePathStep Source=RecipeManagerList`（呼叫 pathProvider，逐點移動、轉角超過 15° 多等 1000ms、每點觸發雷射）→ 雷射關閉 → `MoveAxesStep X=300 Y=400`（寫死的退料位置）→ Stop／Reset。實機的 `Files\Recipes\AutoRun.xaml` 可能與範本不同，未讀取。

## 6. Canvas 頁

| UI | 程式碼 | 效果 |
|---|---|---|
| DXF 載入（箭頭按鈕） | `LoadDXFFileCommand` → `LoadDXFFile()`（L4834） | 載入 DXF，並把 `AddtoChuckOffsetX/Y` 歸零（L4837） |
| **Position X／Y 欄位** | 綁 `AddtoChuckOffsetX/Y`（`MainWindow.xaml` L1892、L1894） | 輸入的是 Chuck 偏移量（單位 mm，Math.Round 3 位）。滑鼠拖曳畫布上的 DXF 也會寫入這兩個值（`MainWindow.xaml.cs` L153–160） |
| Set | `DXF_Settings_SetToChuckCommand`（L1078–1091） | 以「`ChuckOffset` 與 `AddtoChuckOffset`」重算選取 DXF 的畫布位置 `PositionX/Y`（公式含 `DxfCanvasCenter − DxfBounds`，即以 DXF 外框中心定位），然後 `ChuckOffset += AddtoChuckOffset` |
| Add To Chuck | `DXF_Settings_AddToChuckCommand`（L1093–1116） | 新增一個 `RecipeManager`，`ChuckOffset = AddtoChuckOffset`（直接指定，非累加）；上限 `DXF_Count_Max` |
| Bounds Left/Top/W/H | `SelectedDXFControl.DxfBounds*` | 輸出 |
| Segment Settings：Offset X/Y | `SelectedDXFSegmentOffsetX/Y`（TwoWay） | `SelectedDXFSegment` 切換時由 `Segment.Offset` 讀入（L6317–6318）；**找不到把輸入值寫回 `Segment.Offset` 的程式** |
| LaserSetting／Control／RCP 設定 + 箭頭按鈕 | `UpdateSegmentSettingCommand`、`Segment_Settings_SetCommand` | 指定該線段的雷射、控制、製程設定 |
| Recipe Information 列表（ToChuck X/Y、CAD X/Y、Offset X/Y、PPType、DXF File…） | `DXFSegmentsListItems`；ToChuck＝`OffsetToChuck` | 輸出。`OffsetToChuck` 在產品專案無讀寫，只用來顯示 |
| 畫布上各 DXF | `PositionX/PositionY`（`Canvas.Left/Top`） | 畫面位置 = ChuckOffset 推出的結果 |

與其他頁面的關聯：Canvas 上建立的 `RecipeManager` 與 Recipe 頁產生的同屬 `RecipeManagerList`，所以兩邊內容會互相覆蓋（Recipe 頁 Apply 會 `Clear()` 再填入）。Canvas 頁的 ChuckOffset 目前只影響畫布顯示位置與 Log（L3312），沒有進入 AUTO RUN 的座標公式。

## 7. 獨立視窗

- **Recipe Editor（`RecipeEditorView.xaml`）**：編輯 XAML 腳本中的 Step 屬性。`MoveAxesStep X/Y`、`MotionStep X(Position)/Y(Dep. Position)/Axis/DependencyAxis`、`MovePathStep Source` 等。這裡的 X、Y 是腳本寫死的絕對座標，不加 LaserOffset（只有 `MovePathStep` 來源路徑的頂點才由 `pathProvider` 加 LaserOffset）。
- **資料庫視窗（`DataBaseWindow.xaml`，唯讀）**：直接顯示 `Motion_Positions`（僅 Position_x/y/z）、`Recipe_List`（`PosX/PosY`、`PitchX/Y`、`Diameter`）等表。

## 8. 沒有接上的位置相關項目

| 項目 | 狀況 |
|---|---|
| `RP_PositionX/Y_Value` | 有輸入框、有預設值，無運算讀取 |
| `SelectedDXFSegmentOffsetX/Y` | 有 TwoWay 輸入框，無寫回 |
| `OffsetToChuck` | 只顯示，無讀寫 |
| `IsZAxisEnabled` | 只有屬性 |
| `EngStageGoCommand` | 定義了（含 Z/R/T1），無人綁定 |
| `MotionControlPanelModel`（含 Z/R Jog） | 頁面被註解，無人建立 |
| Home 的 Stage 位置列、DXF 畫布 TransX/Y 與 MousePos 面板 | 整個 Collapsed |
| 2D Mapping 子頁（StartX/Y、PitchX/Y、CountX/Y） | 左側按鈕 Collapsed |

## 9. 其他觀察（尚未判斷對錯）

1. **速度計算與 Pitch 的關聯**：「連續流程」（L1260 起）與 AUTO RUN（L3189–3190）都用 `RP_PitchX/Y_Value` 算 `velX/velY`。在 AUTO RUN 路徑中，`velX/velY/currentVelX/Y` 之後沒有被使用（算了但未用）；速度實際來自腳本的 `Set_Velocity 200/200`。在連續流程中，`maxVel` 在 L1408 於迴圈**之前**取值（L1418–1419 迴圈更新 velX/velY 對 maxVel 沒有作用），所以速度只取決於 Recipe 頁的 Pitch，與實際頂點間距無關。
2. **T1 起點**：範本 AutoRun 把 T1 移到寫死的 0，而 `T1_Pos_P0` 只有在連續流程（L1392）與 BeamView 流程收尾（L3409–3416）使用。
3. **退料位置有兩套**：Recipe 頁按鈕用 DB 的 `XY_Pos_Unload`；範本 AutoRun 結尾寫死 (300, 400)。
4. **Position 這個詞在畫面上有四種含義**：Recipe 頁（無運算的輸入）、Canvas 頁（實為 ChuckOffset 增量）、Stage 子頁（DB 點位欄位）、Jog 區（Stage 讀值兼移動指令）。
5. **Type 欄位決定 GO 是否有效，但 Set 對 Offset 三列不看 Type**：Set 對三個 Offset 列依 Name 處理，不受 Type 影響；GO 只看 Type（1–4）。Debug DB 中這些點位 Type 都是 0，所以按 GO 不會動（含 LaserOffset，也不會更新 `MotionToolLastMotion`）。正式機 DB 的 Type 值未知。若 CameraOffset 列的 Type 是 1，GO 會把差值當絕對座標移動，與 To Camera（把差值加到目前讀值）行為不一致。
6. 預覽綠點在 Recipe 頁與 Home 頁共用同一個 `DXFVM`，更新來源有兩個：`SyncSpotLightToStage`（讀 Stage）與 ACS 任務訊息（讀任務目標）。
