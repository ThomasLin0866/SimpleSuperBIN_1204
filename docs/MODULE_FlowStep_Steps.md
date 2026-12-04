# FlowStep.cs 各 Step 的 BuildTasks／RecipeEditorView.xaml／EnergyMax.xaml 載入點

位置：`Recipes\Steps\FlowStep.cs`（791 行，10 個 Step）、`View\RecipeEditorView.xaml`（1117 行，約 66 KB）、`Recipes\EnergyMax.xaml`。
核心引擎見 `MODULE_RecipeFactory_RecipeDefinition.md`，編輯器 VM 見 `MODULE_RecipeEditor.md`。

## 1. 各 Step 的 BuildTasks

通則：多數 Step 開頭 `if (ctx.IsAbortRequested?.Invoke() == true) yield break;`（**FlowStep 例外，不檢查**，所以 Abort 時仍會把 Flow 控制任務排進去）。

| Step | 產生的 Task | 重點 |
|---|---|---|
| **FlowStep** | `FlowTask(Command, desc, WaitTimeMs)` | `Description` 空白時為 `"Flow {Command}"`（`FlowControl_Insert_BeamView` 依賴此字串）；`WaitTimeMs` 預設 10 |
| **DelayStep** | `DelayTask(Milliseconds, desc)` | 預設 1000 ms；無負值檢查 |
| **MovePathStep** | 每點：[`LaserTask Burst`]→[`LaserTask Attenuator`]→`AcsMoveTask`→[`LaserTask Fire`]→[`DelayTask`] | 見 1.1 |
| **MoveAxesStep** | 一個 `AcsMoveTask(MoveTo_Position_Axes, X, Y)` | `moveTimeout=FromSeconds(MoveDelayMs)`、`extraTimeout=FromMilliseconds(ExtraDelayMs)`、`preMove=PreMoveDelayMs` ms |
| **MotionStep** | 依 `CommandText`（`Enum.TryParse` 忽略大小寫）產生一個 `AcsMoveTask` | 見 1.2 |
| **LaserStep** | 一個 `LaserTask(ctx.Laser, action, Mode, ValueStr, Value, desc, WaitTimeMs)` | `ActionText` 可用列舉名或別名 `PG/PGConfig`、`ATTN/Attenuator`；預設 `Unknown`、`WaitTimeMs=100` |
| **RunBufferStep** | `AcsRunBufferTask(ctx.Acs, Buffer, default…)` + 可選 `DelayTask(WaitAfterMs)` | `Buffer==ACSC_NONE` 則不產生；`ParseBuffer`（X→BUFFER_0…）未被使用 |
| **DIOStep** | `IOTask(ctx.IOControl, ControlType, ControlDirection, Port, Bit, Value, DelayAfterMs)` | 預設 `ControlType/Direction = NULL`，**XAML 沒寫就是 NULL**；Initialize.xaml 都有明寫 |
| **BeamViewStep** | `BeamViewTask(ctx.BeamView, TimeoutSeconds, action, desc, WaitTimeMs)` | 預設 `CaptureAndExport`、5 s、1000 ms；ActionText 解析失敗或空白 → `Wait` |
| **EnergyMaxStep** | 見 1.3 | 功率掃描 |

### 1.1 MovePathStep
- 點位來源 `ctx.PathProvider(Source)`（`RecipeManagerList` 或 Dxf）；`PathProvider` 為 null 或無點位 → 不產生任何 Task（靜默）。
- `ApplyPointAttenuator`（預設 true）且點有 `BurstCount`、`ctx.Laser != null`：值與上一個送出值不同才送 `LaserTask(Burst,"SetBurstLength")`。
- `Attenuator`：夾在 `[AttenuatorMin, AttenuatorMax]`（預設 0–100），×100 四捨五入成整數做去重，再送 `LaserTask(Attenuator, AttenuatorMode="SetAttnValue532nm")`。
- 移動：`AcsMoveTask(MoveTo_Position_Axes)`；`moveTimeout = FromMilliseconds(MoveDelayMs)`、`extraTimeout = FromMilliseconds(ctx.DefaultTimeoutMs)`（=10，**不是 ExtraDelayMs**）、`preMove = PreMoveDelayMs`。
- `TriggerAfterEachPoint`：`LaserTask(Fire, wait = TriggerWaitMs × (BurstCount ?? 1))`。
- `ExtraDelayMs > 0` 才加 `DelayTask`。
- `CornerAngleThresholdDeg`、`CornerExtraDelayMs` 兩個屬性宣告了但 `BuildTasks` 沒有使用。

### 1.2 MotionStep
- `Validate`：只檢查 `CommandText`。`Unknown` 命令：`FailOnUnknown=true` 丟 `InvalidOperationException`，否則整個 Step 靜默忽略。
- 軸名稱：`X/Y`→`ctx.AxisX/AxisY`，`Z`→AXIS_2，`R`→3，`T1`→4，`T2`→5；其他字串 → `ACSC_NONE`。
- 分三類：`MoveTo_Position_Axes`／`Set_Velocity`（X、Y 雙軸，未填軸用 ctx 預設）；`MoveTo_Position`（單軸，位置取 `X`）；`Wait_Until_Stop/Position/Settled`／`Halt`（位置 0,0，軸未填用 X/Y）。其他命令靜默忽略。
- `moveTimeout = FromSeconds(MoveDelayMs)`。

### 1.3 EnergyMaxStep（流程）
```
LaserTask Energy SetEnergyLevel=Maximum
for i in 0..ceil((EndPW-StartPW)/IncrementalPW)-1:
	LaserTask Attenuator SetAttnValue{WaveLength} = StartPW + i*Inc
	LaserTask Wait EmittedTimeMs
	LaserTask Wait MeasurementTimeMs
	EnergyMaxTask CallbackForUpdateValue
[RestoreEnergyAdjustment] LaserTask Energy SetEnergyLevel=Adjustment
```
每個內層 yield 之間都檢查 `IsAbortRequested`；`EndPW` 為不含。

## 2. EnergyMax.xaml 載入點
- 全專案搜尋（`*.cs/*.xaml/*.csproj/*.ini/*.json`，排除 bin/obj）：**沒有任何程式路徑載入 `EnergyMax.xaml`**。`AutoRun/Initialize/BeamView.xaml` 才有對應的 `Path.Combine(..., "Files","Recipes", "...xaml")`（`MainWindowViewModel` 1356、2938、3224、3314）。
- `EnergyMax.xaml` 在 csproj 只是 `None Include`，也不複製到輸出目錄；內容是舊 `LaserMeasurementAutoCommand` 的腳本化範本（Flow Start → Laser 前置 → Run＋Warmup 5 s → T1 移到 X=7200 → Burst=1/Continuous、Energy=Maximum → …）。目前只能在 **RecipeEditor 手動載入**（`LoadCommand` 選檔）使用，主程式 EnergyMax 頁（`MainWindow.xaml` 1726）不經過它。
- `FlowControl.cs:402` 只負責把 `EnergyMaxTask` 轉成 `EnergyMaxTaskCommandMessage`，與腳本載入無關。

## 3. RecipeEditorView.xaml 結構
- 視窗 `Title="RecipeEditorView" 1024×450`；資源包含按鈕模板、`StepTypeNameConverter`／`StepIndexConverter`（來自 `SimpleSuperbIN_472.ViewModel`）、`ObjectDataProvider`（`PathSourceValues`、`IOControlTypeValues`、`IOControlDirectionValues`、`ProgramBufferValues`）。
- **每種 Step 一個 `DataTemplate DataType="{x:Type step:Xxx}"`**：Flow(183)、Delay(218)、MoveAxes(241)、Motion(304)、Laser(407)、BeamView(534)、EnergyMax(574)、MovePath(660)、DIO(824)、RunBuffer(901)。`ContentControl Content="{Binding SelectedStep}"` 自動套用。
- 版面（三列）：工具列（New／Load／Save／Save As；Step 型別下拉＋Add／Copy／Remove／Up／Down／Validate／Apply）→ 主內容 → 狀態列（`StatusMessage`、`CurrentFilePath`）。主內容左側 450 px Step 清單（`Steps`、`SelectedStep`、`IsDirty ●`、`Steps.Count`，每列顯示 `ModelName`＋`Description`），右側 TabControl：**Step Editor**（欄位表單）與 **XAML**（`XamlText` 文字框、Validate／Apply、`ErrorText`、`IsValid`）。
- LaserStep 範本的欄位顯示由 `ActionText`／`Mode` 的 `DataTrigger`／`MultiDataTrigger` 控制：`ValueStr` 下拉在 Energy／PGConfig／Run／Stop／Wait／(Burst＋SetBurstMode) 顯示；`Value` 在 Attenuator／(Burst＋SetBurstLength) 顯示。選項來自 `LaserValueStrOptions`（綁到 Window 的 DataContext）。
- 所有文字欄位使用 `UpdateSourceTrigger=PropertyChanged`；`Value`、`X`、`MoveDelayMs` 等數值 TextBox 無額外驗證，輸入錯誤由 WPF Binding 預設紅框處理。

## 4. 疑點／風險（讀碼所得，未實測）
1. **逾時單位不一致**：`MoveAxesStep`／`MotionStep` 的 `moveTimeout = FromSeconds(MoveDelayMs)`，`MovePathStep` 卻是 `FromMilliseconds(MoveDelayMs)`。`Initialize.xaml` 寫 `MoveDelayMs="5000"`（= 5000 秒），`EnergyMax.xaml` 寫 `20000`（= 5.5 小時）；而欄位名稱與 CLAUDE.md 都暗示毫秒。極可能是 bug，或這些值實際上根本是上限而非逾時（需看 `AcsMoveTask` 如何使用，已在 `EXT_Win_ACSController.md` 說明處驗證前不要斷言）。
2. **`MovePathStep.extraTimeout` 取 `ctx.DefaultTimeoutMs`（=10 ms）而非 `ExtraDelayMs`**；`ExtraDelayMs` 只用來額外加 `DelayTask`。與 MoveAxesStep 語意不同。
3. **`CornerAngleThresholdDeg`、`CornerExtraDelayMs` 未實作**：屬性存在、Editor 可編輯，但 `BuildTasks` 沒有轉角處理，使用者可能誤以為有效。
4. **FlowStep 與 LaserStep 的 Abort 行為**：FlowStep 完全不檢查；`LaserStep`、`MovePathStep` 等在 `ctx.Laser == null` 時仍會傳 null 給 `LaserTask`（靜默成功或 NRE，視 LaserTask 內處理而定，EXT 文件有記載其 device null 時靜默成功）。
5. **`MovePathStep` 在 `TriggerAfterEachPoint` 時沒有檢查 `ctx.Laser`**，與前面屬性衰減器處理不一致。
6. **LaserStep 的 `FailOnUnknown`** 實作只會多 yield 一個 `DelayTask(0)`，之後仍會 yield `LaserTask(Unknown)`，名稱與行為不符。
7. **`RunBufferStep.ParseBuffer` 與其註解（"X/Y/Z…"）為死碼**；`BufferDesc` 只是描述。
8. **`DIOStep` 預設 `ControlType/Direction=NULL`**：從 Editor 新增後若未改，Validate 通過但 IOTask 可能不動作（以預設值推論，未實測）。
9. **`EnergyMaxStep` 浮點與 `steps`**：`ceil` 後以 `curAttenValue >= EndPW` break，OK；但 `StartPW/EndPW` 註解寫 0.0~1.0，而 `MovePathStep` 衰減器為 0~100，兩者尺度不同（需確認 `SetAttnValue` 的單位）。
10. **`EnergyMax.xaml` 孤立**：無載入點，且模板內 T1 位置 `X="7200"` 為硬編碼（CLAUDE.md 已警告部署前須修改）。
11. **未使用的 using／註解殘留**：`MotionStep` 建構子被整段註解；`System.Threading.Tasks` 未使用。
12. **RecipeEditorView**：Window 預設高度 450 但單一 Step 表單很長（MovePath 約 150 行），依賴 ScrollViewer；`Window.Resources` 內單一檔案 66 KB、10 個 DataTemplate 重複大量 Grid/Label 樣板，新增 Step 需同時改 4 處（CLAUDE.md 6.2）。
13. 步驟清單列顯示的 `ModelName` 來自 `NotifyObjectBase`（虛擬屬性，Step 並未覆寫，預設值未確認——若為空字串則清單只會顯示 Description；`StepTypeNameConverter` 才用於右側標頭）。
