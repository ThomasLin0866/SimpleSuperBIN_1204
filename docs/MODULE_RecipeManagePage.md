# RecipeManagePageModel（Recipe 加工頁）

檔案：`ViewModel\RecipeManagePageModel.cs`（1012 行）、`View\Pages\RecipeManagePage.xaml`（532 行）。
注意：這是「晶圓加工路徑產生器」，**與 `RecipeEditorViewModel`（XAML 腳本編輯器）是不同東西**。

## 1. 角色
依 Wafer 直徑／Pitch／雷射設定，產生蛇形（S-Type）或 U-Type 加工路徑，預覽於內建 `DxfCanvasUserControlModel`，並產生 `RecipeManager`（加工列）交給 `MainWindowViewModel`。

## 2. 建立與整合（MainWindowViewModel）
- 約 278–280 行：`new RecipeManagePageModel(_Messenger, LaserSettingDatas)`、訂閱 `PropertyChanged`、`LCM = _LaserControlModule?.ControlVM`。
- 主程式加工流程讀取其值：`RP_Delay_Value`、`IsUseLaser`、`RP_PitchX/Y_Value`（約 1271、1288、1516、1623、3131、3148、3265 行）；`RP_PositionX/Y_Value` 由主程式寫入（約 3394）。
- 雷射狀態顯示（State、TK6SH2.1/3.1/3.2 溫度、EnergyLevel、InterlockStatus）由主程式約 2639 行寫入本 VM 屬性。
- `RecipeManagePageVM_PropertyChanged`（約 3537）：當屬性名為 `"DXFVM"` 時，主程式取走 `DXFVM.AllParsedModels`，為每條路徑設定 `ControlParameter`（Galvo／FixedBeam，依 Bounds ≤40mm 判斷）、`LaserParameter`、`LayerName`，**清空 `RecipeManagerList` 後重建**單一 `RecipeManager`（`ChuckOffsetX/Y` 寫死 100，`Attenuators = LastSnakeAttenuators`）。

## 3. 主要流程
| 命令 | 行為 |
|---|---|
| `SampleRecipeSnakeMotionCommand`（參數 SType／UType／*_Backup） | 清 DXFVM → 選 532 雷射設定 → 能量換算 Attenuator（PFC 曲線內插）→ SType：`WaferPathGenerator.GenerateCenterSnakeRowsWithAttenuators`；UType：2 條水平線 → `ProcessingUnitBuilder.BuildRowUnitsAsRecipeManagers` → `DXFVM.AddDXFPath` 預覽 → `RecipeParameterChanged = true` |
| `RecipeToolsCommand`：Apply | 以 `SnakeRows` 重建 `GeneratedRecipeManagers`，`RecipeParameterChanged = false` |
| Save / SaveAs / Load | 將 `SnakeRows` 以 Newtonsoft.Json 存成 `*.para`（只存路徑列，不含雷射設定／Wafer 參數以外資料）；Load 讀回並依列數推測 S/U Type、還原 Pitch／Diameter |
| `RecipePageVacumnCommand` | 送 `IOControlEventData{Port=2, Bit=0, Output}`（ON/OFF） |
| `RecipePageStageCommand` | `MessageBox` 確認後送 `AxisEventData{_msg=參數}`（XAML：`XY_Pos_Unload`） |
| `ApplyCommand` / `UpdatePathCommand` | `ApplyCommand` 內實際動作被註解（`ApplyConfigAsync`），XAML 中為 Collapsed；`UpdatePath` 僅重繪 |

預設值：Diameter 200、PitchX/Y 10、Delay 1000ms、`IsUseLaser=true`。XAML 頁籤：Sample Recipes（有效）、Customize Recipes（空）；Sample/Customize 按鈕已 Disabled 或 Collapsed。

## 4. 雷射 PFC 曲線
`LoadPFCFile(supports\<PfcFile>)` 讀 tab 分隔 `Attenuator<TAB>Energy` → `PFCDataSeries`；`TransferLaserEnergyToAttenuator` 以線性內插由目標能量反推 Attenuator（超出範圍夾到端點）。

## 5. 疑點／風險（未驗證執行，以下由程式碼閱讀得出）
1. **U-Type 使用過期資料（高可信）**：約 189–200 行 `BuildRowUnitsAsRecipeManagers(SnakeRows.ToList(), …)` 用的是**舊的 `SnakeRows`**，而新產生的 `rows` 要到 229 行才指派給 `SnakeRows`。第一次按 UType 會得到空（或上次 S-Type）的加工列，預覽卻是新的兩條線。**已修正**：UType 分支改傳剛算好的 `rows`（與 SType 一致），並把 row1 的 Energies/BurstCounts 由 `row0Pts.Count` 改為 `row1Pts.Count`。
2. **建構子可能 NRE**：約 38–43 行 `LaserSettingDatas.FirstOrDefault(x => x.Name.Contains("532"))` 找不到時為 null，隨即 `.Name`／`.PfcFile` 取值；`SampleRecipeSnakeMotionCommand` 內 104、205、217 行同樣 `.Name`。
3. **PFC 載入失敗時換算會例外（已修正 2026-12-15）**：`TransferLaserEnergyToAttenuator` 於 `PFCDataSeries` 為空（null 或 0 點）時直接回傳 0.0，不再執行 `points[0]`；`LoadPFCFile` 檔案不存在時改為送 `LogMessage(LogSource.SYS, "PFC檔案不存在", …)` 警告，並同步 `IsPFCDataAvailable=false`。UI 上右側加工列的 Attenuator 欄位，在「該列 Energy 經 UI 修改、且 PFC 為空」時以紅色顯示 0（`SnakeRowResult.IsAttenuatorInvalid` 逐列狀態 + `RecipeManagePage.xaml` 的 `DataTrigger`）。
4. **內插迴圈未排序**：邊界判斷用排序後的 `points`，迴圈卻用未排序的 `PFCDataSeries`。PFC 檔若非單調，結果可能錯。
5. **負值檢查無效**：88–99 行只送 Log，不 return；三個訊息都寫 "Diameter value should be positive"（PitchX/Y 的訊息複製錯誤）。**已修正**：三項各自送出正確欄位名（Diameter/PitchX/PitchY），且任一負值即 `return` 中止，不進入後續產生路徑。
6. **ApplyCommand 為空殼**：註解掉 `ApplyConfigAsync`，`wvLength`/`attnValue`/`burstLength` 算了沒用（目前 UI 隱藏）。
7. **Save 不含雷射設定**：`*.para` 只含 `SnakeRows`；讀回後 `SelectedLaserSetting` 沿用目前選擇，同一檔在不同設定下載入結果不同。`LoadRecipe` 無 try/catch，壞檔會直接丟例外；Load 以 JSON 的 `Points.Count` 判斷 U-Type（2 列各 2 點）屬推測。
8. **違反 MVVM 規則**：VM 內使用 `MessageBox`、`SaveFileDialog`、`OpenFileDialog`（CLAUDE.md 第 5.1、11 節）；VM 並引用 `System.Windows.Media`（Brushes）。
9. **UI 文字／標題錯誤**：`RP_PitchX_Title` 在 SType 顯示 "Stamp Stamp X (mm)"（疑為重複字）；`RP_PitchY_Title` 的 default 顯示 "Position X (mm)"。
10. **屬性設定重複通知**：`SetProperty` 後又手動 `OnPropertyChanged` 同名屬性（全檔皆是），多餘；`SelectedSnakeRowsItem` 的 setter 吞掉所有例外只寫 Debug。
11. **`RecipeParameterChanged` 幾乎任何屬性變動都會設 true**（含 TabMain、選取列），Apply 按鈕的啟用判斷因此過寬；`SampleRecipeSnakeMotionCommand` 結尾也設 true，需手動 Apply 才同步 `GeneratedRecipeManagers`，若使用者忘記 Apply 的行為，要對照主程式如何取得 `GeneratedRecipeManagers`（尚未讀）。
12. **主程式端寫死**：`ChuckOffsetX/Y = 100`、Galvo 判斷 `Bounds ≤ 40`、`Contains("532")`/`Contains("Galvo")` 字串比對雷射設定名稱，若設定名稱改動會失效。
13. 真空 Port/Bit（2/0）寫死，與 IOController 實際配置是否一致未確認。
14. `WaferPathGenerator`（含 200mm Wafer／30mm Chip 的列數計算）與 `ProcessingUnitBuilder` 在 `Model\`，本文件未展開；需另文件說明。
