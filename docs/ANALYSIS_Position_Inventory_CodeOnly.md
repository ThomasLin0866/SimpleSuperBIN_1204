# Position / X / Y / OFFSET / Z / R / T1 清單（只依程式碼，2026-12-16）

> 來源：產品專案 SimpleSuperBIN_472 與其 DLL（Win_ACSController、Win_SuperBBase、Win_DXFConverter、Win_VisionControl）。
> 不參考 PRODUCT_ENGINEERING_TERMINOLOGY.md。行號為 2026-12-16 工作樹（HEAD 22b238b 之後）。

## A. 變數（程式碼）

### A1. Stage 即時讀值（唯讀，ACS 讀回）
`MotionDashboardControlModel`（Win_ACSController_472）
- `StagePosX/Y/Z/R/T1/T2`（string，顯示用，L196–221）
- `StagePosXValue/YValue/ZValue/RValue/T1Value/T2Value`（double，唯讀，L1206–1217）

### A2. 資料庫位置點 `MotionPositionsModel`（表 Motion_Positions）
- 欄位：Name、Position_x/y/z/r/t1、Type（1=XY 2=Z 3=R 4=T1）、Deletable
- MainWindowViewModel：`MotionPositionsDatas`(L6225)、`MotionPositionData`(L5899)、`SelectedMotionPosition`(L6237)
- 具名屬性：`MotionPosition_LaserOffset`(L6248)、`MotionPosition_CameraOffset`(L6253)、`XY_Pos_PrecitechOffset`(L6258)
- 具名點位（以 Name 字串比對）：XY_Pos_LaserOffset、XY_Pos_CameraOffset、XY_Pos_PrecitechOffset、XY_Pos_Unload、T1_Pos_P0、T1_Pos_P1、使用者自建 PointN

### A3. OFFSET 點位的寫入與使用
Set（L1826–1878）
- XY_Pos_LaserOffset：Stage 絕對讀值
- XY_Pos_CameraOffset / XY_Pos_PrecitechOffset：Stage 讀值 − LaserOffset（差值）
- 其他：依 Type 1/2/3/4 寫入各軸絕對讀值

GO（L1881）：Type1 → MoveAxesToPoint(X,Y)；名稱為 XY_Pos_LaserOffset 時設 MotionToolLastMotion="Laser"；Type2/3/4 → MoveToPoint(Z/R/T1)

To Camera / To Laser / To Precitech（EngSubPageMotionCustomizeCommand，L1952–2004）
- 位移量 = 目標工具 Offset − 上一個工具 Offset（Laser 視為 0）
- 移動目標 = 目前 Stage 讀值 + 位移量（相對移動）
- 狀態：MotionToolLastMotion

LaserOffset 作為加工基準的使用處
- L1337–1338、L3234–3235：頂點 + LaserOffset
- L1429–1430、L1488–1496：路徑首點／各頂點／末點 + LaserOffset
- L4131/4137/4150/4155、L5045–5046：SpotLightPosX/Y = 位置 − LaserOffset
- L3478–3479：進入 Recipe 頁 RP_PositionX/Y_Value = LaserOffset.Position_x/y

### A4. Recipe 頁（RecipeManagePageModel）
- `RP_PositionX_Value / RP_PositionY_Value`（L990–1016）；只有 MainWindowViewModel L3478–3479 寫入；產品專案內未找到讀取後運算
- 同組：RP_PitchX/Y_Value、RP_Diameter_Value、RP_Delay_Value

### A5. DXF / Canvas
- RecipeManager.ChuckOffsetX/Y（Model L127–128）
- MainWindowViewModel：AddtoChuckOffsetX/Y（L5515–5516）、LastAddtoChuckOffsetX/Y（L5517–5518）
- Set（L1082–1087）：PositionX = ChuckOffsetX + AddtoChuckOffsetX − (DxfCanvasCenterX − DxfBoundsLeft)；ChuckOffsetX += AddtoChuckOffsetX
- Add（L1104–1105）：ChuckOffsetX = AddtoChuckOffsetX
- 滑鼠拖曳（MainWindow.xaml.cs L153–160）：PositionX = deltaX + ChuckOffsetX − (...)；AddtoChuckOffsetX = deltaX
- 選取 DXF（L5555–5556）：AddtoChuckOffsetX = ChuckOffsetX；載入 DXF（L4837）歸零
- 測試寫死值：L3680–3681 ChuckOffsetX/Y = 100
- DxfPathInfo（Win_SuperBBase）：Offset(Point,L237)、OffsetToChuck(Point,L250)
- SelectedDXFSegmentOffsetX/Y（L6333–6334）：只在 L6317–6318 由 Segment.Offset 讀入；TwoWay 輸入框，未找到寫回
- OffsetToChuck：產品專案無讀寫，只在 XAML 顯示
- DXF DLL：DxfBoundsLeft/Top、DxfCanvasCenterX/Y、SpotLightPosX/Y、MousePosX/Y

### A6. 其他
- MotionControlPanelModel：PointPositionData、MotionPositionSelectIndex（頁面被註解，未使用）
- CanvasPageModel._translatePos；DataBaseWindow：PosX/PosY
- RecipeManager.cs 的 maxOffsetX/Y、xOffsets/yOffsets：蛇行路徑局部計算
- MainWindow.xaml.cs clickOffset：滑鼠點擊起點
- Vision：MousePositionX/Y（影像像素）→ VisionMouseX/Y（只在 2D Mapping 子頁顯示）
- VisionUserControl.xaml L22–96：影像幾何中心（ImageWidth/2, ImageHeight/2）畫紅色 20px 圓、50×50 方框與十字線（中心留 ±30px）

## B. UI 頁面欄位

### B1. Recipe 頁
| 標籤 | 綁定 | 輸入/輸出 |
|---|---|---|
| Diameter / Pitch X / Pitch Y | RP_Diameter/PitchX/PitchY_Value | 輸入 |
| Position X / Y (mm) | RP_PositionX/Y_Value | 輸入（進頁時預設 LaserOffset） |
| 列表 Row Index、Position Y、Points 數量 | RowIndex、RowY、Points.Count | 輸出 |
| UnLoad Pos 按鈕 | RecipePageStageCommand("XY_Pos_Unload") | 動作 |

### B2. Home 頁
- 列表 CAD X/Y（Center.X/Y）、Offset X/Y（Offset.X/Y）：輸出
- Stage X/Y/Z/R/T 整列 Collapsed（L672、L694），看不到
- 預覽畫布 SpotLightPosX/Y（綠點）：輸出

### B3. Engineer 頁
右側共用 Jog 區（MotionDashboard.xaml）
- Speed、Step：輸入
- Stage Pos X/Y/Z/R/T1/T2：顯示 Stage 讀值，輸入後按 Enter 直接移動該軸（MotionDashboard.xaml.cs L428–440）
- Enable / Home / Halt / Enables / Kill；T1 的 P0、P1 單選鈕
- To Camera / To Laser（To Precitech 為 Collapsed）
- SupprtLine、Z Axis Enabled 勾選

Stage 子頁
- Axis X/Y/Z/R/T1（Position_x/y/z/r/t1）、Name、Type、Deletable：輸入
- GO / Set / Save / Renew / Delete / Add；類型下拉

Camera 子頁：影像與紅色十字；Brightness。Camera 子頁沒有滑鼠座標綁定
Power Measure、BeamProfile、PowerMeter、Digital IO：無位置欄位
隱藏子頁：2D Mapping（StartX 40.704、StartY 140.340、PitchX/Y 15、CountX/Y 21、Zone；輸出 Current Row/Col/Msg、VisionMouseX/Y）、Point Sensor（Current Defocal）、LCI & Galvo / System / SuperbCON2.0（未展開檢查）

### B4. Canvas 頁
- 「Position X/Y」欄位實際綁 AddtoChuckOffsetX/Y（輸入）
- Bounds Left/Top/W/H：輸出
- 按鈕：Set、Add To Chuck；SAVE DEFAULT IsEnabled=False
- Segment Settings：Offset X/Y（TwoWay 輸入，未見寫回）；Set as Markout、Fix-Beam? 為 IsEnabled=False
- Recipe Information 列表：ToChuck X/Y、CAD X/Y、Offset X/Y（輸出）；L2168 DXFFileName 與 PPType 同在 Grid.Column=8（疊在一起）
- 畫布各 DXF：PositionX/PositionY（Canvas.Left/Top）；DxfCanvasUserControl 的 TransX/Y、MousePos、Bounds 面板整個 Collapsed

### B5. 獨立視窗
- Recipe Editor：MoveAxesStep X、Y；MotionStep X(Position)、Y(Dep. Position)、Axis、DependencyAxis；MovePathStep 無座標欄位
- 資料庫視窗（唯讀）：MotionPositions 顯示 Position_x/y/z（無 r、t1）；RecipeList 顯示 Diameter、PitchX/Y、PosX/PosY；LCIGalvoControl 顯示 Width_offset

### B6. 未使用頁面
- View\Pages\CanvasPage.xaml（DXF_Split_Rect.X/Y）、MainPage.xaml：無引用
- MotionControllerPage：MainWindow.xaml L831–833 被註解

## C. Z / R / T1 的使用
- X、Y、X offset、Y offset：參與加工位置、預覽光點、Stage Set/GO、To Camera/To Laser
- Z：僅手動（Stage 子頁 Type2 點位 Set/GO、Jog 區輸入/使能/Home）。加工流程無 Z 移動。IsZAxisEnabled 只有屬性宣告，無讀取者。L5060 只判斷 Z 的 Home buffer；L3904 Home Z 被註解
- R：僅手動（Type3 點位、Jog 區）。加工流程無 R
- T1：唯一進加工流程的非 XY 軸。T1_Pos_P0 / T1_Pos_P1（Position_t1）：AUTO RUN 開始時若 |P0|≥0.1 先移 P0（L1392–1398）；量測／BeamView 流程移 P1（L1579–1584）；L3413 另一處；Recipes\AutoRun.xaml、BeamView.xaml、EnergyMax.xaml 皆有 Axis="T1" 的 MotionStep；存檔時 P0/P1 同步到 AxisT1.TargetPosition_0/1（L1920–1927）

## D. 觀察（尚未判斷對錯）
1. 「Position X/Y」在不同頁面代表不同東西：Recipe 頁輸入（預設 LaserOffset）、Canvas 頁實為 ChuckOffset 增量、Stage 子頁為點位欄位、Jog 區為 Stage 讀值兼移動指令
2. 畫面上的「Offset」有四種：DXF 線段 Offset、OffsetToChuck(ToChuck)、AddtoChuckOffset、資料庫 XY_Pos_*Offset
3. RP_PositionX/Y_Value 無運算讀取；SelectedDXFSegmentOffsetX/Y 無寫回；OffsetToChuck 無邏輯讀寫
4. Camera/Precitech Offset 的 Set 以 LaserOffset 為基準（差值），LaserOffset 為絕對值；GO 用相對移動
5. 寫入 Position X/Y 的公式分散在多處，無集中函式
6. EngStageGoCommand 無人綁定；MotionControlPanelModel 未使用；IsZAxisEnabled 無讀取者
7. 隱藏或停用：Home 的 Stage Pos 列、DXF 畫布面板、2D Mapping 子頁、Canvas 兩個 CheckBox、To Precitech 按鈕

## E. 勘誤
- 先前說「搜不到十字線繪製」有誤；十字由 VisionUserControl.xaml 畫在影像幾何中心
