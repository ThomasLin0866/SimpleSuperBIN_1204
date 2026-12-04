# FlowControl／FlowTask（任務排程器）

檔案（`FlowControl\`）：`FlowControl.cs`（`TaskFlowControl`，435 行）、`FlowTask.cs`（`FlowTask`、`DelayTask`，116 行）、`FlowTaskControlMessage.cs`（`FlowControlTaskCommand`、`TaskFlowControlMessage`，28 行）。命名空間 `SimpleSuperbIN_472.FlowControl`。

## 1. 角色
單一工作者的 FIFO 排程器：Recipe Step 的 `BuildTasks()` 產生 `IDeviceTask`，用 `AddTask` 排入 `ConcurrentQueue`，`StartAsync` 迴圈逐一 `await task.ExecuteAsync(token)`。完成後把各裝置 Task 的 `TaskCompleted` 事件轉成對應的 Messenger 訊息給 `MainWindowViewModel`。

## 2. `TaskFlowControl`
| 成員 | 說明 |
|---|---|
| 狀態 | `IsRunning`、`IsPaused`、`IsBusy`、`CurrentTask`、`QueueTaskCount`、`FinishedTaskCount`、`PendingTasks`、`NextTaskType/Description` |
| 事件 | `TaskStarted`、`TaskCompleted`、`TaskFailed(task, Exception)`（取消時 Exception=null） |
| `AddTask` | 送 LogMessage、Enqueue、`QueueTaskCount++` |
| `StartAsync(token?)` | 已在跑則直接 return；建立連結 CTS；迴圈：無任務 → `Delay(10)` 輪詢；有任務 → `Delay(10)` → Subscribe → Started → `ExecuteAsync` → Completed；結束後若 `IsPaused` 則等待；`Finished++`，送 `UpgradeProcess` 訊息（含 Finished／Queue）；若是 `FlowTask(Reset)` 則計數歸零 |
| 例外 | `OperationCanceledException` → `TaskFailed(null)` 並 `break` 離開迴圈；其他例外 → `TaskFailed(ex)` **繼續下一個任務** |
| `Pause/Resume` | 只設 `_isPaused`，且只在「目前任務結束後」才生效 |
| `Stop/Abort` | 兩者**實作完全相同**：清旗標、計數歸零、`_cts.Cancel()`、清空佇列 |
| `Clear` | 只清佇列（不動計數） |
| `StartAsync_Backup` | 舊版備份，無 try/catch/finally，全專案未使用 |

### Task 完成事件 → Messenger（`OnTaskCompleted`）
| Task | 訊息 |
|---|---|
| `AcsMoveTask` | `ACSTaskCommandMessage`（IsSuccess、Axis、Action、Position、DependencyAxis／Position、TakeTime） |
| `AcsRunBufferTask` | `ACSTaskCommandMessage`（`Run_Buffer`） |
| `LaserTask` | `LaserTaskCommandMessage`（IsSuccess、Value） |
| `EnergyMaxTask` | `EnergyMaxTaskCommandMessage` |
| `RemoteControlRecipeTask` | `RemoteControlTaskCommandMessage` |
| `FlowTask` | `TaskFlowControlMessage`（Action、IsSuccess） |
- 訂閱依 `DeviceTaskType` 分派（Motion／Laser／RemoteControl／EnergyMax／FlowControl）。**Vision、BeamView、IO（`IOTask`）、`DelayTask` 沒有訂閱**，完成時不會發任何訊息（原始碼註解僅提到 Vision／Light／BeamView「目前無需訂閱」，未提 IO）。

## 3. `FlowTask` / `DelayTask`
- `FlowTask(action, description, waitTimeout)`：`Reset/Start/Stop/Delay` 都只是 `DelayTask(ms)`（預設 1000 ms）；其他值記錄 "Unknown action" 但仍視為成功。
- 實際「業務效果」在 `MainWindowViewModel.HandleTaskFlowControlMessage`（約 4066）：
  - `Start`：記錄開始時間、啟動計時器、`SyncSpotLightToStage`、`SetAxisDataAsDefault`
  - `Stop`：已連線則 `HaltAllSystemAxes`、停計時器、同步光點
  - `Reset`：同步光點與軸資料
  - `UpgradeProcess`：`TaskProgress = Finished/Queue`、更新歷史選取列與經過時間
- `DelayTask`：`TaskType` 為 `FlowControl`，但 `FlowTask` 內部建立的 DelayTask 其 `TaskCompleted` 沒有被任何人訂閱（只有 FlowTask 自己會 raise）。
- `FlowControlTaskCommand`：`Start, Stop, Reset, UpgradeProcess, Delay, Unknown = 5`。

## 4. 主程式整合（MainWindowViewModel）
- 建構時注入 `_FlowControl`（約 74），訂閱 `TaskStarted/Completed/Failed`（683–685，Dispose 時解除）；註冊 `TaskFlowControlMessage`（91）。
- `StartAsync` 呼叫位置：約 2899（`_flowControlStartTask = _FlowControl.StartAsync(FlowControlToken)`，含 `_flowControlCts` 重建與 100 ms 後檢查 `IsFaulted`），以及 1239（Stop 指令的重啟）。
- `FlowControlStopCommand`（1225）：設 `_FlowControlRunningAbort/_FlowControlAbort=true` → `HaltAllSystemAxes` → `_FlowControl.Stop()` → 背景 1 秒後重新 `StartAsync`，再把 `_FlowControlAbort=false`。
- 中止旗標以 `ctx.IsAbortRequested = () => _FlowControlAbort || _FlowControlRunningAbort` 傳給 Step（與 CLAUDE.md 第 7 節一致）。
- `Pause()/Resume()` 在 MainWindowViewModel 內沒有搜尋到呼叫（可能由 UI 之外的路徑使用，未驗證）。
- 錯誤檢查路徑約 4930–4935：`!_FlowControlAbort && !ErrorCodeAlertWindowVM.IsErrorCheckByPass` 時設 `_FlowControlAbort = true`；約 4607 有 `if (_FlowControlAbort && false)` 的停用程式碼。

## 5. 疑點／風險（讀碼所得，未實測）
1. **Stop 後立刻重啟的競態（中高可信）**：`Stop()` 自行把 `_isRunning=false`，1 秒後 `StartAsync` 的 `if (_isRunning) return` 防護因此失效。若舊迴圈中的任務未即時響應取消，可能同時存在兩個迴圈；而舊迴圈的 `finally` 會 `_cts?.Dispose(); _cts = null`，可能把新迴圈剛建立的 `_cts` 一起清掉，造成新迴圈 `_cts.Token` 的 NullReference 或取消失效。
2. **`Stop()` 與 `Abort()` 沒有差別**，名稱語意重複。
3. **`Pause` 不會暫停執行中的任務**，只在該任務完成後才停；而且是輪詢 `Delay(10)`。
4. **失敗不中斷流程**：非取消例外只觸發 `TaskFailed` 就繼續下一個任務；是否停止完全依賴 MainWindowViewModel 設 abort 旗標與 Step 的 `IsAbortRequested`。
5. **`QueueTaskCount` 只增不減**，只在 `Stop/Abort` 或 `FlowTask(Reset)` 才歸零；`Clear()` 不重設，進度百分比可能失真。`TaskProgress` 在 queue=0 時被硬改成 1。
6. **取消時 `break` 離開迴圈**，但該任務不計入 Finished，也不發 `UpgradeProcess`；而 `FlowTask.ExecuteAsync` 的 `finally` 在取消時仍會 raise `TaskCompleted(false)`，導致 `Stop` 訊息可能在取消後仍被處理。
7. **常駐輪詢**：迴圈在佇列為空時每 10 ms 喚醒；每個任務前還多一個固定 `Delay(10)`（每個任務至少多 10 ms，大量 `MovePathStep` 點位時累積可觀）。
8. **Messenger 在執行緒池上送出**：`OnTaskCompleted` 在任務執行緒呼叫，`HandleTaskFlowControlMessage` 會改 UI 屬性（`TaskProgress` 等）與呼叫 `SyncSpotLightToStage`；是否有 Dispatcher 封送未確認（`SetProperty` 的 PropertyChanged 若由背景執行緒觸發，繫結 UI 可能出錯，未驗證）。
9. **`FlowTask` 的 `Unknown action` 仍回報成功**；`UpgradeProcess` 命令名稱疑似拼錯（Upgrade vs Update）。
10. 事件委派 `TaskStarted/Completed/Failed` 在 handler 丟例外時會落入 `catch (Exception)`，被當成任務失敗（`TaskFailed` 又可能再丟例外）。
11. 註解有亂碼（如第 153、290 行），推測是檔案以非 UTF-8 儲存過。
12. `HandleTaskFlowControlMessage` 內 `int.Parse` 無保護；`Reset` 分支的 `Debug.WriteLine` 取用 `MotionDashboardViewModel.StagePosXValue` 沒有 `?.`，與前一行 `?.` 不一致，若為 null 會 NRE。
