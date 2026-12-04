# RecipeEditorViewModel（Recipe XAML 腳本編輯器）

檔案：`SimpleSuperBIN_472\ViewModel\RecipeEditorViewModel.cs`（753 行）、`View\RecipeEditorView.xaml`（1117 行）、`View\RecipeEditorView.xaml.cs`

## 1. 角色
編輯 `Files\Recipes\*.xaml` 腳本（`RecipeDefinition` + `Steps`）的視窗。**只編輯／驗證／存檔，不執行**；執行由 `MainWindowViewModel` 的 FlowControl 負責。

## 2. 建立與開啟
- 主程式約 310 行：`RecipeEditorVM = new RecipeEditorViewModel(_Messenger, ctx)`（ctx 為已填入硬體服務的 `RecipeRuntimeContext`）。
- 約 3430 行：`new RecipeEditorView(RecipeEditorVM)` 開視窗。
- `RecipeEditorView` 另有兩個建構子（無參數／僅 messenger）會 `new RecipeEditorViewModel(messenger, null)`。
- 視窗關閉 `OnClosed` → `Dispose()`（僅解除 dirty tracking 訂閱）。

## 3. 狀態與屬性
`CurrentRecipe`、`Steps`（ObservableCollection）、`SelectedStep`、`SelectedStepIndex`、`CurrentFilePath`、`IsDirty`、`StatusMessage`、`SelectedStepTypeOption`、
`XamlText`（右側原始 XAML）、`IsValid`、`ErrorText`。
選項來源：`StepTypeOptions`（10 種 Step）、`FlowCommandOptions`（Start/Stop/Reset/Delay）、`MotionCommandOptions`（9 種 MotionTaskCommand）、`MotionAxisOptions`（"", X, Y, Z, R, T1, T2）、`LaserActionOptions`（8 種）、`LaserModeOptions`、`LaserValueStrOptions`（皆為寫死字串）。

## 4. 命令
| 命令 | 行為 |
|---|---|
| New | 有 dirty 時 `MessageBox` 確認 → 建 `NewRecipe` v1.0 |
| Load | `OpenFileDialog`（預設 `<BaseDir>\Files\Recipes`）→ `RecipeFactory.LoadFromXaml` → 同步 `XamlText`，失敗只設 `ErrorText`/`StatusMessage` |
| Save（需有路徑且 dirty）/ SaveAs | `SyncStepsToRecipe` → `XamlServices.Save` → `PrettyXml`（XDocument）→ UTF-8 寫檔 |
| AddStep | 依 `SelectedStepTypeOption` 由 `CreateStepByName` 建立，插在選取項之後 |
| Remove / Duplicate / MoveUp / MoveDown | Duplicate 以 XAML 序列化做 deep clone |
| Validate | `TryLoadFromXamlText`（語法，含行列）→ `RecipeFactory.Validate(recipe, _DesignTimeCtx)`（逐 Step `Validate(ctx)`） |
| Apply（需 IsValid） | 重新 Validate，成功才以解析結果取代 `CurrentRecipe`/`Steps` |

## 5. Dirty tracking
訂閱 `Steps.CollectionChanged`，並對每個實作 `INotifyPropertyChanged` 的 Step 訂閱 `PropertyChanged`（`RecipeStep` 繼承 `NotifyObjectBase`，故皆會觸發）。`HookDirtyTracking` 先 `Unhook` 再重掛，避免累積。

## 6. 新增 Step 的連動點（與 CLAUDE.md 6.2 相符）
1. `Recipes\Steps\FlowStep.cs` 新增 Step 類別
2. `RecipeEditorViewModel`：`StepTypeOptions`、`CreateStepByName`、（`StepTypeNameConverter.TypeToName`）
3. `RecipeEditorView.xaml`：`DataTemplate DataType="{x:Type step:XxxStep}"`（現有 FlowStep、DelayStep、MoveAxesStep、MotionStep、LaserStep、BeamViewStep、EnergyMaxStep、MovePathStep、DIOStep、RunBufferStep 共 10 個）

## 7. 疑點／風險（未驗證）
1. **`_DesignTimeCtx` 可能為 null**：欄位初始化器建立 `DefaultTimeoutMs = 10` 的 ctx，但建構子立即以參數覆蓋（`_DesignTimeCtx = recipeRuntimeContext`）。透過無參數／僅 messenger 建構子開啟時為 null，`Validate(recipe, null)` 是否安全取決於各 Step 的 `Validate`（未逐一檢查）。
2. **`StepTypeNameConverter` 漏列 `RunBufferStep`、`DIOStep`**（字典只有 8 項）→ 這兩種 Step 在清單中標題會顯示 "Unknown"。
3. **視覺違規**：ViewModel 內使用 `System.Windows.MessageBox`、`OpenFileDialog`、`SaveFileDialog`，違反 CLAUDE.md 5.1/第 11 節（應改 Messenger）。
4. **Save 的 CanSave** 要求已有路徑且 dirty；新建 recipe 時「Save」鈕不可用，只能 SaveAs（可能是預期，但操作不直覺）。
5. **編輯結果存回 `Files\Recipes`（輸出目錄）**，不會更新專案內 `Recipes\*.xaml` 原始檔；也無備份、無原子寫入（`File.WriteAllText` 直接覆蓋）。
6. **Save 前不做 Validate**：可存下語意不合法的 Recipe；Save 也不同步 `XamlText` 面板編輯中的未套用內容（面板與 Steps 為兩個來源，需 Apply 才合併）。
7. `CloneStep` 例外時回傳 null 且不提示；`Load` 失敗只改狀態文字。
8. 選項清單（Mode／ValueStr／Axis）為寫死字串，與 `LaserStep`、`MotionStep` 實際接受值（如 `Mode="532nm"`）是否一致需對照 `FlowStep.cs`；`MotionAxisOptions` 的 Z/R/T1/T2 在現有機台是否存在未確認。
9. 執行中（FlowControl 運行）時編輯同一份 `RecipeDefinition` 是否有保護，未見檢查。
10. 尚未讀：`RecipeEditorView.xaml` 各 DataTemplate 的欄位細節、`RecipeFactory.Validate` 各 Step `Validate()` 實作、`FlowStep.cs` 的 Step 屬性。
