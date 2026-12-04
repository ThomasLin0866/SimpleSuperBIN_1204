# FlowControl_Insert_BeamView（BeamView 光斑量測流程入口）

位置：`MainWindowViewModel.cs` 3240–3345（`public void`）；呼叫者：`LaserProfileAutoCommand`（約 1682）。
相關：`Recipes\BeamView.xaml`、`CheckDeviceConnections`（3366）、`LaserContinueTriggerCommand`（1605，同類手寫版）。

## 1. 角色
按下「雷射光斑自動量測」後，**載入 BeamView 腳本 → 驗證 → 編譯成 Task → 排入 `_FlowControl`**；本方法只排隊，不啟動執行（`FlowTask Start` 在腳本內，由 FlowControl 消費）。

## 2. 流程
```
Log「進行BeamView測試流程」
1. StatusAlert 確認（ButtonType=1）「即將開始BeamView流程…」→ 非 OK 則 return
2. 參數：_FlowControlAbort/_FlowControlRunningAbort=false；delayValue（RP_Delay_Value，0→1000）；
   isUseMotion/Laser/BeamView=true、isUseEnergyMax=false、isMoveToP0AfterFlow=true；
   T1_Pos_P0 取自 MotionPositionsDatas 快照（找不到→0.0）
3. CheckDeviceConnections（ACS/Laser/BeamView）失敗 → StatusAlert「…，請確認設備狀態或按下OK繼續」→ 非 OK 則 return
4. SetAxisDataAsDefault；AxesEnabledCommand.Execute；DXFVM.IsUseSpotLight=true；FlowControlHistory.Clear
5. 建 RecipeRuntimeContext：Acs、LaserProvider、EnergyMaxProvider、BeamView(Adapter)、AxisX/Y=AXIS_0/1、IsAbortRequested
6. RecipeFactory.LoadFromXaml(<exe>\Files\Recipes\BeamView.xaml) → Validate(recipe, ctx)
   有錯誤 → Log 後 return（Log 的 Source 寫成 "Initialize Recipe"）
7. Compile → foreach task：若 FlowTask 且 Description=="Flow Stop"，先插入 T1 移回 T1_Pos_P0（20 s 逾時）→ AddTask(task)
```

## 3. BeamView.xaml 步驟（與 CLAUDE.md 6.4 對照）
Flow Start → 雷射前置（Energy OFF、PGConfig 532nm、Attenuator 0）→ Run + Warmup 5 s → T1 移到 **X=7200**（腳本註解寫為 T1_Pos_P1，需依機台修改）→ BurstLength=1、BurstMode=Continuous、Wait、Energy=Maximum、Wait 0.5 s → BeamViewStep `CaptureAndExport`（10 s timeout）→ BeamViewStep `Wait` → Energy OFF → Flow Stop → Flow Reset。
- 「Flow Stop」判斷依據：`FlowStep` 預設描述 `"Flow {Command}"`（FlowStep.cs 25 行），所以只要腳本中 Stop 步驟沒有自訂 Description 就會命中。
- `RestoreBurstMode=Trigger`（CLAUDE.md 6.4）**腳本裡沒有**，結束時雷射仍留在 Continuous 模式；也沒有 `LaserStop`（只有 Energy OFF）。

## 4. 與舊版手寫流程比較
`LaserContinueTriggerCommand`（1605）仍是手寫 Task 序列（Run → T1 P1 → Burst → Energy Adjustment），不走腳本，且不使用 Recipe；兩者功能相近但維護兩份。

## 5. 疑點／風險（讀碼所得，未實測）
1. **T1 位置來源不一致**：腳本寫死 `X="7200"`；結束時回 P0 用 DB 的 `T1_Pos_P0`；舊版用 DB 的 `T1_Pos_P1`。DB 的 P1 改了，腳本不會跟著變。`T1_Pos_P0` 找不到時靜默用 0.0（可能移動到錯誤位置）。
2. **腳本檔位置**：只讀 `<exe>\Files\Recipes\BeamView.xaml`。專案內 `Recipes\BeamView.xaml` 沒有 `CopyToOutputDirectory`，我檢查 `bin\x64\Debug\Files\Recipes\BeamView.xaml` 時**不存在**（本機尚未建置／複製過）；檔案不存在時 `LoadFromXaml` 的行為未確認（可能丟例外，此方法沒有 try/catch，會直接冒到 RelayCommand）。
3. **無 try/catch**：`LoadFromXaml`、`Compile` 若丟例外會使命令崩潰；`Validate` 失敗只寫 Log，不彈窗，使用者看不到原因（Log Source 還是 "Initialize Recipe"）。
4. **`IsOKPressed` 殘留問題**（見 Alert 文件）：確認視窗以 X 關閉時可能沿用上次的 OK。
5. **預檢失敗仍可繼續**：設備未連線時，使用者按 OK 就會繼續排入流程，之後 BeamViewTask 等可能在 device 為 null 時靜默成功（見 FlowControl 文件）。
6. **`isUseEnergyMax=false`、`isUseMotion/Laser/BeamView=true` 為常數**，沒有 UI 連動。`isUseMotion` 等僅用於預檢，不影響腳本內容。
7. **不檢查 FlowControl 是否忙碌**：命令 `LaserProfileAutoCommand` 沒有 `canExecute`（與 1603、1680 的 `!_IsBusy` 不同），流程進行中再按會把第二份任務加進佇列。
8. **ViewModel 直接 `new StatusAlertWindow().ShowDialog()`**，且 Owner 設定行有多餘分號；違反 MVVM 規範（同 Alert 文件）。
9. `ctx.AxisX/AxisY` 寫死 `AXIS_0/1`，而 Home／極限檢查使用 `AxisX/AxisY` 欄位；兩者是否一致未確認。
10. `ctx.PathProvider` 未設定：腳本若含 `MovePathStep` 會取不到點位（BeamView.xaml 沒用到，無影響）。
11. 與 `AutoRun`（約 3099–3166）及初始化 Recipe 的流程幾乎相同，ctx 組裝邏輯重複三份。
