# Model：WaferPathGenerator / RecipeManager / ProcessingUnitBuilder

檔案（`SimpleSuperBIN_472\Model\`）：`RecipeManager.cs`（382 行）、`ProcessingUnitBuilder.cs`（63 行）。命名空間 `SimpleSuperbIN_472.Model`。

## 1. 型別一覽
| 型別 | 說明 |
|---|---|
| `enum LaserControlType` | Disabled / GalvoScanner / FixedBeam |
| `SnakePathResult` | 舊版：整條路徑 `Points` + per-point `Attenuators` |
| `SnakeRowResult : NotifyObjectBase` | 一個 row（= 一個加工單位）：`RowIndex`、`RowY`、`Points`、per-point `Attenuators`/`Energies`/`BurstCounts`、`PitchX/PitchY/WaferDiameter`。`FirstAttenuator`/`FirstEnergy`/`FirstBurstCount` 是 UI 用的「整列統一值」，setter 會寫入整個 List；`FirstEnergy` 設定時若有 `EnergyToAttenuatorFunc`（`[JsonIgnore]`，由 RecipeManagePageModel 注入）會同步重算 Attenuator |
| `RecipeManager`（POCO） | 一個加工列給 MainWindowViewModel 用：`Index`、`ChuckOffsetX/Y`、`LaserControl`、`LaserSettingName`（LaserSettingModel）、`RecipeName`、`RecipeDxfPathInfos`、`Attenuators/Energies/BurstCounts` |
| `WaferPathGenerator`（static 方法的 class） | 路徑產生，見第 2 節 |
| `ProcessingUnitBuilder`（static） | `BuildPolylinePathInfo`、`BuildRowUnitsAsRecipeManagers`，見第 3 節 |

## 2. WaferPathGenerator 演算法
目前實際使用：`GenerateCenterSnakeRowsWithAttenuators(pitchX, pitchY, waferDiameter, defaultAttenuator, defaultEnergy, defaultBurstCount)`（RecipeManagePageModel S-Type）。
`GenerateCenterSnakePath`、`GenerateCenterSnakePathWithAttenuators` 僅被 `SType_Backup` 使用；`GenerateMaxSnakePath` 未見呼叫（未全域搜尋確認）。

演算法（以晶圓中心 (0,0) 為原點，**中心對齊網格**）：
1. `R = D/2`；`maxOffsetX = R - pitchX/2`、`maxOffsetY = R - pitchY/2`。
2. Y 偏移：`0, ±pitchY, ±2·pitchY …`，共 `ySteps = (int)(maxOffsetY / pitchY)` 組；X 同理（`xSteps = (int)(maxOffsetX / pitchX)`）。
3. 對每個 (x, y)，檢查 chip 的**四個角**到原點距離² ≤ R²，全在晶圓內才保留。
4. 依 Y 由小到大排 row；每 row 內 X 由小到大，**奇數 row（i%2==1）反轉**（蛇形）。
5. 每 row 輸出一個 `SnakeRowResult`（Attenuator/Energy 取 2 位小數）。

範例（D=200、chip 30×30）：`ySteps = int(85/30) = 2` → Y 偏移 0、±30、±60（5 列）；X 同為 5 欄位候選；再以四角檢查剔除角落（例如 (±60, ±60) 角點距離 √(75²+75²)≈106 > 100 被剔除）。因為網格以中心為準，列／欄數恆為奇數；與 pitch 對齊邊緣的排法不同。

U-Type 不使用此類：由 RecipeManagePageModel 直接建兩條水平線（下 L→R、上 R→L）。

## 3. ProcessingUnitBuilder
- `BuildPolylinePathInfo(pts, layerName, color)`：`pts` 為 null 或少於 2 點 → **回傳 null**；否則建 `DxfPathInfo`（LwPolyline、非閉合、預設白色）。
- `BuildRowUnitsAsRecipeManagers(rows, laserSetting, recipeName, laserControlType)`：每 row → 一個 `RecipeManager`；`Index = i+1`、`pathInfo.Handle = Index`、LayerName `Row{i:00}_Snake`；`Attenuators/Energies/BurstCounts` 直接引用 row 的 List。

## 4. 疑點／風險（程式碼閱讀得出，未實測）
1. **單點 row 造成 NullReference（高可信）**：`BuildRowUnitsAsRecipeManagers` 第 40–41 行 `BuildPolylinePathInfo(...)` 對少於 2 點回傳 null，隨後 `pathInfo.Index = …` 即 NRE。只要某一 row 只有 1 個 chip（pitch 大、或邊緣列，例如 pitch 接近晶圓直徑）就會發生；這也與先前在舊目錄觀察到的 `ProcessingUnitBuilder` NullReferenceException 相符（該紀錄已作廢，此處僅為程式碼推論）。
2. **List 以參考共用**：`RecipeManager.Attenuators/Energies/BurstCounts` 與 `SnakeRowResult` 同一個 List 物件；使用者在 UI 修改 `FirstEnergy` 等值，會在「Apply」前就影響已產生的 `GeneratedRecipeManagers`，`RecipeParameterChanged` 的意義因此模糊。`LaserSettingName` 也是同一個 `LaserSettingModel` 參考（S-Type 流程會改 `AttnValue`）。
3. **pitch ≤ 0 或 NaN 無防護**：pitch=0 時 `maxOffset/0 = ∞`，`(int)∞` 結果未定義；負值 pitch 產生空結果。UI 端僅送 Log 不中止（見 MODULE_RecipeManagePage）。
4. **浮點比較**：四角檢查使用 `d2 > r2`，恰好落在邊界（例如 100 的整數倍）時以浮點精度為準，邊界 chip 取捨可能不穩定。
5. **蛇形方向只改 X 順序**：row 之間不考慮最短移動；奇數 row 反轉是依 row 序號（含因 chip 被剔除而縮短的 row），非依實際位置，因此相鄰 row 起訖點仍相連但距離不一定最短（可能是預期）。
6. 中心對齊網格不等於「最多 chip」：`GenerateMaxSnakePath`（左下起算）才是另一種排法，目前似乎未被使用；若業務需求是最大化 chip 數量，需確認預期排法。
7. `(double cx, double cy)[]` 等 ValueTuple 語法在 .NET Framework 4.8 可用，但依賴 `System.ValueTuple`；現能建置，僅備註。
8. `SnakeRowResult.Handle`／`Index` 的編號規則（Index 從 1 開始、Handle=Index）與 DXF 載入路徑的 Handle 語意（`ulong`，真實 DXF handle）不同；若與 DXF 流程混用 `SaveDxfFile(targetHandle…)` 可能對不上（未驗證）。
