# <project>

<一段話：這個專案做什麼、給誰用。>

要解決的問題、目標和不做什麼在 `docs/goal.md`；開 issue 前先對照它。

## Gate

```
<runner> verify   # 完成的定義
```

<runner> 換成這個專案的 task runner，例如 `make`、`pnpm`、`dotnet run build.cs --`。
工具和 hook 由安裝依賴帶起來（`pnpm install`、`dotnet restore`），不要寫成「先跑一次」。
依賴管理裝不了的工具由第一個用到它的 task 自己裝。只有生態系完全沒有掛點時才在上面加手動的一行，
例如 Go 的 `make hooks`，並寫明為什麼。
`verify` 回傳 0 就是完成；開發中用 `verify-fast`。gate 失敗時照訊息修。
覺得 gate 本身錯了就直接說，不要降低門檻、關掉 lint 或改弱 assertion；
調整環境（runner、worker 數、某個環境的整體預算）附上原因就可以。

（若本 repo 有測試或重構指引，在這裡連到該文件。）

## 不變式

<系統一定要守住的性質，每條附上守住它的測試名稱。`verify-agents-md` 會檢查這些測試存在。>

- **<不變式>。** <一句話說明。>
  Tests: `TestXxx`, `TestYyy`.

## 這個 repo 的坑

<看程式碼看不出來、但一定會踩到的事。看檔案就知道的、gate 已經在擋的，都不要寫。>

-

## 結構

```
<目錄>    <它負責什麼；有自己的 AGENTS.md 就註明>
```

## 慣例

- Commit：`type(scope): description`，英文。
- 程式碼、識別字、註解一律用英文。註解寫原因或不變式，不要重述程式碼。
