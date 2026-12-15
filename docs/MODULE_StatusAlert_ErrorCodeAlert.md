# StatusAlertWindow／ErrorCodeAlertWindow（狀態確認與錯誤碼警示）

檔案：`ViewModel\StatusAlertWindowViewModel.cs`（196 行，含 `StatusAlertMessage`）、`ViewModel\ErrorCodeAlertWindowViewModel.cs`（299 行，含 `ErrorCodeModel`）、`View\StatusAlertWindow.xaml(.cs)`、`View\ErrorCodeAlertWindow.xaml(.cs)`。

## 1. 兩者的分工
| | StatusAlertWindow | ErrorCodeAlertWindow |
|---|---|---|
| 用途 | 流程啟動前的**確認對話框**（OK／Cancel）＋雷射手動控制 | 設備**錯誤碼清單**警示視窗（急停、門檢、軸極限等） |
| 開啟方式 | `ShowDialog()`（模態），每次重設 `Left/Top/ButtonType/AlertMessage` 後共用同一個 VM | `Show()`（非模態單例 `_ErrorCodeAlertWindowSingleton`），或由頁面按鈕 `ShowDialog()`（約 3422） |
| 結果 | `IsOKPressed` | 無（只有清單與旁路開關） |

## 2. StatusAlertWindowViewModel
- `ButtonType`：0=僅 OK；1=OK+Cancel；2=OK+Cancel+雷射控制（Run／Stop／Fire）。設定時同步 `UseOKButton/UseCancelButton/UseLaserControl`。
- 命令：`OKCommand`（`IsOKPressed=true`、`RequestClose(true)`）、`CancelCommand`（`RequestClose(false)`）、`CloseWindowCommand`、`LaserTriggerCommand`／`LaserStopCommand`／`LaserRunCommand`（分別送 `StatusAlertMessage(Fire/Stop/Run)`）。
- View（code-behind）：`RequestClose` → `IsOKPressed = requestClose` → `Close()`。
- **`StatusAlertMessage` 的實際定義是 `StatusAlertMessage(LaserTaskCommand command)`**，只用於雷射按鈕；CLAUDE.md 5.3／第 11 節寫的 `StatusAlertMessage("警告訊息", ButtonType.OK)`（彈窗用）與程式不符，專案內沒有這個建構子。
- `MainWindowViewModel.HandleStatusAlertMessage`（約 3849）：
  - `Fire`：檢查 `AttenuationValue` 在 0–100，之後排入 Energy OFF → PGConfig 532nm → Attenuator → Burst Continuous → Energy Maximum 等 LaserTask。
  - `Run`／`Stop`：各排入一個 LaserTask。
  - 全部走 `_FlowControl.AddTask`，不直接操作硬體（符合 Task 管線概念）。
- 使用點（`MainWindowViewModel`，皆為「設定 VM 屬性 → new StatusAlertWindow → ShowDialog → 看 `IsOKPressed`」）：1255–1302、1508–1539、1615–1644、3099–3166、3244–3288；訊息例如「製程未選取」「即將開始自動流程…」「即將開始 BeamView 流程…」「{errorMsg}，請確認設備狀態或按下 OK 繼續」。`errorMsg` 來自預檢（約 3370：Laser／BeamView／EnergyMax 未連線）。
- 視窗位置：`Left/Top` 用主視窗中心（`Application.Current.MainWindow`）；4878–4882 另有初始位置設定（StatusAlert 置中，ErrorCodeAlert 固定 24,24）。

## 3. ErrorCodeAlertWindowViewModel
- 集合 `ErrorCodeDatas`（`ErrorCodeModel`：`Code`、`Level`、`Source`、`Description`）；`AddErrorCode` 以 `Code` 去重；`RemoveErrorCode(code)`。
- `ErrorCodeModel(ErrorListModel)` 建構子：`Level←Level`、`Source←Type`、`Description←Descriptions`（資料來自 DB `ErrorList` 表）。
- 旗標：`IsErrorCheckByPass`（略過錯誤檢查）、`IsDoorCheckByPass`（略過門檢）、`IsBuzzer`（設定時只寫 LogMessage「三色燈BZ」）。
- 命令：`CloseWindowCommand`（**先清空 `ErrorCodeDatas` 再關閉**）、`HOMECommand`、`EnableAxesCommand`。

## 4. 錯誤檢查管線（MainWindowViewModel）
```
CheckStatusAsync（約 4300，被週期性呼叫）
  讀 DIPorts：
	DI[0] 緊急停止 → 10601；DI[1] 門檢 → 15610（IsDoorCheckByPass 可略過）
	… 其他軸極限／雷射／BeamView 等（逐項 UpdateActiveErrorCode / AddActiveErrorCode）
  每項：AddActiveErrorCode（查 ErrorListDatas，無則用預設字串）/ RemoveActiveErrorCode
		→ 必要時 DOPorts[n]=true 點警示燈、停雷射（StopAsync/ShutdownAsync + AddLaserShutdownTask）
		→ RequestFlowAbortIfNeeded(code, reason)  → _FlowControlAbort = true
  結束：needToShowErrorCodeWindow && !IsErrorCheckByPass && (!suppressAbort || hasSafetyCriticalError)
		→ 若無視窗開啟：new ErrorCodeAlertWindow(...).Show()（單例），否則 Activate；之後 Delay(1000)
```
- `IsSafetyCriticalError`：10601、15610 與各軸（X、Y、Z、T1、T2、R）硬／軟極限共 24 個碼 + 2 個；分類抽到 `IsSafetyCriticalErrorCode(int)`（不含 DEBUG 門檻），`IsSafetyCriticalError` 於 DEBUG 回 false、Release 委派給它。
- `hasSafetyCriticalError`：由 `ErrorCodeAlertWindowVM.ErrorCodeDatas`（目前啟用錯誤碼）以 `IsSafetyCriticalErrorCode` 推導（D18 起），取代原先僅急停／門檢設 true 的做法，使軸極限安全錯誤在初始化期間也正確顯示視窗。
- `suppressAbort`＝正在跑初始化 Recipe 且尚未完成（`_IsInitializingRecipe && !_InitializationRecipeCompleted`）：此時非安全碼不中止流程，且不顯示視窗（除非有安全類錯誤）。

## 5. 疑點／風險（讀碼所得，未實測）
1. **DEBUG 與 Release 行為不同（高可信、需注意）**：
   - `RequestFlowAbortIfNeeded` 在 `#if DEBUG` 只 `Debug.WriteLine`，**不設** `_FlowControlAbort`；
   - `IsSafetyCriticalError` 在 DEBUG 對所有安全碼（含急停 10601、門檢 15610、軸極限）都回傳 `false`。
   → 在 Debug 組態下，急停／門檢／極限不會中止流程，只有警示視窗與雷射停機動作；只有 Release 才會中止。以 Debug 測試安全邏輯會得到與實機不同的結果。
2. **旁路開關無權限控管**（此檔看不到）：`IsErrorCheckByPass`／`IsDoorCheckByPass` 為普通屬性；旁路門檢後 DI 為 false 也不會顯示錯誤。是否只有特定 UserMode 可操作需看 `ErrorCodeAlertWindow.xaml` 的繫結（未確認）。
3. **`CloseWindowCommand` 清空錯誤清單**：關閉視窗即清空 `ErrorCodeDatas`；若錯誤仍存在，下一輪 `CheckStatusAsync` 會再加回並重新彈出（`Delay(1000)`），使用者無法真正關閉；若 `IsErrorCheckByPass` 為 true 則不再彈出。
4. **`HOMECommand`／`EnableAxesCommand`／`IsBuzzer` 只寫 Log，沒有實際動作**（Log 層級為 Warning，且名稱 "SetAxes"/"SetIO" 誤導）。實際歸零／Enable／蜂鳴器是否由別處處理，未確認。
5. **`RequestClose` 在 ErrorCodeAlertWindow 沒有任何發送者**：`_ViewModel.RequestClose` 被訂閱，但 VM 沒有呼叫它，也沒有 OK 命令；`IsOKPressed`、`ButtonType`、`Use*Button`、`AlertMessage`、`_LogEntry` 等多為 StatusAlert 複製貼上後的殘留欄位。
6. **兩個 View 的 `_ViewModel_RequestClose` 使用 `(bool)requestClose`**：傳入 null 會 NullReference／InvalidOperation（目前只傳 true／false）。
7. **事件未解除**：兩個 View 訂閱 `CloseWindow`／`RequestClose` 後，在 `OnClosed` 都沒有取消訂閱；而 VM 是**長期共用**的（StatusAlert 每次 new Window 都會再多訂閱一次），多次開啟後同一事件會累積多個 handler，且舊視窗物件無法被回收（記憶體洩漏），關閉時也會對已關閉的視窗呼叫 `Close()`（WPF 對已關閉視窗呼叫 `Close()` 可能丟 `InvalidOperationException`，未實測）。
8. **StatusAlertWindowVM 狀態殘留**：`IsOKPressed` 設為 true 後不會重置；之後的 Cancel 只靠 View 的 `RequestClose` handler 設成 false，若視窗被 X 按鈕關閉（未走命令），`IsOKPressed` 維持上次的值，可能被誤判為 OK。（`IsCancelPressed` 同樣不會重置，且沒有地方使用。）
9. **用 `MessageBox` 取代的規範落差**：本專案確有彈窗 VM，但 StatusAlert 開窗的邏輯寫在 `MainWindowViewModel` 內（直接 `new Window`），違反 CLAUDE.md 5.1「ViewModel 禁止 UI 控制項」。
10. **`CheckStatusAsync` 內重複的 `Task.Run + Delay(1000)`** 讓單次檢查可能阻塞 1 秒以上；急停時還 `await StopAsync()`，在 UI 執行緒上等待（是否在 UI 執行緒執行未確認）。
11. **`using System.Reflection.Emit`**（ErrorCodeAlertWindowViewModel 第 5 行）無用；與 `Win_SuperBBase_DLL.Model` 的 `Label` 型別可能衝突，是此 using 存在的疑似原因（推測）。
12. 約 4607 行 `if (_FlowControlAbort)` 原本 `&& false` 停用（D18 已重啟為完整 STOP 收尾）；與第 1 點一同暗示曾為了除錯停用自動中止。
13. 錯誤碼 15303–15356 的軸命名含 T1／T2，與 `MotionControlPanelModel`（X、Y0、Y1、Z、R）不同，後者已確認未被使用。
