# 例外分析筆記：MotionDashboardViewModel NullReferenceException（2026-12-16）

> 狀態：**分析完成，尚未修改程式碼。** 本檔記錄例外根因、受影響位置與建議修正，供接手人員繼續。

---

## 一、例外摘要

| 項目 | 內容 |
|---|---|
| 例外型別 | `System.NullReferenceException` |
| 訊息 | Object reference not set to an instance of an object. |
| 發生位置 | `SimpleSuperBIN/SimpleSuperBIN_472/ViewModel/MainWindowViewModel.cs:3453` |
| 觸發情境 | Motion 模組未初始化（`MotionData.ini` 停用／不可用）時，執行「功率量測」等流程 |

```csharp
private bool CheckDeviceConnections(bool bMotion, bool bLaser, bool bBeamView, bool bEnergyMax, out string errorMsg)
{
	var errors = new List<string>();
	if (bMotion && !MotionDashboardViewModel.IsConnected) errors.Add("ACS未連線");   // ← 3453 於此處 NRE
	if (bLaser && !_LaserControlModule.IsConnected) errors.Add("Laser未連線");
	if (bBeamView && !BeamViewControlVM.IsConnected) errors.Add("BeamView未連線");
	if (bEnergyMax && !_EnergyMaxModule.IsConnected) errors.Add("EnergyMax未連線");
	errorMsg = string.Join("、", errors);
	return errors.Count == 0;
}
```

---

## 二、根因鏈

1. `MotionDashboardViewModel` 屬性的 getter 直接回傳 backing field `_MotionDashboardViewModel`（`MainWindowViewModel.cs:5574`）。
2. 該欄位唯一指派點在 `InitializeMotionControls()` 第 1770 行：

   ```csharp
   MotionDashboardViewModel = new MotionDashboardControlModel(_Messenger, _AcsControllerService);
   ```

3. `InitializeMotionControls()` 的呼叫受 startup feature 保護（第 192–201 行）：
   僅當 `IsStartupFeatureEnabled(startupFeatures, FeatureMotionData)`（即 `MotionData.ini`，見第 575 行與 596–612 行）為真時才執行。
4. 啟動時若 `MotionData.ini` 停用／不可用，`InitializeMotionControls()` 被跳過，`MotionDashboardViewModel` 維持 `null`。
5. 使用者執行「功率量測」→ `LaserMeasurementAutoCommand`（第 1547 行）以 `isUseMotion = true` 呼叫 `CheckDeviceConnections(...)`，
   對 `MotionDashboardViewModel.IsConnected` 做未加 null 防護的解參考 → 崩潰。

> 啟動特徵選項由 [`App.xaml.cs:126`](../../SimpleSuperBIN/SimpleSuperBIN_472/App.xaml.cs) 傳入：
> `await vm.InitializeAfterLoginAsync(vm.StartupFeatureOptions);`

---

## 三、受影響位置（都硬編碼 `isUseMotion = true`，且後續呼叫未防護）

| 命令／流程 | CheckDeviceConnections 呼叫 | 後續未防護呼叫 |
|---|---|---|
| `FlowControlContinueCommand`（連續流程） | 1309 | 1320–1321 |
| `LaserMeasurementAutoCommand`（功率量測） | 1547 | 1558–1560 |
| `LaserContinueTriggerCommand`（連續觸發） | 1652 | 1663–1665 |
| 自動流程（AutoRun 相關） | 3198 | 3213–3214 |
| BeamView 流程 | 3356 | 3370–3371 |

上述後續呼叫皆為：

```csharp
MotionDashboardViewModel.SetAxisDataAsDefault();
MotionDashboardViewModel.AxesEnabledCommand.Execute(null);
```

---

## 四、既有相關修正（部分緩解，未涵蓋本例外）

commit `54a1558`「Guard SetAxes HOME/EnableAxes against uninitialized MotionDashboardViewModel」
已在 `HandleAxisEventDataMessage` 的 `SetAxes` 分支（約第 3873 行）加入 `MotionDashboardViewModel == null` 防護，
但 **未** 涵蓋 `CheckDeviceConnections` 及上表各流程中後續的 `SetAxisDataAsDefault()`／`AxesEnabledCommand.Execute(null)` 呼叫。

---

## 五、建議修正方向（尚未實作）

1. 在 `CheckDeviceConnections` 中將 `MotionDashboardViewModel == null` 視為「未連線」：

   ```csharp
   if (bMotion && (MotionDashboardViewModel == null || !MotionDashboardViewModel.IsConnected)) errors.Add("ACS未連線");
   ```

2. 在呼叫 `MotionDashboardViewModel.SetAxisDataAsDefault()`／`.AxesEnabledCommand.Execute(null)` 前加入 null 防護，
   或當 Motion 未初始化時提前以警告彈窗中止執行。

3. 程式碼其他位置已有防護慣例可參考：
   - 第 3873 行（`if (MotionDashboardViewModel == null)`）
   - 第 5051 行（`if (MotionDashboardViewModel == null)`）
   - 第 4212／4222／4237 行（`MotionDashboardViewModel?.SetAxisDataAsDefault()`）

---

## 六、交接資訊

- 工作分支：`fix/dxf-viewmodel-startup`
- 本機路徑：`C:\cs_projects\SimpleSuperBIN_20261204`
- Remote：
  - `mine` → `https://github.com/ThomasLin0866/SimpleSuperBIN_1204.git`（本分支 upstream，push 目標）
  - `origin` → `https://github.com/ThomasLin0866/SimpleSuperBIN_1204.git`
