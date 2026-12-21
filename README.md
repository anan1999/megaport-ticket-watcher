# 大港開唱 2027 查票通知

在 Windows 上追蹤[拓元一般預售票專區](https://tixcraft.com/ticket/area/27_megaport/24353)的雙日聯票、船鳴套票、3/20 和 3/21 單日票。看到可購買的票種時，程式會顯示提醒、停止追蹤，並透過 Gmail 寄一封信給自己。沒有自動選票、下單或付款功能。

**[下載 Windows x64 版](https://github.com/anan1999/megaport-ticket-watcher/releases/latest/download/Megaport-win-x64.zip)** · [查看版本與校驗碼](https://github.com/anan1999/megaport-ticket-watcher/releases/latest)

> **建議長時間追蹤時選擇 60 秒。** 在一次 5 秒間隔的實測中，第 16 次查詢收到網站限制，目前版本遇到限制時會暫停查票。這是單次觀察，實際限制可能不同。

## 開始使用

1. 將 ZIP 完整解壓縮，在同一資料夾中保留執行檔和三個 DLL，再開啟 `Megaport.exe`。需有 Windows x64、.NET Framework 4.8 及 [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。
2. 首次啟動時，程式會開啟指定場次。若上次已暫停，重開後仍會維持暫停。右上方可選 **5、10、15、30 或 60 秒**，首次預設 60 秒。變更會在這台電腦上保存。若網站載入較慢，程式會等本次完成才開始下一次。
3. 若要寄信，輸入自己的 Gmail 地址與 16 位 [Google 應用程式密碼](https://myaccount.google.com/apppasswords)。請先啟用 Google 兩步驟驗證。部分帳戶無法建立應用程式密碼。請勿填入平常登入 Google 的密碼。
4. 如需重開後沿用，先勾選「在此 Windows 帳戶加密儲存」，再按「驗證並啟用寄信」。看到「Gmail 已驗證」即表示登入成功。驗證過程不寄測試信。

可以縮小視窗。請讓電腦保持清醒、連網，關閉程式或關機會停止查票。電腦重新啟動後須自行開啟程式。如在啟用 Gmail 前偵測到有票，程式會顯示當時的票種，完成驗證後可寄出該次結果。

## 判讀與限制

| 頁面狀態 | 程式行為 |
| --- | --- |
| 有可操作的票種連結或按鈕，且明示可售或正數餘量 | 顯示票種和查詢時間，已啟用 Gmail 時寄給本人，停止本輪查票 |
| 四種票均已售完 | 依選定間隔再次檢查，不寄信 |
| 頁面不符、無法讀取或狀態不明 | 不寄信，依連續失敗次數等待 1、2、4、8 分鐘，成功後恢復原間隔 |
| 網站回傳 HTTP 403、429，顯示限制存取提示或重新導向其他網址 | 停止自動重試並將間隔調回 60 秒。待網站恢復後，手動按「繼續查票」 |

這是非官方工具，僅支援上述中文一般預售票頁面。不使用 AI、Codex 或外部模型 API。頻繁重新載入會增加流量，也可能觸發網站限制。請遵守售票網站規則，若出現排隊或驗證畫面，請暫停查票並查看網頁。網頁改版、延遲或短暫釋票都可能造成漏報。通知不保留票券，以購票頁面實際狀態為準。程式最晚於台灣時間 2027 年 3 月 22 日零時停止追蹤。

若程式顯示「寄送未確認」，請先核對 Gmail 寄件備份。確定未送出時，可在視窗中重新驗證並補寄。

## 本機資料與隱私

Gmail 透過 `smtp.gmail.com:587` 與 STARTTLS 寄送，寄件人與收件人相同。未勾選儲存時，密碼僅於本次執行期間使用。勾選後透過 Windows DPAPI 以目前使用者的身分加密。要移除設定，請按「停用並清除設定」。不再使用時，可在 Google 帳戶撤銷該應用程式密碼。

本機目錄 `%LOCALAPPDATA%\Megaport24353` 包含查詢紀錄 `watch.log`、間隔設定 `interval.txt`、暫停標記 `paused.flag`、WebView2 資料 `Browser` 及選用的加密檔 `gmail.dpapi`。請勿上傳這個目錄，回報問題前請遮蔽個人資訊。

## 自行編譯與測試

在 Windows PowerShell 5.1 或 PowerShell 7 中，從專案根目錄執行下列指令。首次編譯會從 NuGet 取得指定版本的 Microsoft WebView2 SDK，核對 SHA-256 後使用系統的 .NET Framework C# 編譯器。產物位於 `build\Megaport\`。

```powershell
.\build.ps1
```

若已安裝 Node.js 18 或更新版本，可執行離線測試。測試使用模擬的票區資料、計時情境與 SMTP 對話，不登入 Gmail、不寄信，也不連線到售票頁。

```powershell
.\build.ps1 -Test
```

發行包中的 `LICENSE.txt`、`NOTICE.txt` 隨 Microsoft WebView2 SDK 提供，適用於該元件。此專案與拓元及活動主辦單位無隸屬關係。
