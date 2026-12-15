# SimpleSuperBIN — CLAUDE.md
> AI-Assisted Development Guide · WPF + MVVM · 工業雷射量測控制系統
>
> 實際程式結構、UI 流程、各模組細節與已知風險，請先讀 [`docs/PROJECT_STRUCTURE.md`](docs/PROJECT_STRUCTURE.md)（索引含 `docs/EXT_*.md`、`docs/MODULE_*.md`）。
> 本文件為開發規範；若與程式碼不符，以程式碼與 `docs/` 為準。

---

## 目錄
1. [解決方案整體架構](#1-解決方案整體架構)
2. [SimpleSuperBIN_472 專案架構](#2-simplesuperbin_472-專案架構)
3. [Win_SuperBBase_DLL 基礎函式庫架構](#3-win_superbbase_dll-基礎函式庫架構)
4. [外部 DLL 依賴關係圖](#4-外部-dll-依賴關係圖)
5. [核心設計規範](#5-核心設計規範)
6. [Recipe 腳本引擎](#6-recipe-腳本引擎)
7. [FlowControl 任務管線](#7-flowcontrol-任務管線)
8. [訊息通訊規範 (IMessenger)](#8-訊息通訊規範-imessenger)
9. [命名規範](#9-命名規範)
10. [新功能開發 SOP](#10-新功能開發-sop)
11. [常見錯誤與禁忌](#11-常見錯誤與禁忌)

---

## 1. 解決方案整體架構

本系統採用**多 Repository 拆分 DLL** 的 WPF MVVM 架構，
主應用程式 `SimpleSuperBIN_472` 依賴多個硬體控制 DLL，
基礎設施統一由 `Win_SuperBBase_DLL` 提供。

> 下方為「專案名稱」，不一定等於 repo 名稱：`Win_BeamView_DLL`、`Win_EnergyMax_DLL` 位於 `Win_SerialControl` repo，`Win_RealSense_DLL` 位於 `Win_VisionControl` repo。專案與 repo 對照以 `docs/PROJECT_STRUCTURE.md` §2 為準。

```
SuperbCON Solution
│
├── SimpleSuperBIN_472          ← 主應用程式 (WPF, .NET Framework 4.7.2)
│
├── Win_SuperBBase_DLL          ← 基礎框架 (MVVM Base、Helpers、Converters)
├── Win_SuperBBase_472          ← UI 基礎元件 (UserControls、LogMessageControl)
│
├── Win_ACSController_472       ← 運動控制 (ACS SPiiPlus 軸控)
├── Win_LaserControl_DLL        ← 雷射控制 (ILaserService)
├── Win_BeamView_DLL            ← 光斑量測 (IBeamViewAdapter / TcpClient)  [實際在 Win_SerialControl repo]
├── Win_EnergyMax_DLL           ← 能量量測 (IEnergyMaxAdapter / TcpClient) [實際在 Win_SerialControl repo]
├── Win_IOController_DLL        ← I/O 數位輸出入控制
├── Win_SerialControl_DLL       ← 序列埠通訊基礎
├── Win_RemoteControl_DLL       ← 遠端控制介面
├── Win_RealSense_DLL           ← Intel RealSense 相機                     [實際在 Win_VisionControl repo]
├── Win_VisionControl_DLL       ← 視覺控制
└── Win_DXFConverter_DLL        ← DXF 圖檔解析與轉換
```

---

## 2. SimpleSuperBIN_472 專案架構

```
SimpleSuperBIN_472/
│
├── App.xaml / App.xaml.cs          ← 應用程式進入點、資源字典載入
├── MainWindow.xaml / .cs           ← 主視窗 Shell（僅 UI 邏輯，DxfCanvas 拖曳）
│
├── Model/                          ── 資料實體 (POCOs, 不含業務邏輯)
│   ├── AccountModel.cs             # 帳號資料 (No, Account, Password, UserLevel)
│   ├── AuthorityByUserLevelModel.cs# 權限控制表
│   ├── MotionPositionsModel.cs     # 軸位置資料
│   ├── LaserSettingModel.cs        # 雷射設定
│   ├── PWMeasurementModel.cs       # 功率量測設定
│   └── ...                         # SQLite 對應的 POCO 實體
│
├── ViewModel/                      ── 業務邏輯與 UI 狀態
│   ├── MainWindowViewModel.cs      # 主 ViewModel（協調所有子 VM）
│   ├── LoginWindowViewModel.cs     # 帳號切換 / 登入驗證
│   ├── DataBaseWindowViewModel.cs  # SQLite 資料表檢視（唯讀）
│   ├── RecipeEditorViewModel.cs    # Recipe XAML 腳本編輯器
│   └── ControlModel/               # 子功能 UserControl ViewModel
│       ├── BeamViewUserControlModel.cs
│       ├── EnergyMaxUserControlModel.cs
│       ├── MotionDashboardControlModel.cs
│       ├── RecipeManagePageModel.cs
│       └── ...
│
├── View/                           ── XAML 介面（僅 UI 邏輯）
│   ├── Pages/                      # 頁面級 UserControl
│   │   ├── LaserPage.xaml
│   │   ├── RecipeManagePage.xaml
│   │   └── ...
│   ├── UserControls/               # 可重用小元件
│   │   └── UserSwitchView.xaml     # 登入/切換使用者元件
│   ├── RecipeEditorView.xaml       # Recipe 腳本編輯器視窗
│   ├── DataBaseWindow.xaml
│   ├── StatusAlertWindow.xaml
│   └── ErrorCodeAlertWindow.xaml
│
├── Recipes/                        ── Recipe 腳本引擎
│   ├── RecipeDefinition.cs         # XAML 腳本根物件
│   ├── RecipeStep.cs               # 抽象 Step 基底
│   ├── RecipeRuntimeContext.cs     # 執行期硬體服務注入容器
│   ├── RecipeFactory.cs            # XAML 序列化/反序列化、驗證
│   └── Steps/                      # 具體 Step 實作
│       ├── FlowStep.cs             # Flow/Delay
│       ├── LaserStep.cs            # 雷射控制
│       ├── MotionStep.cs           # 單軸移動
│       ├── MoveAxesStep.cs         # 多軸移動
│       ├── MovePathStep.cs         # 路徑移動
│       ├── BeamViewStep.cs         # 光斑取像輸出
│       └── EnergyMaxStep.cs        # 能量掃描量測
│
├── FlowControl/                    ── 任務排程與執行管線
│   ├── TaskFlowControl.cs          # 核心排程器 (Task Queue)
│   ├── FlowTask.cs                 # Flow 控制任務
│   └── ...                         # 各硬體 Task 實作
│
├── Helpers/                        ── 共用工具（本專案擴充）
│   └── Convertor/                  # XAML Converter
│       ├── NullToVisibilityConverter.cs
│       ├── BoolToColorConverter.cs
│       └── StepTypeNameConverter.cs
│
├── Theme/                          ── 視覺主題資源
│   └── *.xaml                      # 色彩、樣式、Icon 資源字典
│
├── Enum/                           ── 本專案枚舉
│   └── ...
│
├── Event/                          ── 本專案 Messenger 訊息定義
│   └── ...
│
└── Files/ (執行期資源，不含在 csproj 編譯)
    ├── superbcon.dat               # SQLite 資料庫
    └── Recipes/                    # XAML 腳本檔案
        ├── AutoRun.xaml
        ├── Initialize.xaml
        └── BeamView.xaml
```

---

## 3. Win_SuperBBase_DLL 基礎函式庫架構

```
Win_SuperBBase_DLL/
│
├── ViewModel/
│   └── NotifyObjectBase.cs         # INotifyPropertyChanged 基底類別
│                                   # 提供 SetProperty<T>() / OnPropertyChanged()
│
├── Helpers/
│   ├── RelayCommand.cs             # ICommand 實作（同步 + AsyncRelayCommand）
│   ├── ExtensionMethod.cs          # 字串、集合擴充方法
│   └── Convertor/
│       └── BoolToVisibilityConvertor.cs
│
├── Model/
│   ├── CIniFile.cs                 # INI 設定檔讀寫
│   ├── Crypt/SuperbCrypt.cs        # AES 加解密
│   └── SQLite/...                  # SQLite Helper
│
├── Interface/
│   ├── IDeviceTask.cs              # 所有硬體 Task 的抽象介面
│   └── IViewModelManager.cs        # ViewModel 樹狀管理介面
│
├── DeviceTask/
│   └── DeviceTaskType (enum)       # Motion/Laser/BeamView/EnergyMax/...
│
├── Framework/
│   └── ButtonImageExtension.cs     # Button 圖示附加屬性 (Attached Property)
│
└── Event/
    └── EventType.cs                # 通用事件封裝 (EventFactory)
```

---

## 4. 外部 DLL 依賴關係圖

```
SimpleSuperBIN_472
        │
        ├──► Win_SuperBBase_DLL         [基礎框架]
        │       NotifyObjectBase
        │       RelayCommand
        │       IDeviceTask
        │
        ├──► Win_ACSController_472      [運動控制]
        │       IAcsControllerService
        │       AcsMoveTask
        │
        ├──► Win_LaserControl_DLL       [雷射控制]
        │       ILaserService
        │       LaserTask
        │
        ├──► Win_BeamView_DLL           [光斑量測]
        │       IBeamViewAdapter        ← TcpClient 通訊
        │       BeamViewTask
        │
        ├──► Win_EnergyMax_DLL          [能量量測]
        │       IEnergyMaxAdapter       ← TcpClient 通訊
        │       EnergyMaxTask
        │
        ├──► Win_IOController_DLL       [數位I/O]
        │       IIOControl
        │
        ├──► Win_SerialControl_DLL      [序列埠]
        ├──► Win_RemoteControl_DLL      [遠端控制]
        ├──► Win_RealSense_DLL          [深度相機]
        ├──► Win_VisionControl_DLL      [視覺控制]
        └──► Win_DXFConverter_DLL       [DXF 解析]
```

### RecipeRuntimeContext — 執行期依賴注入容器

```csharp
public class RecipeRuntimeContext
{
    public IAcsControllerService Acs      { get; set; }  // 軸控
    public ILaserService         Laser    { get; set; }  // 雷射
    public IIOControl            IOControl{ get; set; }  // I/O
    public IBeamViewAdapter      BeamView { get; set; }  // 光斑
    public IEnergyMaxAdapter     EnergyMax{ get; set; }  // 能量
    public Func<bool>  IsAbortRequested   { get; set; }  // 中止旗標
}
```

---

## 5. 核心設計規範

### 5.1 MVVM 分層原則

| 層 | 允許 | 禁止 |
|---|---|---|
| **Model** | POCO 資料、Clone()、基礎驗證 | 任何 UI 元件、Messenger |
| **ViewModel** | Business Logic、RelayCommand、IMessenger | `System.Windows.*` UI 控制項 |
| **View (xaml.cs)** | PasswordBox 注入、動畫、Drag&Drop | 業務邏輯、直接呼叫 Service |
| **Recipe/Step** | BuildTasks() 建構任務、`RecipeRuntimeContext` | 直接執行硬體（只組裝 Task） |

### 5.2 PasswordBox 處理規範

> WPF `PasswordBox` 不支援 Binding（安全限制），**必須用 code-behind 注入**：

```csharp
// ✅ 正確做法 — code-behind
private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
{
    if (DataContext is LoginWindowViewModel vm)
        vm.PasswordInput = PasswordBox.Password;
}
```

### 5.3 IMessenger 使用規範

- **Register** 只在 ViewModel 建構子中執行一次
- **Send** 傳遞強型別 Message 物件（不傳 string）
- **Message 物件** 統一在 ViewModel 檔案頂端定義，同 namespace
- **Unregister / Dispose** 在 `IDisposable.Dispose()` 中執行

### 5.4 SQLite 規範

- 資料庫路徑：`Files/superbcon.dat`
- 所有 DB 存取集中在 `MainWindowViewModel` 的 `#region SQLite`
- 讀取後存入 `ObservableCollection<T>` Property（`AccountDatas`, `MotionPositionsDatas`...）
- **子 ViewModel** 透過注入方式取得資料快照，**不直接存取 DB**

```csharp
// ✅ 正確：MainWindowViewModel 注入快照
loginWindowVM.AccountDatas = AccountDatas;
```

---

## 6. Recipe 腳本引擎

### 6.1 架構

```
RecipeDefinition (XAML Root)
    └── Steps : List<RecipeStep>
            ├── FlowStep
            ├── DelayStep
            ├── LaserStep       → LaserTask(s)
            ├── MotionStep      → AcsMoveTask(s)
            ├── MoveAxesStep    → AcsMoveTask(s)
            ├── MovePathStep    → AcsMoveTask(s) × N
            ├── BeamViewStep    → BeamViewTask(s)
            └── EnergyMaxStep   → EnergyMaxTask(s)
```

### 6.2 新增 RecipeStep 標準流程

1. 在 `Recipes/Steps/` 新增 `XxxStep.cs`，繼承 `RecipeStep`
2. 所有屬性加上 `{ get; set; }` (XAML 序列化需要)
3. 實作 `BuildTasks(RecipeRuntimeContext ctx)` 回傳 `IEnumerable<IDeviceTask>`
4. 在 `RecipeEditorViewModel.cs` 的 `StepTypeOptions` 與 `CreateStepByName()` 加入新類型
5. 在 `RecipeEditorView.xaml` 的 `Window.Resources` 加入對應 `DataTemplate`

### 6.3 RecipeStep 屬性設計原則

```csharp
public sealed class XxxStep : RecipeStep
{
    // ✅ 每個屬性都要有預設值（方便 Recipe Editor 新增時即可用）
    public string ActionText  { get; set; } = "Default";
    public int    WaitTimeMs  { get; set; } = 100;
    public string Description { get; set; } = "";

    public override IEnumerable<IDeviceTask> BuildTasks(RecipeRuntimeContext ctx)
    {
        // 1. 防衛式檢查
        if (ctx.IsAbortRequested?.Invoke() == true) yield break;
        if (ctx.Xxx == null) yield break;

        // 2. 建構 Task（只組裝，不執行）
        yield return new XxxTask(...);
    }
}
```

### 6.4 BeamView 標準腳本流程

```
LaserStop (Safety)
  → LaserRun → WarmUp
  → T1 移到 T1_Pos_P0 (量測準備位置)
  → SetBurstMode=Continuous + SetEnergy=Maximum
  → T1 移到 T1_Pos_P1 (BeamView 取像位置)
  → BeamViewStep(CaptureAndExport)
  → BeamViewStep(Wait)
  → RestoreBurstMode=Trigger → LaserStop
  → FlowStop + FlowReset
```

### 6.5 EnergyMax 掃描流程

```
LaserRun → 設定波長
  → FOR pw = StartPW to EndPW step IncrementalPW:
      SetPowerW(pw)
      → EmittedWait
      → CallbackForUpdateValue (EnergyMaxTaskCommand)
      → MeasurementWait
  → RestoreEnergyAdjustment (optional)
  → LaserStop
```

---

## 7. FlowControl 任務管線

```
MainWindowViewModel
    │
    ├── _FlowControl : TaskFlowControl   ← 任務排程器（Background Task Queue）
    │       └── AddTask(IDeviceTask)
    │
    ├── Recipe 執行時：
    │   RecipeDefinition.Steps
    │       → foreach Step → BuildTasks(ctx)
    │           → _FlowControl.AddTask(task)
    │
    └── 中止：
        FlowControlToken.Cancel()
        _FlowControlAbort = true
        ctx.IsAbortRequested = () => _FlowControlAbort
```

### Task 類型對應表

| Step | Task | DLL |
|---|---|---|
| `FlowStep` | `FlowTask` | 本專案 |
| `DelayStep` | `DelayTask` | 本專案 |
| `MotionStep` / `MoveAxesStep` | `AcsMoveTask` | Win_ACSController_472 |
| `MovePathStep` | `AcsMoveTask` × N | Win_ACSController_472 |
| `LaserStep` | `LaserTask` | Win_LaserControl_DLL |
| `BeamViewStep` | `BeamViewTask` | Win_BeamView_DLL |
| `EnergyMaxStep` | `EnergyMaxTask` | Win_EnergyMax_DLL |

---

## 8. 訊息通訊規範 (IMessenger)

### 已���義的 Message 類型

| Message 類型 | 發送方 | 接收方 | 用途 |
|---|---|---|---|
| `LoginWindowMessage` | `LoginWindowViewModel` | `MainWindowViewModel` | 登入/登出結果通知 |
| `LogMessage` | 所有 ViewModel | `MainWindowViewModel` | 寫入 Log |
| `StatusAlertMessage` | 各 ViewModel | `MainWindowViewModel` | 狀態警告彈窗 |
| `LaserTaskCommandMessage` | UI / Recipe | `MainWindowViewModel` | 雷射控制指令 |
| `EnergyMaxTaskCommandMessage` | Recipe | `MainWindowViewModel` | EnergyMax 回呼 |
| `ACSTaskCommandMessage` | Recipe | `MainWindowViewModel` | 軸控指令 |
| `VisionTaskCommandMessage` | UI | `MainWindowViewModel` | 視覺控制指令 |
| `TaskFlowControlMessage` | FlowControl | `MainWindowViewModel` | 流程控制事件 |
| `IOControlEventData` | IOController | `MainWindowViewModel` | DIO 事件 |
| `AxisEventData` | ACSController | `MainWindowViewModel` | 軸狀態事件 |

### LoginWindowMessage Action 定義

| Action 值 | 意義 | AuthEnum |
|---|---|---|
| `"Login"` | 登入成功 | 對應 UserLevel |
| `"LoginFailed"` | 帳密錯誤 | `Operator` |
| `"Logout"` | 登出 | `Operator` |
| `"Cancel"` | 取消（維持現狀） | 不變 |

---

## 9. 命名規範

### 9.1 類別命名

| 類型 | 後綴 | 範例 |
|---|---|---|
| ViewModel | `ViewModel` 或 `Model` (ControlModel) | `LoginWindowViewModel`, `BeamViewUserControlModel` |
| View (Window) | `Window` | `DataBaseWindow`, `ErrorCodeAlertWindow` |
| View (UserControl) | `View` 或 `Page` | `UserSwitchView`, `LaserPage` |
| Recipe Step | `Step` | `BeamViewStep`, `EnergyMaxStep` |
| Device Task | `Task` | `BeamViewTask`, `EnergyMaxTask` |
| Message | `Message` | `LoginWindowMessage`, `LogMessage` |
| Model (POCO) | `Model` | `AccountModel`, `MotionPositionsModel` |
| Converter | `Converter` | `NullToVisibilityConverter` |

### 9.2 欄位命名

```csharp
// Private backing field — 底線 + 首字大寫
private AuthEnum _authEnum = AuthEnum.Operator;
private readonly IMessenger _messenger;

// Public Property — 首字大寫
public AuthEnum Author { get; set; }

// Private service — 底線 + 首字大寫
private IAcsControllerService _AcsControllerService;
```

### 9.3 AuthEnum → UserMode 對應

| AuthEnum | UserMode (int) | 說明 |
|---|---|---|
| `Admin` | `0` | 最高權限 |
| `Engineer` | `1` | 工程師 |
| `Operator` | `2` | 操作員（預設，登出後回到此） |

---

## 10. 新功能開發 SOP

### 10.1 新增硬體設備

1. 建立新的 `Win_Xxx_DLL` 專案（參考 `Win_BeamView_DLL` 結構）
2. 定義 `IXxxAdapter` Interface（放在 DLL 的 `Interface/` 資料夾）
3. 在 `RecipeRuntimeContext.cs` 加入 `IXxxAdapter Xxx { get; set; }`
4. 在 `MainWindowViewModel` 初始化時注入 `ctx.Xxx = XxxControlVM.XxxAdapter`
5. 實作對應的 `XxxTask : IDeviceTask`
6. 新增 `XxxStep : RecipeStep` → `BuildTasks()` 回傳 `XxxTask`

### 10.2 新增 Recipe Step

```
Recipes/Steps/XxxStep.cs          ← Step 定義
ViewModel/RecipeEditorViewModel.cs ← StepTypeOptions + CreateStepByName()
View/RecipeEditorView.xaml         ← DataTemplate for XxxStep
Files/Recipes/XxxRecipe.xaml       ← 使用範例腳本（選填）
```

### 10.3 新增 Page（功能頁面）

```
View/Pages/XxxPage.xaml            ← UserControl UI
View/Pages/XxxPage.xaml.cs         ← code-behind（僅 UI 邏輯）
ViewModel/ControlModel/XxxPageModel.cs ← ViewModel
MainWindowViewModel.cs             ← 加入 XxxPageModel 屬性與初始化
MainWindow.xaml                    ← 加入頁面 TabItem / NavigationButton
SimpleSuperBIN_DLL/Enum/PageEnum.cs ← 加入對應枚舉值
```

### 10.4 新增 Converter

```
Helpers/Convertor/XxxConverter.cs  ← 實作 IValueConverter 或 IMultiValueConverter
View/RecipeEditorView.xaml          ← Resources 加入 <localconv:XxxConverter x:Key="..."/>
```

---

## 11. 常見錯誤與禁忌

### ❌ 禁止的寫法

```csharp
// ❌ ViewModel 中直接操作 UI 元件
MessageBox.Show("error");   // 改用 IMessenger 發送 StatusAlertMessage

// ❌ Recipe Step 中直接執行硬體
ctx.Laser.Run();            // 改為 yield return new LaserTask(...)

// ❌ LoginCommand 不驗證直接給 Engineer 權限
Author = AuthEnum.Engineer; // 必須比對 AccountDatas

// ❌ PasswordBox 用 Binding
<PasswordBox Password="{Binding PasswordInput}"/> // 改用 code-behind PasswordChanged
```

### ✅ 正確的寫法

```csharp
// ✅ 彈窗用 Messenger
_messenger?.Send(new StatusAlertMessage(LaserTaskCommand.Stop)); // 實際簽章為 StatusAlertMessage(LaserTaskCommand)

// ✅ Recipe Step 只組裝 Task
yield return new LaserTask(ctx.Laser, LaserTaskCommand.Run, ...);

// ✅ 登入時比對 AccountDatas
var matched = AccountDatas.FirstOrDefault(a =>
    a.Account == AccountInput && a.Password == PasswordInput);
Author = matched != null ? ParseUserLevel(matched.UserLevel) : AuthEnum.Operator;
```

### ⚠️ 注意事項

| 項目 | 說明 |
|---|---|
| `AlternationIndex` | ListBox 序號顯示需設定 `AlternationCount="9999"` |
| `INotifyPropertyChanged` | Step 屬性若要觸發 dirty tracking，Step 類別需實作 `INotifyPropertyChanged` |
| `XAML 序列化` | RecipeStep 屬性必須有 `public get/set`，且型別可被 XAML 序列化 |
| `T1 軸位置` | XAML 腳本中 `X="0"` 為預設值，**部署前必須依機台實際數值修改** |
| `TcpClient` | BeamView / EnergyMax 透過 TcpClient 通訊，需確認 IP/Port 設定正確後再執行 Recipe |

---

## 版本記錄

| 版本 | 日期 | 說明 |
|---|---|---|
| 1.0 | 2026-03-25 | 初始版本，涵蓋 BeamViewStep / EnergyMaxStep / UserSwitchView / RecipeEditor |
| 1.1 | 2026-12-04 | 修正 StatusAlertMessage 範例、DataBaseWindowViewModel 說明，新增 `docs/` 索引指引 |

---

*本文件由 GitHub Copilot 根據 SuperbIN-Git/SimpleSuperBIN 原始碼自動產生，
請在每次重大架構變更後更新。*