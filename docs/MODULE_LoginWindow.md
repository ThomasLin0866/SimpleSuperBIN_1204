# LoginWindowViewModel（登入／權限切換）

檔案：`ViewModel\LoginWindowViewModel.cs`（353 行）、`View\LoginWindowView.xaml(.cs)`。同檔定義 `LoginWindowMessage`。

## 1. 角色
管理 Operator／Engineer／Admin 三級權限切換。VM 只做帳密比對並以 Messenger 通知，`MainWindowViewModel` 收到後設定 `UserMode`（0=Admin、1=Engineer、2=Operator）。

## 2. 結構
| 項目 | 內容 |
|---|---|
| 建構子 | `()`、`(IMessenger)` |
| 屬性 | `Author`（AuthEnum）、`AuthorDisplayName`、`IsAuthenticated`、`IsLoggedIn`（＝IsAuthenticated）、`IsLoginButtonVisible`、`AccountInput`、`PasswordInput`、`LoginMessage`、`IsLoginPanelVisible`、`AccountDatas` |
| 事件 | `CloseWindow(bool?)`、`ClearPassword()`，由 View 訂閱 |
| 命令 | `ToggleLoginPanelCommand`、`LoginCommand`、`LogoutCommand`（CanExecute＝`IsLoggedIn`）、`CancelCommand` |
| `ParseUserLevel` | `"0"/"ADM"/"ADMIN"`→Admin；`"1"/"ENG"/"ENGINEER"`→Engineer；其他→Operator（不分大小寫） |

## 3. 流程
```
MainWindowViewModel.SelectPageType(PageEnum.User)
  → new LoginWindowView(LoginWindowVM) { Owner = MainWindow }.ShowDialog()
LoginCommand
  比對 AccountDatas（Account、Password 皆 Ordinal 明文比對）
  成功 → Author/IsAuthenticated，Send LogMessage + LoginWindowMessage("Login")，清空輸入，CloseWindow(true)
  失敗 → Operator，IsAuthenticated=false，Send LoginWindowMessage("LoginFailed")，清密碼（視窗不關）
LogoutCommand → Operator，Send "Logout"（視窗不關）
CancelCommand → Operator、IsAuthenticated=true，Send "Login"（非 "Cancel"），CloseWindow(true)
MainWindowViewModel.HandleLoginWindowMessage（約 4142）→ UserMode；並寫 LogMessage
```
- `LoginWindowVM` 在 MainWindowViewModel 建構後的初始化（約 123）建立，`AccountDatas` 由 `InitializeSQLite` 載入後注入（約 124、285），符合 CLAUDE.md 5.4。
- View：`PasswordBox_PasswordChanged` 把密碼寫進 `vm.PasswordInput`（符合 5.2）；`ClearPassword` 事件清除 PasswordBox；`OnClosed` 解除事件。
- Message Action 說明與 CLAUDE.md 第 8 節一致，但 `"Cancel"` 實際不會被 VM 送出（只有 MainWindowViewModel 處理它）。

## 4. 疑點／風險（讀碼所得，未實測）
1. **密碼明文比對**：`AccountModel.Password` 直接與輸入比對；Win_SuperBBase 有 `SuperbCrypt`（AES），是否 DB 內已加密、是否在載入時解密，未確認。
2. **Cancel 等於登入 Operator 並 `IsAuthenticated=true`**：之後 `IsLoginButtonVisible=false`、登出按鈕可用；與 `LoginMessage`「以 Operator 預設登入」一致，屬刻意設計，但「取消」語意與 XML 註解（「不改變 Author」）不符。
3. **登入失敗不關視窗但仍強制 Author=Operator**：若 Engineer 已登入，再輸入錯誤密碼會被降為 Operator 並送出 `LoginFailed`（UserMode=2）。
4. **無失敗次數限制／鎖定**。
5. **`SelectPageType(PageEnum.User)` 在 `ShowDialog()` 之後才設 `IsLoginPanelVisible = true`**，對話框已關閉，此設定看起來無實際作用（`IsLoginPanelVisible` 是否被 XAML 使用未逐一確認）。
6. `Author` 與 `IsAuthenticated` 兩個狀態可能不同步（見第 2 點），且 `IsLoggedIn` 註解寫「非 Operator 就算登入」，實作卻是 `IsAuthenticated`。
7. `SetProperty` 後又手動 `OnPropertyChanged(同名)`，重複通知（全專案常見模式）。
8. 訊息中的 emoji（✅❌👋）若字型不支援會顯示成方塊；原始碼編碼需為 UTF-8（部分檔案註解亂碼，見其他文件）。
9. 無 `IDisposable`；本 VM 沒有 Register，因此無洩漏問題。
10. `CLAUDE.md` 8、9.3 的敘述與程式一致（Admin=0、Engineer=1、Operator=2；預設 `_UserMode = 0`，約 5212，啟動時由登入視窗決定，見約 967 行註解）。
