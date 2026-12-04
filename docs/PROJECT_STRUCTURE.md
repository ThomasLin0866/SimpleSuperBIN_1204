# SimpleSuperBIN 專案結構與 UI 流程

> 依 `main` @ `da26d35` 的實際程式碼整理（2026-12-04）。
> 本文件記錄「已讀過的程式」；標示「未驗證」者代表尚未讀碼確認。

## 1. 解決方案概觀

- 主程式：`SimpleSuperBIN\SimpleSuperBIN_472`（WPF，.NET Framework 4.8，x64，舊式 csproj）。
- 共用類別庫：`SimpleSuperBIN\SimpleSuperBIN_DLL`（列舉、介面、RecipeXmlParser）。
- 外部硬體 DLL（同層 `C:\cs_projects\Win_*`，各自獨立 repo）：
  ACSController、DXFConverter、IOController、LaserControl、RemoteControl、
  BeamView、EnergyMax、SerialControl、SuperBBase（DLL + 472）、RealSense、VisionControl。
- 廠商 SDK：`ACS.SPiiPlusNET`（SPiiPlus ADK v3.13.01）、Advantech DAQNavi（由 `C:\cs_projects\Directory.Build.props` 提供 ReferencePath）。
- NuGet：CommunityToolkit.Mvvm、IxMilia.Dxf、Microsoft.Extensions.DependencyInjection、Newtonsoft.Json、OxyPlot.Wpf、System.Data.SQLite.Core。
- 命名空間為 `SimpleSuperbIN_472`（b 小寫）、`SimpleSuperbIN_DLL`。
- 只支援 x64 建置（sln 只有 Debug|x64、Release|x64）。
- `ARCHITECTURE.md` 為「目標設計」（.NET 10、分層、plugin），**不是**現況。

## 2. 目錄結構（SimpleSuperBIN_472）

| 目錄 | 內容 |
|---|---|
| 根 | `App.xaml(.cs)` 進入點與 DI；`MainWindow.xaml(.cs)` 主視窗 Shell |
| `Configuration\` | `IAppConfiguration` / `IniAppConfiguration`：INI 與路徑 |
| `Data\` | `ISQLiteRepository` / `SQLiteRepository`：SQLite 存取 |
| `Module\` | `DataBaseModule`、`LaserControlModule`、`EnergyMaxModule`、`IOControlModule`：硬體/DB 包裝 |
| `Model\` | `RecipeManager`（加工列）、`ProcessingUnitBuilder`（建立加工單元） |
| `Recipes\` | Recipe 腳本引擎：`RecipeDefinition`、`RecipeFactory`、`RecipeManagerService`、`RecipeRuntimeContext`、`Steps\FlowStep.cs`；範本 `AutoRun/Initialize/BeamView/EnergyMax.xaml` |
| `FlowControl\` | `TaskFlowControl` 排程器、`FlowTask`/`DelayTask`、`TaskFlowControlMessage` |
| `ViewModel\` | MainWindow / Login / RecipeManagePage / RecipeEditor / MotionControlPanel / CanvasPage / DataBase / StatusAlert / ErrorCodeAlert / LogMessageControl；`ControlModel\`（AlertTower、Clock） |
| `View\` | 視窗：Login、AdminStartupOption、StartupProgress、StatusAlert、ErrorCodeAlert、DataBase、RecipeEditor |
| `View\Pages\` | MainPage、RecipeManagePage、LaserPage、CameraPage、CanvasPage |
| `View\UserControls\` | AlertTowerUserControl、ClockControl、SteeringWheelPanel |
| `Framework\`、`Theme\` | 自訂控制項、樣式附加屬性、圖示/ToggleSwitch 資源 |
| `Enum\`、`Event\` | 本專案列舉與 Messenger 訊息 |

規模（行數）：`MainWindowViewModel.cs` 約 5,559 行（God object）、`MainWindow.xaml` 2,382 行、`RecipeEditorView.xaml` 1,077 行、`RecipeManagePageModel.cs` 908 行、`SQLiteRepository.cs` 705 行、`FlowStep.cs` 659 行。

## 3. 啟動流程（App.xaml.cs）

1. `ShutdownMode = OnExplicitShutdown`（登入視窗關閉不會結束程式）。
2. 建立 DI：`IMessenger`(WeakReferenceMessenger.Default)、`IAppConfiguration`(Ini)、`LogMessageControlModel`、`ISQLiteRepository`、`TaskFlowControl`、`RecipeFactory`、`RecipeManagerService`、單例 `MainWindowViewModel`。
3. `vm.InitializeForLoginAsync()`：只初始化 SQLite 與 `LoginWindowViewModel`（帳號資料）。
4. 迴圈：
   - 顯示 `LoginWindowView`（模態），失敗則 `Shutdown`。
   - 依 `UserMode` 設定啟動選項視窗：

	 | UserMode | 角色 | 可編輯選項 | 可儲存 | 需選取檔案 |
	 |---|---|---|---|---|
	 | 0 | Admin | 是 | 是 | 否 |
	 | 1 | Engineer | 是 | 否 | 是 |
	 | 2 | Operator | 否 | — | 是 |

   - `AdminStartupOptionWindow`：可關閉程式，或回傳 false 回到登入。
   - `StartupProgressWindow` + `vm.InitializeAfterLoginAsync(options)`。
5. 顯示 `MainWindow`，`ShutdownMode = OnMainWindowClose`。
6. `DispatcherUnhandledException`：顯示訊息框＋`Debugger.Break()`；`OnExit` Dispose DI。

### InitializeAfterLoginAsync 順序
1. 重設 abort 旗標，註冊 FlowControl 進度事件，`StartFlowControlAsync()`。
2. UI 執行緒上：`InitializeCommands()`，再依啟動功能旗標依序初始化（未勾選則記 Log「Skipped」）：

   | 功能旗標（INI 檔名） | 初始化方法 |
   |---|---|
   | IOCard.ini | InitializeIOControls |
   | MotionData.ini | InitializeMotionControls（ACS） |
   | Vision.ini | InitializeVisionControls |
   | PowerMeter.ini | InitializeSerialControls |
   | RemoteControl.ini | InitializeRemoteControls |
   | DXF.ini | InitializeDXFControls |
   | LaserControl.ini | InitializeLaserControls |
   | BeamView.ini | InitializeBeamViewControls |
   | EnergyMax.ini | InitializeEnergyMaxControls |

3. 建立 `RecipeManagePageModel`、`StatusAlertWindowViewModel`、`ErrorCodeAlertWindowViewModel`、`RecipeRuntimeContext`（Acs/IO/Laser/EnergyMax/BeamView/AxisX=0/AxisY=1/IsAbortRequested）、`RecipeEditorViewModel`、`ClockControlModel`、UI 集合與圖表、Timer。
4. 執行 `Initialize.xaml` 初始化 Recipe（`RunInitializeRecipeAsync`）；失敗 → `_InitializationRecipeFailed = true` 並回報進度「Failed」。成功 → `_IsInitialized = true`。

## 4. 主視窗 UI 與頁面導覽

### 版面（MainWindow.xaml）
- Row 0 Title：`AlertTowerUserControl`、`ClockControl`。
- Row 1 MainBar：一排 RadioButton，`SelectPageTypeCommand` + `PageEnum` 參數。
- Row 2 TabMain（高 850）：`TabControl`，`SelectedIndex = TabMainSelectedIndex`。

### MainBar 按鈕 → 行為（`SelectPageType`）

| PageEnum | 行為 |
|---|---|
| User | 開 `LoginWindowView`（模態），可切換使用者 |
| Recipe | TabMain=0（`RecipeManagePage`），同步 `RP_PositionX/Y` 為 LaserOffset 位置 |
| Home | TabMain=1：DXF 畫布（`DxfCanvasUserControl`）、重設視圖、關閉 SpotLight、刷新 BeamView profile |
| Engineer | TabMain=2：工程師子頁 |
| Canvas | TabMain=3 |
| Manual | TabMain=4 |
| Analysis | TabMain=5 |
| Log | TabMain=6 |
| Errors | 開 `ErrorCodeAlertWindow`（模態） |
| Status | TabMain=8 |
| Process | 開 `RecipeEditorView`（模態，Recipe 腳本編輯器） |
| DataBase | 開 `DataBaseWindow`（模態，編輯 12 張表的複本），關閉後回 Home |
| Exit | 加入雷射關閉任務 + Wait → 存 Log → `Dispose()` → `Shutdown()` |

各按鈕可用性由 `SpPageEnabled_*`（`GetEnabledByUserMode`，依 DB `AuthorityByUserLevel`）決定。

### Engineer 子頁（TabEng，`SelectEngPageType`）
TabEngSelectedIndex：0 Stage（MotionController）、1 Camera（Vision）、2 Laser、3 Point Sensor、4 LCI & Galvo、5 Digital IO、6 2D Mapping、7 System、8 SuperbCON2.0、9 BeamView、10 EnergyMax。
`UpdateCurrentEngSubPageViewModel` 目前只對 MotionController / Vision / Laser / BeamView 指派 `CurrentEngSubPageViewModel`，其餘為 null。
> 注意：`EngSubPageEnum` 含 PowerMeter、EFEM、Canvas 等，但 `SelectEngPageType` 未處理；TabEng 另有一個 "Canvas" TabItem（xaml 1835 行）。

### RecipeManagePage（Recipe 加工頁）
- Tab「Sample Recipes」：Laser 設定（LaserSettingName、Wavelength 355/532/1064nm、Energy、Attenuator、Pulse Duration、Repetition Rate、Burst Type/Count）、Profile Name；工具列 Load / Apply / Save / Save As（`RecipeToolsCommand`）。
- Tab「Customize Recipes」：加工列清單（Row Index、Position Y、Points 數量、Attenuators、Energies、BurstCounts）。
- 另有 Stage（UnLoad Pos）、真空 ON/OFF、裝置狀態（Device/Laser Power/Interlock 等）。

### 對話視窗
Login、AdminStartupOption、StartupProgress、StatusAlert（確認/警告）、ErrorCodeAlert、DataBase、RecipeEditor。

## 5. MainWindowViewModel（協調中心）

建構子：保存 DI 物件；註冊 14 種 Messenger 訊息；建立 ACS 服務鏈（`AcsApiAdapt` → `BufferControlService`/`MotionControlService`/`IOControlService` → `AcsControllerService`）。

Region 地圖（約略起始行）：Constructor/Lifecycle 109、關閉清理 360、啟動進度/功能選項 566、模組初始化 949（`InitializeCommands` 975）、UI 初始化 2690、FlowControl/Recipes 2877、Navigation 3379、PropertyChanged 3535、Messenger handlers 3673、IO/Status/`CheckStatusAsync` 4204–4300、檔案/資料 4618、安全/狀態輔助 4850、欄位 5109、屬性 5225、Commands 5581 之後依功能分區（Serial/Motion/DIO/Vision/SQLite/DXF）。

主要命令：`SelectPageTypeCommand`、`SelectEngPageTypeCommand`、`FlowControlAutoRunCommand`/`StopCommand`/`ContinueCommand`、`LoadDXFFileCommand`、`Save/ParameterCommand`、`Mapping2D_*`、`EngStage*`、`Vision*`、`SaveLogFileCommand`。

## 6. Recipe 腳本引擎與 FlowControl

- `RecipeDefinition`（XAML 根，`Steps : List<RecipeStep>`）；`RecipeStep : NotifyObjectBase`，成員 `Validate(ctx)`、`BuildTasks(ctx)`。
- `RecipeFactory`：`LoadFromXaml/Text`、`Validate`、`Compile`。`RecipeManagerService`：`Load` → `Enqueue`（驗證通過後把所有 Task 丟進 `TaskFlowControl`）。
- Step 共 10 種，皆在 `Recipes\Steps\FlowStep.cs`：FlowStep、DelayStep、MovePathStep、MoveAxesStep、MotionStep、LaserStep、RunBufferStep、DIOStep、BeamViewStep、EnergyMaxStep。
- `TaskFlowControl`：`AddTask`、`StartAsync(token)`、`Pause/Resume/Stop/Abort/Clear`；事件 `TaskStarted/Completed/Failed`；屬性 `IsRunning/IsPaused/IsBusy/QueueTaskCount/FinishedTaskCount/CurrentTask/PendingTasks`。
- 中止：`_FlowControlAbort` / `_FlowControlRunningAbort` → `ctx.IsAbortRequested`。
- AutoRun（`FlowControl_Insert_AutoRun`，約 3092 行）：先跳出確認視窗 → 檢查 `RecipeManagerList` 是否為空（空則警告「製程未選取」）→ 依 Recipe 列與設備狀態組 Task。
- Recipe 腳本範本（`Recipes\*.xaml`）：`AutoRun`（Flow Start → 移動 → Laser OFF → PGConfig 532nm → Attn=0 → Run + Warmup 5s → …）、`Initialize`、`BeamView`、`EnergyMax`。

## 7. Messenger 訊息（MainWindowViewModel 註冊）

VisionTaskCommand、LightControlTaskCommand、RemoteControlTaskCommand、RealSenseUserControl、LogMessage、StatusAlertMessage、EnergyMaxTaskCommand、LaserTaskCommand、ACSTaskCommand、TaskFlowControlMessage、IOControlEventData、AxisEventData、LoginWindowMessage、BeamViewTaskCommand。

## 8. 資料與設定

- 執行期目錄：`<exe>\Files\`（`AppDomain.CurrentDomain.BaseDirectory`）。
- `superbcon.dat`（SQLite）。表：Account、AuthorityByUserLevel、LCI_Galvo_Control、Laser_Setting、PWMeasurement、Dio_Setting、Error_List、Gauge_Limits、Motion_Positions、Motion_Setting、Recipe_List、Statistics。
- INI：Vision、PressureMeter、DXF、LaserControl、BeamView、IOCard、EnergyMax（皆在 `Files\`）。
- `Files\Recipes\`：程式實際讀取的腳本。專案內 `Recipes\*.xaml` 為 `None` 項目，未設 `CopyToOutputDirectory`，改原始檔不會自動更新輸出目錄。
- `IAppConfiguration` 提供：DB 路徑、BeamView/EnergyMax IP/Port、Vision/Light、DXF 控制項參數、Laser 模組/型號、ACS IP、IO 板卡名稱/索引與各埠數上限。

## 9. 已知問題與待確認

1. csproj 目標框架為 v4.8，仍參照 NuGet `Microsoft.NETFramework.ReferenceAssemblies.net472`（疑似遺漏）。
2. `_InitializationRecipeFailed`（`MainWindowViewModel`）有指派但從未被讀取（CS0414）；初始化 Recipe 失敗時，`InitializeAfterLoginAsync` 直接 return，`App` 仍會顯示主視窗（未驗證 App 端是否檢查）。
3. `Win_DXFConverter` 刻意停在 `da2725f`，不可 `git pull`（新版 `SaveDxfFile` 簽章不相容）。
4. `UpdateCurrentEngSubPageViewModel` / `SelectEngPageType` 對 `EngSubPageEnum` 的覆蓋不完整。
5. `MainWindowViewModel` 約 5.5k 行、集中所有責任，維護成本高。
6. `MainWindow.xaml.cs` 的 DXF 拖曳邏輯含 `Console.WriteLine` 偵錯輸出。

## 10. 文件索引與尚未閱讀範圍

### 外部 repo（`docs\EXT_*.md`）
- `EXT_Win_ACSController.md`、`EXT_Win_SuperBBase.md`、`EXT_Win_LaserControl.md`、`EXT_Win_IOController.md`
- `EXT_Win_SerialControl.md`（BeamView／EnergyMax）、`EXT_Win_RemoteControl.md`、`EXT_Win_VisionControl.md`
- `EXT_Win_DXFConverter.md`（pinned `da2725f`，不可 pull）

### 主程式模組（`docs\MODULE_*.md`）
- Recipe：`MODULE_RecipeEditor.md`、`MODULE_RecipeFactory_RecipeDefinition.md`、`MODULE_FlowStep_Steps.md`、`MODULE_RecipeManagePage.md`、`MODULE_WaferPathGenerator.md`
- 流程：`MODULE_FlowControl.md`、`MODULE_FlowControl_Insert_BeamView.md`、`MODULE_CheckStatusAsync.md`
- 視窗：`MODULE_LoginWindow.md`、`MODULE_DataBaseWindow.md`、`MODULE_StatusAlert_ErrorCodeAlert.md`
- 死碼／停用：`MODULE_CanvasPage.md`、`MODULE_MotionControlPanel.md`、`MODULE_Mapping2D.md`（`Mapping2D_*` 命令開頭皆 `return;`，已停用）

### 尚未閱讀／未完成
- 本 checkout 尚未實際建置驗證。
- 疑點清單皆為讀碼推論，尚未實測（如 MoveDelayMs 單位、AcsMoveTask 對逾時的實際用法）。
