# Win_RemoteControl（遠端控制 SuperbCON 2.0 的 TCP 客戶端）

路徑：`C:\cs_projects\Win_RemoteControl\Win_RemoteControl\`（main，本機 35c2467）

**用途**：透過 TCP（預設 port 23，主程式連 `127.0.0.1`）控制另一個程式 **SuperbCON 2.0**（雷射加工軟體），
載入 `.rcp` Recipe、設定變數、編譯、執行。與本專案自己的 `NamedPipeService` 無直接關係。

| 專案 | 說明 |
|---|---|
| `Win_RemoteControl_DLL` | 核心函式庫（主程式引用） |
| `Win_RemoteControl` | 獨立測試 UI（`MainWindowViewModel` 589 行） |
| `SuperbinAPI` | `SuperbCON_API.cs`（2212 行），另一份較舊／獨立的 API 包裝（`SuperbCON_API : IDisposable`） |

## 1. DLL 分層
```
RemoteControlModel（1163 行，對外門面，實作 IRemoteControl）
   ├─ RemoteControlService（1104 行，IRemoteControlService：指令層 + Sync 輪詢等待）
   │     └─ TcpRemoteControlTransport（205 行，IRemoteControlTransport：TcpClient、可選 MessageId／Checksum）
   └─ RemoteControlMonitor（188 行，背景輪詢狀態，事件 StateChanged → RCMEvent）
RemoteControlRecipeTask（IDeviceTask，TaskType=RemoteControl）  動作：Compile / Run
```
- `RemoteControlCommands`：文字指令常數（CONNECT、STATUS、LOAD、UNLOAD、ACTIVATE、SETVAR/GETVAR、COMPILE、RUN、PAUSE、CONTINUE、CANCEL、ESTIMATE、REMAINING、HOME、MOVE、GETPOS、LASERON/OFF、GET/SET_OUTPUT、QUEUE…）。
- `RemoteControlStatusParser` 解析 STATUS 回應；`IniManager` 讀 `LaserConf.ini` 等設定（`LoadAPIConf<T>`）。
- `Model\*Parameters`（Barcode/Circle/Line/Rectangle/Text/Wrapping4d）：Recipe 命令參數資料類別。
- `RemoteControlModel` 還能 `CheckAppAlive()`（以行程名偵測）與 `ExecuteApp()`（依 `LaserConf.ini` 的 `AppPath` 啟動 SuperbCON.exe）。

## 2. 主程式整合（`SimpleSuperBIN_472\ViewModel\MainWindowViewModel.cs`）
- 啟動：約 2422 行 `new RemoteControlModel()` → `Connect(IPAddress.Loopback)` → 連上則 `ConnectedToHardware`；`IsRemoteControlOpend = _RCMModel.IsConnected`（約 2449）。功能由 INI 旗標 RemoteControl 控制。
- **PowerMeter 量測流程（約 1190–1220）**：
  1. `RecipeUnload` + `RecipeLoad` `Files\Recipes\PowerMeter.rcp`
  2. `SetVar`：`repetition_startkHz`、`interval`、`loopCount`、`CoolingTime`、`EmittedTime`、`MeasurementTime`
  3. 若未連硬體則 `ConnectedToHardware`
  4. 加入 `RemoteControlRecipeTask(Compile)`，再加 `Run`（已連硬體時）
  即由 SuperbCON 2.0 負責出光與掃頻，本專案的 EnergyMax 負責量測。
- 關閉：約 482–494 行 Disconnect + Dispose。
- 訊息類別 `RemoteControlTaskCommandMessage`。

## 3. 疑點／風險（未驗證）
1. `RemoteControlRecipeTask.ExecuteAsync`：未連線時只設 `_ErrorMessage` 然後 `return`，**進 finally 後 `isSuccess=false`**，但 `finally` 又用 `_ErrorMessage = message`（"Done"）覆蓋原錯誤文字，錯誤原因被洗掉。
2. `Run` 動作在 `IsConnectedToHardware == false` 時**什麼都不做**，且 `isSuccess` 仍為 true（`_ErrorMessage` 為空）。PowerMeter 量測可能「成功」但實際沒出光。
3. 主程式約 1207 行 `if (!IsConnectedToHardware) ConnectedToHardware`；回傳值與 `errorMsg` 後續未見檢查（未完整確認）。
4. `loopCount = (End-Start)/Incremental` 為 double 字串化，且少算起點那一次（+1）；`Incremental=0` 會得到無限大。
5. Port 固定 23（Telnet 埠）；`ExecuteApp` 與 `CheckAppAlive` 依 `LaserConf.ini` 的 `AppPath`；`Process.Start` 後無等待服務就緒。
6. `ExecuteAsync_Back` 為舊版殘留；`SuperbinAPI\SuperbCON_API.cs`（2212 行）與 DLL 內容疑似重複，是否仍有使用待確認。
7. 輪詢式 Sync（`CompileSync` / `RunSync` 預設逾時 60 s、`Estimate/Remaining` 逾時 60 s），逾時行為在主程式未見特別處理。
8. 同一份 `RemoteControlApi.cs` 在 Win_LaserControl 的 CEKSPLA 內亦有（見 EXT_Win_LaserControl），兩者關係待確認。
9. 尚未讀：`RemoteControlMonitor`、`IniManager`、`RemoteControlService` 後半（變數／軸／IO 指令）、`SuperbCON_API`、測試 UI。
