# Win_IOController 數位／類比 I/O

路徑：`C:\cs_projects\Win_IOController\Win_IOController\`（main，本機 524bbd9，2026-06-04）

| 專案 | 類型 | 說明 |
|---|---|---|
| `Win_IOController_DLL` | Library v4.8 | I/O 抽象、Advantech 實作、`IOTask` |
| `Win_IOController_472` | Exe v4.8 | 獨立測試程式（`MainWindowViewModel` 454 行、`DIOPortViewModel`） |

相依：`Automation.BDaq4`（Advantech DAQNavi，HintPath `C:\Advantech\DAQNavi\Automation.BDaq\4.0.0.0\`，由 `C:\cs_projects\Directory.Build.props` 的 ReferencePath 補）、
`Win_SuperBBase_DLL`、CommunityToolkit.Mvvm。**沒有安裝 DAQNavi 的電腦無法建置。**

## 1. 現行路徑（主程式實際使用）
```
IOControlModule（主程式 Module\）
   └─ IOControlService（DLL Service\）— 依 DioSettingModel.Type 分成 DIPorts / DOPorts / DIOFlags（"DI"/"DO"/"FLAG"）
		└─ IIOAdapt ← IOAdaptFactory.Create(vendor, boardType) → AdvantechIOAdapt
			  └─ Automation.BDaq: InstantDoCtrl / InstantDiCtrl / InstantAoCtrl / InstantAiCtrl
IOTask (IDeviceTask) ← Recipe DIOStep，透過 RecipeRuntimeContext.IOControl（= IOService.IOAdapt）
```
- 主程式 `MainWindowViewModel` 約 1718 行：`new IOControlModule(_Messenger, dioSettings, Advantech, PCIe, IntervalTime)`，`Open(IOCardName)`；約 2933 行把 `IOAdapt` 注入 Recipe context。
- `IIOAdapt`：`Open/Close`、`Write/Read(port)`、`WriteBit/ReadBit(port, bit)`、`AoSetValue/AiGetValue`、`PollingInterval`、`StatusChanged`。

## 2. AdvantechIOAdapt（348 行）
- `Open(deviceName)`：DO/DI/AO/AI 四種 Ctrl 各自 try/catch 建立，**任何一種成功即視為開啟成功**；失敗的僅寫 `Debug.WriteLine` 並設為 null。
- 輸入偵測：DI 有 `Interrupt` 事件，**同時**啟動輪詢 Task（預設 100 ms，逐 port 比對 `_diPortCache`，變化時送 `StatusChanged`，Direction=Input）。
- `WriteBit` 成功不發出 `StatusChanged`（相關程式被註解掉）；失敗回傳 false，例外只寫 Debug。
- 事件載荷 `IOStatusChangedEventArgs`（IsOpen, DeviceName, Port, Bit, Value(byte), Direction, Message）；整 port 變化時 `Bit = null`，由上層自行比對位元。

## 3. IOTask
`IOTask(IIOAdapt, IOControlType, IOControlDirection, port, bit, value, delayMs = 50)`：
- 只處理 **Digital + Output**：`WriteBit(port, bit, value?1:0)`，之後 `Delay(delayMs)`。
- Analog、Input 分支不存在（直接略過但仍回報成功）。
- **不檢查 `WriteBit` 的回傳值**。

## 4. 其他類別（舊式／備用）
- `IIOControl` + `IOControlBase` + `IOControlPCI1732` / `IOControlPCIE1756H` / `IOControlPCIE1884` / `IOControlUSB5862`：依板卡型號的舊實作（每個約 300–360 行），含背景讀取。目前主程式走 `IIOAdapt`，這批疑似未使用。
- `Model\IOControl.cs`（673 行）：最早期版本，使用 `IEventAggregator`（Prism 風格），與其他類別重複。
- `IOControlEnum`：Vendor（Advantech/Other）、BoardType（USB/PCI/PCIe）、Type（Analog/Digital）、Direction。
- `IOControlEventData`（Port/Bit/Status/…/ErrorMsg）：主程式 `HandleIOControlEventMessage` 的訊息型別，Messenger 註冊在約 92 行。

## 5. 主程式端
- `IOControlModule.ToggleDO(port, bit)`：由同 port 各 `DioSettingModel.Value` 組出整個 byte，再呼叫 `WriteDOBit(port, bit, value)`，並寫 Log「IO訊號變化」。
- DIO 設定來自資料表 `Dio_Setting`（`DioSettingModel`：Type、Port、Bit、Name、Value…），UI 標題預設 `DIGITAL INOUT` / `DIGITAL OUTPUT`。

## 6. 疑點／風險（未驗證）
1. `ToggleDO` 把「整個 port 的 byte」當成 `bit` 的值傳給 `WriteDOBit`，而 `WriteBit` 的第三參數應該是 0/1。
   另外 `targetPort` 取的是同 port 的**第一筆**，不一定是被按的 bit。是否因 UI 先改了 `Value` 而剛好可用，需實測確認。
2. `IOTask` 不檢查寫入結果。若 DO 控制器為 null（開卡失敗）或寫入失敗，Recipe 仍繼續執行。對雷射／警示燈等安全相關 DO 有風險。
3. `Open` 只要 DO/DI/AO/AI 任一成功就回 true；可能出現 DO 失敗但被視為已連線。
4. 輪詢 Task 為 fire-and-forget，例外不會回報；DI 同時有 Interrupt 與輪詢，同一次變化可能觸發兩次 `StatusChanged`。
5. `WriteBit` 成功後不發事件，所以 UI 的輸出燈號僅靠 `DioSettingModel.Value` 本地更新，不反映實際硬體狀態。
6. 舊式板卡類別與 `IOControl.cs` 疑似為死碼，增加維護負擔。
7. 沒有硬體的電腦：`IOAdaptFactory`／`Open` 失敗路徑與 `DeviceInformation` 例外是否被妥善處理，需對照 `INI`（`IOCard.ini`）開關。
