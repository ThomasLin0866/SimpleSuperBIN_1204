# SimpleSuperBIN 完整專案文件（結構、UI 流程、模組、風險）

> 依 `main` @ `da26d35`（與 `origin/main` 相同）實際讀碼整理，2026-12-04。
> 讀碼與文件整理為主，**尚未在此 checkout 建置或執行**；標示「未驗證／推測」者為讀碼推論。
> 每個主題的細節在 `docs\EXT_*.md`（外部 repo）與 `docs\MODULE_*.md`（主程式模組），本文件為總覽與索引。

## 目錄
1. 系統概觀　2. 解決方案與 repo　3. 主程式目錄結構　4. 架構與執行時期關係　5. 啟動流程　6. 主視窗與 UI 流程　7. MainWindowViewModel　8. Recipe 腳本引擎　9. FlowControl 任務管線　10. 硬體 DLL 概要　11. 狀態監控與錯誤處理　12. 資料與設定　13. Messenger 訊息　14. 死碼與停用功能　15. 跨模組風險與待確認　16. 開發環境與 Git　17. 文件索引　18. 與 CLAUDE.md 不一致之處　19. 尚未驗證

---

## 1. 系統概觀
工業雷射加工／量測控制系統（WPF + MVVM，.NET Framework 4.8，x64）。操作流程：登入（三級權限）→ 依權限選啟動功能 → 初始化硬體（ACS 軸控、I/O、雷射、BeamView、EnergyMax、視覺、遠端控制、DXF）→ 執行 `Initialize.xaml` 初始化 Recipe → 主視窗：產生晶圓加工路徑（Recipe 加工頁）、DXF 畫布、自動加工（AutoRun）、雷射光斑量測（BeamView）、功率量測（EnergyMax）、工程師手動操作、Log／錯誤／狀態。

核心設計：**Recipe XAML 腳本 → Step 組裝 Task → `TaskFlowControl` 單一 FIFO 佇列依序執行 → 結果經 Messenger 回到 `MainWindowViewModel`**。

## 2. 解決方案與 repo
- 主 repo：`SimpleSuperBIN`（origin `SuperbIN-Git/SimpleSuperBIN`，只讀；`mine` = `ThomasLin0866/SimpleSuperBIN_1204`，`main` 追蹤 `mine/main`）。
  - `SimpleSuperBIN_472`：主程式（WPF，舊式 csproj，命名空間 `SimpleSuperbIN_472`，b 小寫）。
  - `SimpleSuperBIN_DLL`：共用列舉、介面、`RecipeXmlParser`。
- 外部 repo（`C:\cs_projects\Win_X\Win_X\<project>`，各自追蹤公司 `origin/main`）：

| repo | 提供 | 本機 commit | 文件 |
|---|---|---|---|
| Win_ACSController | ACS 軸控、I/O、Buffer、`MappingModel` | e496cf8 | `EXT_Win_ACSController.md` |
| Win_SuperBBase | `NotifyObjectBase`、`RelayCommand`、`IDeviceTask`、Helpers／Converters、UI 基礎 | 51ff1c4 | `EXT_Win_SuperBBase.md` |
| Win_LaserControl | `ILaserService`、`LaserTask` | bcda4e2 | `EXT_Win_LaserControl.md` |
| Win_IOController | DIO、`IOTask`、`IIOAdapt` | 524bbd9 | `EXT_Win_IOController.md` |
| Win_SerialControl | BeamView／EnergyMax／Serial（TcpClient、`BeamViewTask`、`EnergyMaxTask`） | df03dbc | `EXT_Win_SerialControl.md` |
| Win_RemoteControl | 遠端控制（PowerMeter.rcp） | 35c2467 | `EXT_Win_RemoteControl.md` |
| Win_VisionControl | 視覺／RealSense／光源 | c4ba5fc | `EXT_Win_VisionControl.md` |
| Win_DXFConverter | DXF 解析、`DxfCanvasUserControlModel` | **da2725f（刻意鎖定，不可 pull）**；origin 為 caaf5a6，落後 4 | `EXT_Win_DXFConverter.md` |

  鎖定原因：`73d60df` 把 `SaveDxfFile(ulong, string)` 改成 `SaveDxfFile(List<ulong>, string, string recipeName="")`；`MainWindowViewModel`（約 4717 行）仍用 `ulong` 呼叫，更新後建置失敗（CS1503）。
- 廠商 SDK：`ACS.SPiiPlusNET`（SPiiPlus ADK v3.13.01）、Advantech DAQNavi（`C:\cs_projects\Directory.Build.props` 設 ReferencePath）。
- NuGet：CommunityToolkit.Mvvm、IxMilia.Dxf、Microsoft.Extensions.DependencyInjection、Newtonsoft.Json、OxyPlot.Wpf、System.Data.SQLite.Core。
- 只支援 `Debug|x64`／`Release|x64`；Any CPU 會找不到外部 DLL（MC1000）。
- `SimpleSuperBIN.sln`（15 個專案，皆 x64；已於 2026-12-04 對照 sln 與主程式 csproj）：

| # | 專案 | 來源 repo |
|---|---|---|
| 1 | `SimpleSuperbIN_472`（主程式，輸出 exe） | 本 repo |
| 2 | `SimpleSuperbIN_DLL` | 本 repo |
| 3 | `Win_SuperBBase_DLL` | Win_SuperBBase |
| 4 | `Win_SuperBBase_472`（UI 基礎元件） | Win_SuperBBase |
| 5 | `Win_ACSController_472` | Win_ACSController |
| 6 | `Win_LaserControl`（與下一項不同專案） | Win_LaserControl |
| 7 | `Win_LaserControl_DLL`（`ILaserService`、`LaserTask`） | Win_LaserControl |
| 8 | `Win_IOController_DLL` | Win_IOController |
| 9 | `Win_SerialControl_DLL` | Win_SerialControl |
| 10 | `Win_BeamView_DLL` | Win_SerialControl |
| 11 | `Win_EnergyMax_DLL` | Win_SerialControl |
| 12 | `Win_RemoteControl_DLL` | Win_RemoteControl |
| 13 | `Win_VisionControl_DLL` | Win_VisionControl |
| 14 | `Win_RealSense_DLL` | Win_VisionControl |
| 15 | `Win_DXFConverter_DLL` | Win_DXFConverter |

  - 主程式以 `ProjectReference` 直接參照其中 13 個（#3–#15）加 `SimpleSuperbIN_DLL`，路徑為 `..\..\..\Win_X\Win_X\<專案>`（相對 `SimpleSuperBIN_472`，上三層即 `C:\cs_projects\`）；方案沒有另設專案建置相依。
  - sln 內大小寫為 `SimpleSuperbIN_472.csproj`，磁碟上為 `SimpleSuperBIN_472.csproj`，Windows 不分大小寫，不影響建置。
  - 外部 repo 還有**未納入 sln、不會被建置**的專案：`Win_*_472` 變體（DXF、IO、RealSense、VisionControl）、`Win_EnergyMax`、`Win_SerialControl`、`Win_LaserControl_Test`、`Win_SerialControl_Test`、`EasyMotion`、`DXFService`、`CEKSPLA`、`Win_Nimma_DLL`、`Win_Precitech_DLL`、`SuperbinAPI` 等（僅依 csproj 檔名掃描，內容未讀）。
  - 所有專案目標框架為 v4.8；`CEKSPLA`、`Win_Nimma_DLL`、`Win_RealSense_472`、`Win_VisionControl` 為 v4.7.2（皆不在 sln 內）。
- 廠商 SDK 解析：`Directory.Build.props` 的 `ReferencePath` 指向 ACS（`ACS.SPiiPlusNET.dll`）與 Advantech（`Automation.BDaq4.dll`）目錄，兩個目錄與 DLL 在此機器上存在。主程式與 `Win_ACSController_472` 引用 ACS，`Win_IOController_DLL` 引用 BDaq；主程式的 ACS `HintPath` 是 7 層 `..\` 的相對路徑，超出磁碟根目錄時會停在 `C:\`，因此仍解析到 `C:\Program Files (x86)\...`（推論，未建置驗證）。
- 主程式 csproj 仍有 `PackageReference Microsoft.NETFramework.ReferenceAssemblies.net472` 1.0.3（已存在於本機 NuGet 快取），與 v4.8 目標框架不一致，見 §15。
- `ARCHITECTURE.md` 為目標設計（.NET 10、plugin），**不是現況**。

## 3. 主程式目錄結構（SimpleSuperBIN_472）

| 目錄 | 內容 |
|---|---|
| 根 | `App.xaml(.cs)` 進入點與 DI；`MainWindow.xaml(.cs)` 主視窗 Shell（DXF 拖曳） |
| `Configuration\` | `IAppConfiguration`／`IniAppConfiguration`：INI 與路徑 |
| `Data\` | `ISQLiteRepository`／`SQLiteRepository`（737 行） |
| `Module\` | `DataBaseModule`、`LaserControlModule`、`EnergyMaxModule`、`IOControlModule` |
| `Model\` | `RecipeManager`（加工列）、`WaferPathGenerator`、`ProcessingUnitBuilder` |
| `Recipes\` | `RecipeDefinition`、`RecipeFactory`、`RecipeManagerService`、`RecipeRuntimeContext`、`Steps\FlowStep.cs`（791 行，10 個 Step）；範本 `AutoRun/Initialize/BeamView/EnergyMax.xaml` |
| `FlowControl\` | `TaskFlowControl`（436 行）、`FlowTask`／`DelayTask`、`TaskFlowControlMessage` |
| `ViewModel\` | `MainWindowViewModel`（約 6,332 行）、`RecipeManagePageModel`（1,012）、`RecipeEditorViewModel`（753）、`LoginWindowViewModel`（353）、`ErrorCodeAlertWindowViewModel`、`StatusAlertWindowViewModel`、`DataBaseWindowViewModel`、`LogMessageControlModel`、`CanvasPageModel`（死碼）、`MotionControlPanelModel`（死碼）；`ControlModel\`（AlertTower、Clock） |
| `View\` | Login、AdminStartupOption、StartupProgress、StatusAlert、ErrorCodeAlert、DataBase、RecipeEditor（1,117 行） |
| `View\Pages\` | MainPage、RecipeManagePage、LaserPage、CameraPage、CanvasPage（死碼） |
| `View\UserControls\` | AlertTower、Clock、SteeringWheelPanel |
| `Framework\`、`Theme\`、`Enum\`、`Event\` | 控制項／樣式、圖示資源、列舉、Messenger 訊息 |

`MainWindow.xaml` 2,390 行。

## 4. 架構與執行時期關係
```
App (DI: Messenger, IAppConfiguration, ISQLiteRepository, TaskFlowControl,
	 RecipeFactory, RecipeManagerService*, LogMessageControlModel, MainWindowViewModel)
  └─ MainWindowViewModel（協調中心）
	   ├─ 硬體服務鏈：AcsApiAdapt → Buffer/Motion/IO Service → AcsControllerService
	   ├─ ILaserService / IBeamViewAdapter / IEnergyMaxAdapter / IIOAdapt / Vision / Remote / DXF
	   ├─ RecipeRuntimeContext（Acs, IOControl, BeamView, Laser/EnergyMax Provider, AxisX/Y, PathProvider, IsAbortRequested）
	   ├─ _FlowControl : TaskFlowControl ──事件──► Messenger ──► MainWindowViewModel
	   └─ 子 VM：RecipeManagePage、RecipeEditor、Login、StatusAlert、ErrorCodeAlert、LogMessageControl、Clock、AlertTower
```
*`RecipeManagerService` 已註冊並注入，但沒有任何程式使用它（見 §14）。

## 5. 啟動流程（`App.xaml.cs`）
1. `ShutdownMode=OnExplicitShutdown`。建立 DI（Messenger=`WeakReferenceMessenger.Default`）。
2. `vm.InitializeForLoginAsync()`：只初始化 SQLite 與 `LoginWindowViewModel`（帳號）。
3. 迴圈：`LoginWindowView`（模態；失敗 → Shutdown）→ 依 `UserMode` 開 `AdminStartupOptionWindow`：

| UserMode | 角色 | 可編輯選項 | 可儲存 | 需選取檔案 |
|---|---|---|---|---|
| 0 | Admin | 是 | 是 | 否 |
| 1 | Engineer | 是 | 否 | 是 |
| 2 | Operator | 否 | — | 是 |

   視窗可關閉程式或回傳 false 回登入。→ `StartupProgressWindow` + `vm.InitializeAfterLoginAsync(options)`。
4. 顯示 `MainWindow`，`ShutdownMode=OnMainWindowClose`。`DispatcherUnhandledException`：訊息框＋`Debugger.Break()`；`OnExit` Dispose DI。

### InitializeAfterLoginAsync 順序
1. 重設 abort 旗標、註冊 FlowControl 進度事件、`StartFlowControlAsync()`。
2. UI 執行緒：`InitializeCommands()`，依功能旗標初始化（未勾選記 Log「Skipped」）：IOCard.ini → IO；MotionData.ini → ACS；Vision.ini；PowerMeter.ini → Serial；RemoteControl.ini；DXF.ini；LaserControl.ini；BeamView.ini；EnergyMax.ini。
3. 建立 `RecipeManagePageModel`、`StatusAlertWindowViewModel`、`ErrorCodeAlertWindowViewModel`、`RecipeRuntimeContext`、`RecipeEditorViewModel`、`ClockControlModel`、UI 集合與圖表、Timer（`InitializeTimers`，狀態計時器 100 ms）。
4. 執行 `Initialize.xaml`（`RunInitializeRecipeAsync`，約 2935–2975）：驗證失敗 → `_InitializationAbortReason` 記錄、回報「Failed」；無任務 → "Skip"；成功 → `_IsInitialized=true`。`_InitializationRecipeFailed` 有指派但從未被讀取（CS0414）。

`Initialize.xaml` 內容：Flow Start → DIO 三點 → Delay 200 → RunBuffer 0／1（X／Y Home）→ `MotionStep Wait_Until_Stop` → 移到 (0,0) → 移到待機 (300,500)…

## 6. 主視窗與 UI 流程
### 版面（`MainWindow.xaml`）
Row 0 Title（AlertTower、Clock）；Row 1 MainBar（RadioButton，`SelectPageTypeCommand` + `PageEnum`）；Row 2 `TabMain`（高 850，`SelectedIndex=TabMainSelectedIndex`）。

### MainBar → 行為（`SelectPageType`）
| PageEnum | 行為 |
|---|---|
| User | 開 `LoginWindowView`（模態），切換使用者 |
| Recipe | TabMain=0（`RecipeManagePage`），同步 `RP_PositionX/Y` 為 LaserOffset 位置 |
| Home | TabMain=1：DXF 畫布、重設視圖、關閉 SpotLight、刷新 BeamView profile |
| Engineer | TabMain=2 工程師子頁 |
| Canvas／Manual／Analysis／Log／Status | TabMain=3／4／5／6／8 |
| Errors | 開 `ErrorCodeAlertWindow`（模態） |
| Process | 開 `RecipeEditorView`（模態，腳本編輯器） |
| DataBase | 開 `DataBaseWindow`（模態，**唯讀**檢視 12 張表），關閉回 Home |
| Exit | 加入雷射關閉任務＋Wait → 存 Log → `Dispose()` → `Shutdown()` |

按鈕可用性由 `SpPageEnabled_*`（`GetEnabledByUserMode`，依 DB `AuthorityByUserLevel`）決定。

### Engineer 子頁（`TabEng`，`SelectEngPageType`）
0 Stage（MotionController）、1 Camera（Vision）、2 Laser、3 Point Sensor、4 LCI & Galvo、5 Digital IO、6 2D Mapping（**功能已停用**）、7 System、8 SuperbCON2.0、9 BeamView、10 EnergyMax。`UpdateCurrentEngSubPageViewModel` 只對 MotionController／Vision／Laser／BeamView 指派 `CurrentEngSubPageViewModel`，其餘為 null；`EngSubPageEnum` 的 PowerMeter、EFEM、Canvas 等未處理。

### Recipe 加工頁（`RecipeManagePage`）
- 「Sample Recipes」：Laser 設定（名稱、波長 355/532/1064nm、Energy、Attenuator、Pulse Duration、Repetition Rate、Burst Type/Count）、Profile Name；Load／Apply／Save／Save As（`RecipeToolsCommand`）。
- 「Customize Recipes」：加工列清單。另有 Stage UnLoad Pos、真空 ON/OFF、裝置狀態。
- 本頁是**晶圓加工路徑產生器**（S-Type／U-Type 蛇形、預覽於 `DxfCanvasUserControlModel`、產生 `RecipeManager` 列），與 RecipeEditor 不同（`MODULE_RecipeManagePage.md`、`MODULE_WaferPathGenerator.md`）。

### 對話視窗
Login、AdminStartupOption、StartupProgress、StatusAlert（確認／警告）、ErrorCodeAlert、DataBase、RecipeEditor（Step 清單＋Step Editor／XAML 兩分頁，每種 Step 一個 DataTemplate）。

## 7. MainWindowViewModel（約 6,332 行，God object）
建構子：保存 DI 物件、註冊 14 種 Messenger 訊息（87–94）、建立 ACS 服務鏈。重要位置（約）：`_FlowControl` 74；`LaserContinueTriggerCommand` 1605；`LaserProfileAutoCommand` 1682；`Mapping2D_*` 1992–2249；`InitializeTimers` 2822；初始化 Recipe 2935；`FlowControl_Insert_AutoRun` 約 3223；`FlowControl_Insert_BeamView` 3240；`CheckDeviceConnections` 3366；`HandleStatusAlertMessage` 3849；`HandleTaskFlowControlMessage` 4066；`HandleLoginWindowMessage` 4142；`CheckStatusAsync` 4300；`IsAxisHomeRequired` 4908；`RequestFlowAbortIfNeeded` 4925；`IsSafetyCriticalError` 4954。（行號會隨修改位移。）
主要命令：`SelectPageTypeCommand`、`SelectEngPageTypeCommand`、`FlowControlAutoRun/Stop/ContinueCommand`、`LoadDXFFileCommand`、`LaserProfileAutoCommand`、`EngStage*`、`Vision*`、`Mapping2D_*`（停用）、`SaveLogFileCommand`。

## 8. Recipe 腳本引擎（`MODULE_RecipeFactory_RecipeDefinition.md`、`MODULE_FlowStep_Steps.md`）
- `RecipeDefinition{Name, Version, Steps}`（XAML ContentProperty）；`RecipeStep : NotifyObjectBase`（`Validate`、`BuildTasks`）。
- `RecipeFactory`：`LoadFromXaml(Text)`／`TryLoadFromXamlText`／`Validate`／`Compile`（惰性，每個 Step 前檢查 `IsAbortRequested`）。
- 實際流程（四處各自 `new RecipeFactory()`）：載入 `<exe>\Files\Recipes\{AutoRun|Initialize|BeamView}.xaml` → `Validate` → `Compile` → `_FlowControl.AddTask`。`EnergyMax.xaml` **沒有任何載入點**，只能由 RecipeEditor 手動開。
- 10 種 Step 全在 `FlowStep.cs`：FlowStep、DelayStep、MovePathStep、MoveAxesStep、MotionStep、LaserStep、RunBufferStep、DIOStep、BeamViewStep、EnergyMaxStep；只有 Motion／RunBuffer／DIO／BeamView／EnergyMax 有 `Validate`。
- `AcsMoveTask` 逾時語意（已讀 `ACSTask.cs` 確認）：`moveTimeout` = 等待「停止」的**上限**（0 → 預設 10 s）；`extraTimeout` = 該 Task 的**最短總時間**（不足部分補 `Task.Delay`）；`preMoveTimeout` = 移動前延遲。因此 `MoveAxesStep`／`MotionStep` 用 `FromSeconds(MoveDelayMs)`（`Initialize.xaml` 的 5000 即 5000 秒上限）與 `MovePathStep` 用毫秒不一致，只在「軸沒有停止」時才會顯現（hang 時等待過久），不會拖慢正常移動。
- 範本：`AutoRun`（Flow Start → 移動 → Laser OFF → PGConfig 532nm → Attn=0 → Run＋Warmup 5s → MovePath …）、`Initialize`、`BeamView`（T1 位置硬編碼）、`EnergyMax`。專案內 `.xaml` 為 `None` 項目、**未複製到輸出目錄**；`bin\x64\Debug\Files\Recipes\` 目前缺 `BeamView.xaml`，而 `FlowControl_Insert_BeamView` 載入時沒有 try/catch。

## 9. FlowControl 任務管線（`MODULE_FlowControl.md`）
- `TaskFlowControl`：`ConcurrentQueue<IDeviceTask>`，單一工作者；`AddTask`、`StartAsync(token)`、`Pause/Resume/Stop/Abort/Clear`；事件 `TaskStarted/Completed/Failed`；屬性 `IsRunning/IsPaused/IsBusy/QueueTaskCount/FinishedTaskCount/CurrentTask/PendingTasks`。完成後把各裝置 Task 的 `TaskCompleted` 轉成 Messenger 訊息（如 `EnergyMaxTaskCommandMessage`，`FlowControl.cs:402`）。
- 中止：`_FlowControlAbort`／`_FlowControlRunningAbort` → `ctx.IsAbortRequested`；`FlowControlToken`＝`_flowControlCts.Token`。
- `FlowControl_Insert_AutoRun`：確認視窗 → `RecipeManagerList` 空則警告 → 載入 AutoRun.xaml 組 Task。
- `FlowControl_Insert_BeamView`（`MODULE_FlowControl_Insert_BeamView.md`）：由 `LaserProfileAutoCommand` 呼叫，只排隊不啟動。
- Task 對應：Flow／Delay → 本專案；Motion／MoveAxes／MovePath／RunBuffer → ACS；Laser → LaserControl；DIO → IOController；BeamView／EnergyMax → SerialControl。

## 10. 硬體 DLL 概要
詳見 `EXT_*.md`。關鍵共通點：多數 Task 在 device 為 null 時**靜默成功**；通訊（BeamView／EnergyMax）為 TcpClient，需先確認 IP/Port。`Mapping2D_*` 使用的 `MappingModel` 目前不會被執行。

## 11. 狀態監控與錯誤處理（`MODULE_CheckStatusAsync.md`、`MODULE_StatusAlert_ErrorCodeAlert.md`）
- `_CheckMachineStatusTimer`（`DispatcherTimer` 100 ms，async Tick）→ `CheckStatusAsync()`：輪詢設備狀態與錯誤碼，對應 `StatusAlertWindow`（確認／警告）與 `ErrorCodeAlertWindow`（錯誤清單）。
- 安全錯誤處理：`IsSafetyCriticalError` → `RequestFlowAbortIfNeeded` → 停雷射、中止 Flow、跳視窗。**DEBUG 組建不中止**：`RequestFlowAbortIfNeeded` 只寫 Debug 輸出，`IsSafetyCriticalError` 回傳 false。
- `IsErrorCheckByPass` 旗標會同時停用雷射停止、對話框與中止。
- `CheckStatusAsync` 可重入：Tick 為 async 且不等上一次完成。
- `StatusAlertMessage` 實際型別為 `StatusAlertMessage(LaserTaskCommand)`，不是 CLAUDE.md 範例的 `(string, ButtonType)`。

## 12. 資料與設定
- 執行期目錄 `<exe>\Files\`：`superbcon.dat`（SQLite；表：Account、AuthorityByUserLevel、LCI_Galvo_Control、Laser_Setting、PWMeasurement、Dio_Setting、Error_List、Gauge_Limits、Motion_Positions、Motion_Setting、Recipe_List、Statistics）、INI（Vision、PressureMeter、DXF、LaserControl、BeamView、IOCard、EnergyMax）、`Recipes\`（腳本＋`PowerMeter.rcp`）。
- `IAppConfiguration`：DB 路徑、BeamView／EnergyMax IP/Port、Vision/Light、DXF 參數、Laser 模組/型號、ACS IP、IO 板卡與各埠上限。
- 帳號密碼為**明碼**存 DB／比對（`MODULE_LoginWindow.md`）。
- 子 VM 取得 DB 快照（`AccountDatas` 等 ObservableCollection）而非直接存取 DB。

## 13. Messenger 訊息（`MainWindowViewModel` 註冊）
VisionTaskCommand、LightControlTaskCommand、RemoteControlTaskCommand、RealSenseUserControl、LogMessage、StatusAlertMessage、EnergyMaxTaskCommand、LaserTaskCommand、ACSTaskCommand、TaskFlowControlMessage、IOControlEventData、AxisEventData、LoginWindowMessage、BeamViewTaskCommand。

## 14. 死碼與停用功能
| 項目 | 狀態 |
|---|---|
| `CanvasPageModel`／`CanvasPage` | 全專案無人使用（`MODULE_CanvasPage.md`） |
| `MotionControlPanelModel` | 只剩 `MainWindow.xaml` 被註解的 DataTemplate（`MODULE_MotionControlPanel.md`） |
| `Mapping2D_*` | 三個命令開頭 `return;`，UI 按鈕無效；`MappingModel.InitialRefferencePointArray` 另有陣列長度／索引問題（`MODULE_Mapping2D.md`） |
| `RecipeManagerService` | DI 註冊並注入，`_RecipeManager` 從未使用 |
| `EnergyMax.xaml` | 無載入點 |
| `RunBufferStep.ParseBuffer`、`MovePathStep.CornerAngleThresholdDeg／CornerExtraDelayMs` | 宣告但未使用 |
| `StartAsync_Backup`、`&& false` 區塊 | 殘留 |

## 15. 跨模組風險與待確認（未實測）
1. **安全**：DEBUG 組建不會因安全錯誤中止；`IsErrorCheckByPass` 一鍵停用保護；`CheckStatusAsync` 可重入。
2. **Recipe 靜默失敗**：Step 缺 `Validate` 且設備缺少時 `BuildTasks` `yield break`／Task 靜默成功 → 流程變短而不報錯；`FlowStep` 不檢查 Abort。
3. **部署**：`Files\Recipes\*.xaml` 不隨建置複製；`BeamView.xaml` 缺檔時 `FlowControl_Insert_BeamView` 會丟未處理例外；範本含硬編碼位置（T1=7200、待機 300,500）。
4. **逾時單位不一致**：見 §8；`MovePathStep.extraTimeout` 取 `ctx.DefaultTimeoutMs`(10) 而非 `ExtraDelayMs`。
5. **MVVM 違規**：ViewModel 直接用 `MessageBox`、檔案對話框、`new XxxWindow().ShowDialog()`。
6. **維護性**：`MainWindowViewModel` 6.3k 行；Recipe 載入／編譯流程複製四份；硬編碼字串／索引多；`SetProperty` 與 `OnPropertyChanged` 重複呼叫；部分中文註解為亂碼（可能編碼問題，未驗證）。
7. **啟動**：`_InitializationRecipeFailed` 未被讀取，初始化 Recipe 失敗時主視窗仍顯示（未驗證 App 端是否檢查）；啟動時自動執行初始化 Recipe 並移動平台是否預期待確認。
8. **UI／導覽**：`SelectEngPageType` 對 `EngSubPageEnum` 覆蓋不完整；DataBaseWindow 名稱為「編輯」但實為唯讀。
9. **權限／資料**：明碼密碼；UserMode 與 AuthEnum 對應見 §18。
10. **建置**：csproj `TargetFrameworkVersion=v4.8` 仍參照 `Microsoft.NETFramework.ReferenceAssemblies.net472`（疑似升級遺漏，未驗證）。
11. **DXF 鎖定**：見 §2，不可 pull；採用新版需同步改 `SaveDxfFile` 呼叫端並與 WilburLin 確認原點／Offset 行為。

## 16. 開發環境與 Git
- 目錄需為 `C:\cs_projects\<repo>\SimpleSuperBIN\SimpleSuperBIN_472`，與 `Win_*` 同層（csproj 以 `..\..\..\` 相對參照）。
- 建置：Visual Studio、`Debug|x64`。VS Code C# Dev Kit 對舊式 csproj 支援有限。
- Git：`origin`＝公司 repo（只讀），`mine`＝個人 repo；`git pull origin main` 才取公司最新；`push.default=current`；SSL 錯誤時 `git config --global http.sslBackend schannel`。`Win_DXFConverter` 不要 pull。

## 17. 文件索引
**外部 repo**：`EXT_Win_ACSController.md`、`EXT_Win_SuperBBase.md`、`EXT_Win_LaserControl.md`、`EXT_Win_IOController.md`、`EXT_Win_SerialControl.md`、`EXT_Win_RemoteControl.md`、`EXT_Win_VisionControl.md`、`EXT_Win_DXFConverter.md`
**Recipe**：`MODULE_RecipeEditor.md`、`MODULE_RecipeFactory_RecipeDefinition.md`、`MODULE_FlowStep_Steps.md`、`MODULE_RecipeManagePage.md`、`MODULE_WaferPathGenerator.md`
**流程與監控**：`MODULE_FlowControl.md`、`MODULE_FlowControl_Insert_BeamView.md`、`MODULE_CheckStatusAsync.md`
**視窗**：`MODULE_LoginWindow.md`、`MODULE_DataBaseWindow.md`、`MODULE_StatusAlert_ErrorCodeAlert.md`
**死碼／停用**：`MODULE_CanvasPage.md`、`MODULE_MotionControlPanel.md`、`MODULE_Mapping2D.md`

## 18. 與 CLAUDE.md 不一致之處
| CLAUDE.md | 實際 |
|---|---|
| `StatusAlertMessage("警告訊息", ButtonType.OK)` | 型別為 `StatusAlertMessage(LaserTaskCommand)` |
| `RecipeManagerService` 管理目前 Recipe（Current／CurrentPath） | 從未被使用 |
| `DataBaseWindowViewModel`＝「SQLite 資料庫編輯」 | 唯讀檢視 |
| `CanvasPageModel`、`MotionControlPanelModel` 為功能頁／軸控面板 | 死碼 |
| 「`MainWindowViewModel` 約 6,300 行」 | 現為約 6,332 行（舊版 PROJECT_STRUCTURE.md 的 5,559 為過時數字） |
| 各處 `MoveDelayMs` 暗示毫秒 | `MoveAxesStep`／`MotionStep` 實際為秒 |

## 19. 尚未驗證
- 本 checkout 尚未實際建置與執行；所有風險為讀碼推論。
- 各 Win_* repo 的內部細節僅讀到 API 與主要流程層級。
- 未逐一確認所有 Step 屬性的 PropertyChanged 行為、`ModelName` 預設值、`LaserTask`／`IOTask` 在 NULL 輸入時的確切行為。
- 「四發出光」行為、雷射讀值來源、連續移動時程式退出等 CLAUDE.md 待辦仍未釐清。
