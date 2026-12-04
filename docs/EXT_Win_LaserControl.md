# Win_LaserControl 雷射控制

路徑：`C:\cs_projects\Win_LaserControl\Win_LaserControl\`（main，本機 bcda4e2，2026-06-10）

| 專案 | 類型 | 說明 |
|---|---|---|
| `Win_LaserControl_DLL` | Library v4.8 | 核心：`ILaserService`、EKSPLA 實作、`LaserTask`、傳輸層 |
| `Win_LaserControl` | WinExe v4.8 | 獨立測試 UI（`LaserControlModel` 915 行、`LaserControl.xaml`）；**主程式以 `LaserControlModel` 作為 Engineer > Laser 頁的 VM** |
| `CEKSPLA` | Library v4.7.2 | 舊式 `EKSPLA_NLL468` / `RemoteControlApi`（與 DLL 內 `RemoteControlApi.cs` 重複） |
| `Win_LaserControl_Test` | Library v4.8 | xunit/MSTest/Moq 測試（`EKSPLAServiceTests`、`LaserHttpAdapterTests`、`LaserTaskTests`、`MockLaserService`） |

相依：`Win_SuperBBase_DLL`、`Win_SerialControl_DLL`（`SerialConfig` 等）、CommunityToolkit.Mvvm、Newtonsoft.Json。

## 1. 分層
```
LaserTask (IDeviceTask)  ←  Recipe LaserStep / 主程式 FlowControl
		│
ILaserService ── EKSPLAService（實際使用）／DefaultService（空實作）／CoherentService（未實作）
		│
LaserSession + SerialService(Win_SerialControl) ／ LaserHttpAdapter / LaserRs232Adapter
		│
ITransport：HttpTransport / SerialTransport
```
- `LaserManager`：註冊 `Default`、`EKSPLA_NLL468`（`EKSPLAService("NLL468")`）、`NLL497`（實際傳 `"EKSPLA_NT230_PGD238"`）；`SelectLaser(name)` 設定 `CurrentLaser`。
- `LaserInitService`：依 `InitOptions`（HTTP: IP/Port；RS232: COM）建立 transport + device → Connect → `HealthCheckAsync` → `ProbeAsync`。
- `ConnectionTypeEnum`：USB, RS232, HTTP, TCPIP, Toal(sic), USB_adv, RS232_adv, TCPIP_adv。
- `EKSPLALaserFactory` 只支援 `"NLL468"`；`EKSPLA_NLL468_Model`(601)、`EKSPLA_NT230_PGD238_Model`(494) 為另一套較舊的實作。

## 2. ILaserService 主要成員
`ConnectAsync/Disconnect/Close`、`InitializeAsync`、`ReadAsync`、`WriteAsync(command, ct, parameter)`（回傳 `(Code, Ticket)`）、
`CheckStatusAsync(ticket)`、`SendCommandAsync`、`ApplyConfigAsync()` / `ApplyConfigAsync(wv, attn, burst)`、
`FireAsync/RunAsync/StopAsync/ListAsync/WaitAsync`、`IsConnected`、`LastError`、`StateChanged` 事件。

## 3. EKSPLAService（849 行）
- 建構時依 modelName 設 `DeviceName`，並立即 `Initialize()`。Messenger 預設 `WeakReferenceMessenger.Default`。
- `ConnectAsync`：已連線直接回 true；否則 10 秒逾時內 `InitializeAsync`。
- 狀態：`PGConfigList`（355nm/532nm/1064nm，索引 0–2）、`EnergyLevelList`（OFF / Adjustment / Maximum）、三個波長各自的 `Attn…Value`、`BurstLength`。
- `ApplyConfigAsync()`（30 秒逾時，每步 `Delay(500)`）：
  `/?EXE/Stop` → `SetPGConfig` → `SetAttnValue{355|532|1064}nm` → `SetBurstLength` → `SetEnergyLevel`。整段約 2 秒以上。
- 高階 API 實為指令包裝：`FireAsync` = `SetBurstMode Trigger`、`RunAsync` = `Run`、`StopAsync` = `Stop`。
- `EKSPLACommandCatalog.BuildDefault()`：指令目錄（`LaserCommandModel`：Category/DisplayName/CommandText/ParamRange）。

## 4. LaserTask
`LaserTaskCommand`：Fire, Run, Stop, Energy, PGConfig, Attenuator, Burst, Wait, Unknown。
- 已連線：Fire/Run/Stop/Wait 呼叫對應 API；PGConfig/Attenuator/Energy/Burst 皆為 `WriteAsync(Mode, ct, 值)`（Attenuator 用 `Value.ToString()`，其餘用 `ValueStr`）。
  非 Wait 的指令執行後再 `Delay(WaitTime)`（預設 1000 ms）。
- **未連線**：只有 Wait / Fire 會改為 `Delay(WaitTime)`，其他指令直接略過，且仍標記成功。
- `LaserTaskCommandMessage : BaseDeviceTaskCommandMessage`（`Instruction`、`Parameters`），主程式 `HandleLaserTaskCommandMessage`（約 3971 行）接收。

## 5. 主程式整合
- `Module\LaserControlModule`：包 `LaserControlModel`（`ControlVM`），提供 `ConnectAsync/DisconnectAsync/StopAsync/ShutdownAsync`、`CurrentLaser`、`AttenuationValue`。
- `MainWindowViewModel`：約 2507 行建立並連線；3370 行 Recipe 啟動前檢查「Laser 未連線」；4340–4390 行錯誤時 `StopAsync` / `ShutdownAsync`；
  3861 行 `LaserTask(Attenuator, "532nm", …)`；`RecipeRuntimeContext.LaserProvider` 回傳 `CurrentLaser`。

## 6. 疑點／風險（未驗證）
1. 雷射未連線時 Fire/Run/Stop/Attenuator 等任務靜默成功。與 CLAUDE.md 第 12 節第 4 項「AUTO RUN 在雷射能量 OFF 時觸發」可能相關。
2. `ApplyConfigAsync` 每步固定 500 ms，且是先 `Stop` 再設定。Recipe 逐點調整 Attenuator/BurstCount 時，若每點都走此流程，對節拍影響大，待查 `MovePathStep`。
3. `LaserTask` 的 Attenuator 以 `Mode` 當指令名。主程式 3861 行傳入的是 `"532nm"`，不像 `/?EXE/SetAttnValue532nm` 之類的指令，需確認 `WriteAsync` 是否有對應轉換。
4. `LaserManager` 的鍵名 `NLL497` 與實際型號 `EKSPLA_NT230_PGD238` 不一致；`EKSPLALaserFactory` 只認 NLL468。
5. 重複程式：`CEKSPLA` 與 DLL 內各有 `RemoteControlApi.cs`；`EKSPLA_NLL468_Model` 與 `EKSPLAService` 並存。
6. `CoherentService` 全部未實作；`Tests\` 資料夾（DLL 內）幾乎為空殼（12 行）。
7. `Win_LaserControl` 為 WinExe 卻被主程式引用其 VM。
