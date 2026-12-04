# 外部 repo：Win_ACSController

> `C:\cs_projects\Win_ACSController`（origin `SuperbIN-Git/Win_ACSController`，main @ `e496cf8` 2026-06-14）。
> 實際專案路徑多一層：`Win_ACSController\Win_ACSController\...`（與 CLAUDE.md 13.1 所列一致）。
> 本文件為讀碼整理；標「未驗證」者尚未深入閱讀。

## 1. 專案

| 專案 | 類型 | 說明 |
|---|---|---|
| `Win_ACSController_472` | csproj 輸出 `WinExe`，.NET Framework 4.8，x64 | 主程式參照的運動控制函式庫，同時含獨立測試 Window（`MainWindow`、`App`） |
| `EasyMotion` | WPF 獨立工具 | 簡化版 ACS 操作程式（不被 SimpleSuperBIN 參照） |

- 相依：`Win_SuperBBase_DLL`（ProjectReference）、`ACS.SPiiPlusNET.dll`（SPiiPlus ADK v3.13.01，HintPath 指向 Program Files (x86)）。
- 命名空間 `Win_ACSController_472.*`。

## 2. 分層（Win_ACSController_472）

```
View / ViewModel（MotionDashboard、Axis、Axes、Motion UserControl）
		│
IAcsControllerService  ←  AcsControllerService（Service\，1321 行，高階服務）
		│ 委派
  ├─ IMotionControlService → MotionControlService（軸致能/速度/移動/Jog/Halt）
  ├─ IBufferControlService → BufferControlService（Buffer 寫入/執行）
  └─ IIOControlService     → IOControlService（Digital I/O）
		│
IAcsApiAdapt  ←  AcsApiAdapt（Adapt\，243 行）：唯一直接呼叫 ACS SPiiPlusNET Api 的層
		│
ACS 控制器（TCP/IP 或 Simulator）
```

SimpleSuperBIN 的 `MainWindowViewModel` 建構子依序建立：`AcsApiAdapt` → `BufferControlService`/`MotionControlService`/`IOControlService` → `AcsControllerService(…, messenger)`。

## 3. 主要介面

**IAcsApiAdapt**（最底層）：連線（`OpenCommEthernetTCP`/`OpenCommSimulator`/`CloseComm`）、錯誤查詢、事件（PROGRAMEND、PEG、PEG_EXT、SYSTEMERROR、INPUT、ACSPLPROGRAM）、變數/Buffer（`ReadVariable(AsVector)`、`WriteVariable`、`RunBuffer`、`CompileBuffer`…）、PEG（`PegIncNT`/`PegRandomNT`/`StartPegNT`…）、`Transaction/Command/Send`、DI/DO、速度/加減速/Jerk、`Enable/Disable`、`ToPoint(M)`、`Halt`、`Jog`、`WaitMotionEnd`。

**IAcsControllerService**（高階，主程式用）：
- 連線：`OpenTcpIpConnection`、`OpenSimulatorConnection`、`TryReconnect*Async`、`CloseConnection`、`TerminateOtherUmdConnections`；事件 `ConnectionStatusChanged`。
- 軸狀態：`GetCachedAxisStatus`、`MotorStatus/FeedbackPosition/ReferencePosition/PositionError/FaultStatus/ActualVelocity`、`IsMoving/IsInPosition/IsEnabled`。
- 移動：`MoveToPoint`、`MoveToPointAndWaitAsync`、`MoveAxesToPoint(AndWaitAsync)`、`WaitAxesStopAsync`、`WaitAxesSettledAsync`、`JogAxis(es)`、`HaltAxis(es)`、`HaltAllSystemAxes`。
- 參數：`SetAxisVelocity/Acceleration/Deceleration/KillDeceleration/Jerk`。
- PEG：`ConfigurePegForXAxisPointArray`、`WritePegXPoints`、`StartPeg/StopPeg`；事件 `PegFired`。
- Buffer：`WriteRunBuffer`、`RunBufferProgram`、`StopBufferProgram`、`GetBufferProgramState`。
- DI/DO：`ReadDigitalInput*`、`WriteDigitalOutput*`、`StartDigitalInputSnap`。
- 事件：`AxisStatusChanged`、`AcsErrorMessageChanged`、`PhysicalMotionEnded`、`BufferProgramEnded`。

## 4. AcsControllerService 內部機制

- **狀態掃描器**（`InitializeScanner`/`ScanStatusAsync`）：連線後 `Task.Run` 迴圈，每 **12 ms** 批次讀向量 `MST`、`FPOS`、`RPOS`、`PE`、`FVEL`、`FAULT`（軸範圍預設 0–64），寫入 `_axisStatusCache`（`ConcurrentDictionary<Axis, AxisData>`），並發出 `AxisStatusChanged`。
- **錯誤輪詢**（`ErrorPollingTimer_Elapsed`，預設 1000 ms）：`GetLastError()` 非 0 時取錯誤字串、`Send("FCLEAR")` 清除故障、觸發 `AcsErrorMessageChanged`。注意：同時以 `_Messenger.Send($"ACS錯誤…")` 送出**字串**訊息（與 CLAUDE.md「Send 強型別訊息」規範不一致）。
- **PEG**：`PegRandomNT` 搭配 `PEG_ARRAY_X` 變數陣列（`DetectRandomPegLimit` 探測上限）；`PegFired` 事件帶 `PointIndex` 與時間戳。
- `MaxAxes = 8`、`_AxisNoMaxIndex = 64`（預設值，未驗證與實機軸數的關係）。

## 5. Task 與訊息（供 FlowControl 使用）

`Model\ACSTask.cs`：
- `AcsMoveTask : IDeviceTask`（`TaskType = Motion`）。建構參數含 Axis、DependencyAxis、Position、DependencyPosition、等待/逾時設定。`ExecuteAsync` 依 `MotionTaskCommand` 分派：
  - `MoveTo_Position`（單軸，Axis 為 NONE 時退而用 DependencyAxis）、`MoveTo_Position_Axes`（多軸）
  - `Set_Velocity`、`Halt`
  - `Wait_Until_Stop` / `Wait_Until_Position` / `Wait_Until_Settled`（Stop 後會再做 48 ms 的 Settled 檢查）
- `AcsMoveTaskTest`：測試用子類。
- `AcsRunBufferTask : IDeviceTask`：執行 ACSPL+ Buffer。
- `ACSTaskCommandMessage : BaseDeviceTaskCommandMessage`：Task 回報用，含 `AxesInvolved`、`FinalPositions`、`IsAllAxesInSafePosition`、`ErrorAxes`、`ErrorDetail`；`CommandType = "ACSTaskCommand"`。

`MotionTaskCommand` 列舉：Halt、Jog、Relative_Move、MoveTo_Position、MoveTo_Position_Axes、Wait_Until_Stop、Wait_Until_Position、Wait_Until_Settled、Set_Velocity、Set_PEG、Run_Buffer、Unknown。
> `Jog`、`Relative_Move`、`Set_PEG`、`Run_Buffer` 在 `AcsMoveTask.ExecuteAsync` 的 switch 中未見對應 case（僅依 grep 結果，未讀完整個 switch，未驗證）。

## 6. 其他 Model

- `AxisData : NotifyObjectBase`：軸號、IsMoving/IsInPosition/IsAccelerating/IsEnable/IsHomed、左右/軟體限位、Fault/Motor/Flag 狀態、Reference/Feedback 位置、速度、PE、速度/加減速參數。另有 `AxisEventData`（Messenger 事件）。
- `MappingModel`：2D 精度補償。`InitialRefferencePointArray`（起點、間距、數量）→ `SetRefAndRealPointArray`（讀量測檔）→ `CalculateDeltaPointArray` → `WriteMapZoneToACS`（寫入控制器）。主程式 `Mapping2D_*` 命令使用，但**這些命令目前已停用**（每個命令開頭即 `return;`，見 `MODULE_Mapping2D.md`），因此此類別實際上未被執行。
- `IOBitStatus`、`PortStatusData`、`TerminalLogEntry`、`BufferProgramData`、`PegModeEnum`。

## 7. UI（可被主程式嵌入）

`View\UserControls\`：`MotionDashboard`（主面板）、`AxesUserControl`、`AxisUserControl`、`MotionUserControl`；`View\`：`MotionDashboardWindow`、`TerminalView`、`DigitalIOView`、`BufferProgramView`、`EventLogView`。
主程式 `MainWindow.xaml` 以 `xmlns:v_Motion=Win_ACSController_472.View.UserControls` 引用；VM 為 `MotionDashboardControlModel`（1360 行，`IRecipient<AxisData>`，命令：AxisEnabled/AxesEnabled/AxisHome/AxisFunMove/AxisHalt/StepChanged）。ACS 專案自身的 `ViewModel\MainWindowViewModel`（1118 行）供獨立執行測試用。

## 8. EasyMotion（獨立工具）

`IEasyMotionService`：Connect/Disconnect、Start/StopMonitoring、Enable/Disable、MoveRelative/Absolute、Jog±、Halt/HaltAll、Buffer 編譯與執行、`GetProgramError`；事件 `AxisStatesUpdated`、`BufferStatesUpdated`、`ErrorOccurred`。不在 SimpleSuperBIN.sln 的引用中。

## 9. 觀察到的風險／待確認

1. 錯誤輪詢每秒自動 `FCLEAR`：故障被清除前是否已通知上層並中止流程？（需查主程式 `HandleAxisEventDataMessage` 與 `AcsErrorMessageChanged` 的訂閱，未驗證）
2. 掃描器 12 ms 輪詢且在 `Task.Run` 內，例外只寫 `Debug.WriteLine`，掃描失敗時 UI 狀態可能停在舊值。
3. 以字串送 Messenger 訊息，接收端靠 `IRecipient<string>` 識別。
4. `AcsMoveTask` 未處理的 `MotionTaskCommand`（見第 5 節）。
5. csproj 輸出類型為 `WinExe` 卻被當函式庫參照。
