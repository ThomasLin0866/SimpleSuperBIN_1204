# CheckStatusAsync（機台狀態輪詢與錯誤碼管理）

位置：`MainWindowViewModel.cs` 約 4300–4614（本體）、4908–5059（輔助）；計時器在 `InitializeTimers`（約 2851）。
UI 面（兩個視窗）見 `MODULE_StatusAlert_ErrorCodeAlert.md`，本檔專談輪詢邏輯。

## 1. 觸發方式
`_CheckMachineStatusTimer`（`DispatcherTimer`，**100 ms**）`Tick += async` → `await CheckStatusAsync()`（UI 執行緒）。
`DispatcherTimer` 的 async Tick 不會等待前一次完成，所以前一次因 `Task.Delay(1000)` 或停雷射而延遲時，新的 Tick 仍會重入（見風險 1）。

## 2. 檢查項目（依序）
| 區段 | 條件 | 錯誤碼 | 處理 |
|---|---|---|---|
| DI[0] 急停 | `!DIPorts[0].Value` | 10601 | `DOPorts[3]=true` 點燈；加入錯誤；雷射已連線且未旁路時 `StopAsync + Delay(1000)`；`RequestFlowAbortIfNeeded` |
| DI[1] 門檢 | `!DIPorts[1].Value && !IsDoorCheckByPass` | 15610 | `DOPorts[0]=true`；加入錯誤；`AddLaserShutdownTask` + `ShutdownAsync/StopAsync`；`RequestFlowAbortIfNeeded` |
| ACS 連線 | `!_AcsControllerService.IsConnected` | 20301 | 加入錯誤並請求中止；已連線時移除並往下檢查 |
| X／Y 未回 Home | `_HasRunMotorHomeAxisXBuffer && !IsAxisHomeRequired(AxisX)`（Y 同） | 15309／15319 | 加入錯誤並請求中止 |
| 軸極限 | X、Y、Z、R、T1、T2 逐軸；僅當 X 與 Y 皆「需要 Home」且 MotionStatus 非空 | 基底碼 +0 左硬、+1 右硬、+2 左軟、+3 右軟（15303／15313／15323／15353／15333／15343） | `UpdateAxisLimitError` 更新 MotionStatus 燈號並加入／移除錯誤＋請求中止；同時把加速／Enable／InPos／Moving 狀態寫入 MotionStatus |
| EnergyMax | `_EnergyMaxModule != null && !_IsEnergyMaxInitializing`，`!IsConnected` | 20701 | `UpdateActiveErrorCode` + 請求中止 |
| BeamView | `_BeamViewControlVM != null`，`!IsConnected` | 20801 | 同上 |
| 彈窗 | `needToShow && !IsErrorCheckByPass && (!suppressAbort \|\| hasSafetyCriticalError)` | — | 無視窗開啟時建立單例 `ErrorCodeAlertWindow` 並 `Show()`；已存在則 `Activate()`；若 `_FlowControlAbort` 則執行 `FlowControlStopCommand`（D18 重啟的 STOP hook）；然後 `Delay(1000)` |

DI 索引在 switch 中只處理 0 與 1，其餘 DI 不檢查。

## 3. 輔助方法
- `AddActiveErrorCode`：查 `ErrorListDatas`（DB `ErrorList`）有則用資料庫文字，否則用預設字串；`ErrorCodeAlertWindowVM.AddErrorCode`（以 Code 去重）；設 `needToShow=true`。
- `RemoveActiveErrorCode`、`UpdateActiveErrorCode(isError, ...)`（二擇一）。
- `RequestFlowAbortIfNeeded(code, reason)`：`ShouldAbortForErrorCode` 為真、尚未中止且未旁路時設 `_FlowControlAbort=true`（**DEBUG 組態只寫 Debug 輸出**），並記 `_InitializationAbortReason`。
- `ShouldAbortForErrorCode`：安全碼一律 true；初始化 Recipe 進行中（`suppressAbort`）時其他碼 false；否則 true。
- `IsSafetyCriticalError`：10601、15610 及各軸極限碼；**DEBUG 組態回傳 false，Release 才為 true**。分類抽到 `IsSafetyCriticalErrorCode(int)`（不含 DEBUG 門檻），`hasSafetyCriticalError` 由目前啟用錯誤碼 `ErrorCodeAlertWindowVM.ErrorCodeDatas` 以此 helper 推導（D18 起）。
- `IsAxisHomeRequired(axis)`：該軸的 Home buffer（`MotorHome*Buffer`）≠ `ACSC_NONE`；只處理 X、Y、Z，其餘軸回 false。
- `SyncAlertTowerFromDOPorts`（約 4852）：把 DOPorts 同步到警示燈控制。

## 4. 錯誤碼對照（本檔出現者）
10601 急停；15610 門檢；20301 ACS 未連線；15309／15319 X／Y 未回 Home；15303–15306（X）、15313–15316（Y）、15323–15326（Z）、15333–15336（T1）、15343–15346（T2）、15353–15356（R）軸極限；20701 EnergyMax 未連線；20801 BeamView 未連線。

## 5. 疑點／風險（讀碼所得，未實測）
1. **重入**：100 ms 計時器 + async Tick，函式內有 `Delay(1000)`、`Task.Run(StopAsync …)`。重入時同一錯誤可能重複觸發停雷射／開視窗（單例檢查有 `IsVisible` 判斷，但建立視窗前後無鎖）。
2. **Debug／Release 行為不同**：見 `MODULE_StatusAlert_ErrorCodeAlert.md` 風險 1。在 Debug 下，急停／門檢／極限都不會中止流程。
3. **旁路旗標的不一致**：
   - 急停：不受 `IsDoorCheckByPass` 影響，但雷射停機受 `IsErrorCheckByPass` 影響（旁路時急停也不會停雷射）。
   - 門檢：旁路時整段略過（含錯誤碼、燈號）。
   - 彈窗與中止：`IsErrorCheckByPass` 為 true 時全部不彈、不中止。
   - 其效果是單一旗標就能關閉急停的軟體反應；硬體急停是否獨立切斷，未確認。
4. **初始化 Recipe 期間（`suppressAbort`）**：非安全碼不會中止、也不彈窗；但 ACS 未連線（20301）等不算安全碼，初始化過程中失敗時狀態可能被吞掉。與 CLAUDE.md 所列 `_InitializationRecipeFailed` CS0414 警告是否相關，未驗證。
5. **軸極限只在 X、Y 都需要 Home 時才檢查**（`IsAxisHomeRequired(AxisX) && IsAxisHomeRequired(AxisY)`）：若兩軸其一未設 Home buffer，所有軸（含 Z、R）的極限檢查與 MotionStatus 更新都被跳過。
6. **MotionStatus 名稱含奇怪底線**（`__INPOS`、`____MOV`、`_SRLIMIT`）：以字串 `FirstOrDefault` 比對，與別處定義不一致就會靜默失效（`UpdateAxisLimitError` 對 null 容錯，不會報錯，只是燈不亮）。
7. **每 100 ms 對每個軸做多次 `FirstOrDefault` 線性搜尋**，並在 UI 執行緒執行；效能影響未量測。
8. **`MotionDashboardViewModel.AxisDatas` 在 foreach 中被讀取**：若他處同時修改集合會丟 `InvalidOperationException`；兩者是否同在 UI 執行緒未確認。
9. **錯誤恢復後不自動重置 `_FlowControlAbort`**：此函式只設 true；重置在別處（未追）。
10. **`if (_FlowControlAbort)`**（約 4607）：原本 `&& false` 停用的自動 Stop，D18 已重啟為完整 STOP 收尾（呼叫 `FlowControlStopCommand`）。
11. DI 以索引（0 = 急停、1 = 門檢）硬編碼，DOPorts 以索引（0、3）硬編碼，與 `DioSettingDatas` 的配置沒有關聯；改接線時需同步修改。
12. 錯誤文字（"警告停機 Warning - Stop"、"執行前後 Pre/Post" 等）硬編碼於各處；ErrorList 資料庫有對應資料時才會覆寫。
