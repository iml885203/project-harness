# 原則

這些原則不分語言，各語言範例只是把它們實作出來。需要判斷的部分（測試放哪一層、
要不要改結構、怎麼寫指令檔）可參考[工程實務](practices)。

## 1. 每個品質要求都由機器檢查

一條規則再重要，只要沒有 gate 在檢查，就等於沒有執行。要守住一條規則，就加一個
gate，不要只寫一句「請小心」的註解。

人只讀三樣東西：`docs/`、issue 的完成條件，以及報告。讓這三樣東西保持正確，本身就是工作的一部分。

## 2. `verify` 通過就是完成

一個專案只有一個完成的定義：`verify` 這個 task 回傳 0。task 用那個語言原生的 task runner
執行，照那個語言的開發者習慣來：前端用 `package.json` 的 scripts，.NET 用 repo 根目錄的
`build.cs`（`dotnet run build.cs -- verify`），本身沒有 task runner 的 Go 用 make。

不變的是 task 的名字。每個專案都有下面這組 task，agent 換到哪個專案都用同一組名字；
`AGENTS.md` 的 Gate 一段寫明這個專案怎麼執行它們。

| task | 做什麼 |
| --- | --- |
| `verify-precommit` | 格式、lint、依賴檔是否乾淨、`verify-docs`、`verify-size`、`verify-tracked`、`verify-agents-md`（不編譯，要快） |
| `verify-prepush` | build 加上全部的單元測試和整合測試 |
| `verify-fast` | 上面兩個加起來，不設時間限制，開發時用 |
| `verify` | 跟 `verify-fast` 跑一樣的東西，但有時間預算 |
| `verify-slowest` | 從環境變數 `LOG` 指向的測試輸出，印出每個測試的 `<秒數> <測試名稱>`，最慢的在前 |

`common/` 的 script 和 hook 透過 runner 呼叫這些 task：環境變數 `VERIFY_RUNNER`，
沒有就讀根目錄的單行檔 `.verify-runner`（例如 `dotnet run build.cs --`），都沒有就用 make。

## 3. hook 只是方便，真正的 gate 是 pipeline

hook 跟著 repo 走（`.git/hooks` 只存在於單一 clone）。但 `git commit -n` 可以跳過 hook，
所以 pipeline 一定要再跑一次 `verify`。hook 的用處只是省下一趟來回。

不要有「clone 之後要記得先跑一次」的步驟，那一定會被忘記。git 不會自動執行 repo 裡的 hook，
所以用那個語言的 hook 工具，把啟用掛在大家本來就會跑的安裝依賴上：前端用 Husky（`prepare` script），
.NET 用 Husky.Net（restore 之後的 MSBuild target），hook 只是呼叫 `verify-precommit`、`verify-prepush`。
工具同理：能由依賴管理裝的（npm 套件、dotnet local tool、SDK 由 `global.json` 鎖定）就不另外裝。

依賴管理裝不了的工具，由第一個用到它的 task 自己裝：發現沒有或版本不對，就下載鎖定版本並驗 checksum，
之後直接用。Go 的 golangci-lint 和 janus 的 d2 都這樣裝。只有生態系完全沒有掛點的才留手動 task：
Go 沒有安裝依賴的步驟可以掛 hook，所以 Go 範例保留 `make hooks`。CI 不需要 hook，要關掉自動安裝（Husky.Net 設 `HUSKY=0`）。

## 4. 時間預算

真正的 gate 是單一測試：超過 5 秒（`VERIFY_UNIT_BUDGET`）就失敗。算的是每個測試自己的時間，
不是整個 package 或 test class：後者會隨測試數量變長，量到的不是設計問題。慢的單位通常是在真的等，
該用假時鐘或短 timeout；測試要等某個 process 或某個條件時，要等那個事件發生，不要寫死 sleep。

整體預算（`VERIFY_BUDGET`，預設 60 秒）量到的不只是程式碼，也是機器：同時跑很多 agent
的筆電、規格小的 CI runner 都會拉長時間。所以每個環境設自己的整體預算，理由寫在設定旁邊。
兩種超時都會列出最慢的測試（`scripts/verify-budget.sh`）。`verify-fast` 不設上限。

## 5. 不准為了讓工作過關而削弱 gate

不准降低門檻、不准不寫原因就關掉 lint、不准放寬規則、不准刪掉失敗的測試、不准改弱 assertion。
這些都屬於修改 harness。如果你認為某個 gate 本身錯了，就直接說出來並解釋原因，
當成一個獨立的變更來處理。

調整環境不算削弱：換大一點的 runner、減少 CI worker、設定某個環境的整體預算或 CI 的
expect timeout，附上原因就可以做。分界是：改環境可以，改門檻和 assertion 不行。

會被拿來繞過 gate 的機制，要由 lint 本身來管：例如規定停用 lint 時必須指定 linter
並附上原因（Go 用 `nolintlint` 的 `require-specific` 和 `require-explanation`）。

## 6. 工具要鎖版本，也要驗 checksum

lint、formatter 這類工具，一律下載鎖定版本的 release 檔並驗證 checksum，驗過才解壓。
不要用 `curl | sh`，那等於用開發者的權限執行沒鎖版本的程式碼；也不要依賴每次都要
重新 resolve 一大串模組的安裝方式，因為只要網路暫時出錯，build 就會在程式碼沒變的情況下失敗。

## 7. 依程式碼的性質選測試層，不要依檔名

- **規則層**：純粹的判斷邏輯，放在程式碼旁邊，用 table test 窮舉所有情況。
- **整合層**：一個模組搭配真正的協作者，只 fake 外部的東西（HTTP server、外部執行檔）。
  內部的 handler 和 service 由這一層涵蓋，不另外替它們寫測試。
- **邊界層**：只測與第三方之間的轉換，餵 `testdata/` 裡錄下來的真實 payload，不連網路。
- **端對端**：數量少而且是刻意安排的，不放進 `verify`，要在 CI 另開 job，或寫明何時要手動跑。

一個測試很難放進任何一層，代表程式碼本身把規則和 I/O 混在一起了：要拆的是程式碼，不是測試。
把 assertion 刪掉之後還會通過的測試，比沒有測試更糟。

測試要能平行、打亂順序執行，CI 再重複跑一次：依賴執行順序或時間精度的測試，
在本機會過、在慢的 runner 上才壞，而且會壞在別人的變更上。

## 8. 不變式要有名字，也要有測試

系統一定要守住的性質（例如 fail closed、機敏資料不寫進紀錄），要在 `AGENTS.md`
逐條列出，每一條後面寫上守住它的測試名稱。測試名稱用完整的句子寫，讓清單本身就能當成規格來讀。

`verify-agents-md` 檢查列出的每個測試都存在：測試改名之後，清單不會悄悄指向不存在的東西。

## 9. 文件只描述現在的狀態

不寫歷史：不要版本紀錄、不要「以前是 / 改成」、不要附日期的變更說明。歷史留給 git log 和 issue。
東西一變，就把文件改寫成新的現況。還不支援的功能也算現況：直接寫明，附上 issue 連結。
程式碼註解也照這條規則：寫原因，不要寫當初怎麼發現的。

`verify-docs`（[common/scripts/verify-docs.sh](../common/scripts/verify-docs.sh)）擋得住
changelog／歷史標題，以及日期開頭的標題或條目。寫在句子裡的歷史沒辦法不誤判地抓出來，
所以那部分只能靠這條規則。

## 10. 選長期的解法

做出你願意長期保留的設計，不要上之後還得拆掉的 workaround。長期解法現在太大或被擋住，
就開一個 issue 把它寫清楚，不要先用 hack 解套。把限制放在長期介面後面可以接受（例如設定欄位
的來源暫時是固定值）；用捷徑把限制寫死進程式碼則不行。

真的要留一個短期標記時，`TODO`／`FIXME`／`HACK`／`XXX` 一定要帶上追蹤它的 issue，
寫成 `TODO(#12)`；沒帶的會被 `verify-docs` 擋下。

## 11. 每個決定都要服務 `docs/goal.md`

`docs/goal.md` 寫這個專案要解決的問題、一句話目標、原則，以及不做什麼。開 issue
前先對照它；issue 模板會要求寫出這張服務哪個問題。服務不到 goal 的變更就屬於範圍外。
兩個選項衝突時，由 goal.md 裡的原則決定。

## 12. 重構是完成的一部分

開發速度掉下來，通常不是因為某次改壞了，而是每次都在現有的形狀裡繞路：多一個 boolean 參數、
多一個分支、把邏輯複製一份。agent 尤其如此，它很少主動做 red-green-refactor 的第三步。

能交給機器的部分就交給機器：原始碼檔案超過 600 行就失敗（`verify-size`）。大檔案是平行變更
互相衝突的地方，也是最容易「再加一個分支」的地方。已經超過的檔案列在 `.size-allowlist`，
這份清單只能變短：檔案變小時數字也要跟著調低。

機器判斷不了的部分（這次的變更有沒有繞過結構），交給 review。review 用提問的方式提出，
寫明結構上的替代方案和代價，不擋 pipeline：誤判率高的 gate 只會被繞過。
判斷的訊號見[重構](practices/refactoring.md)。

## 13. 驗證整合結果

平行變更各自通過的檢查只涵蓋各自的版本。依專案流程整合後，在整合結果上重跑 `verify`，並重播受影響的行為。

symlink 和 `.tools`、`.tmp` 這類本機目錄不准 commit（`verify-tracked`）；`.gitignore`
寫 `.tools` 而不是 `.tools/`，因為結尾的斜線只匹配目錄，擋不到 symlink；`verify-tracked` 也會擋結尾有斜線的條目。

## 14. 指令檔保留專案特有的資訊

`AGENTS.md` 每個 session 都會載入，平行的 agent 也都會改到它；它越長，衝突越多，
agent 越要花力氣調和互相拉扯的指令。所以：

- **根目錄的 `AGENTS.md` 是索引**：專案一段話、gate、不變式、這個 repo 特有的坑。
  上限 150 行（`verify-agents-md`）。
- **只跟某個區塊有關的，寫在那個目錄的 `AGENTS.md`**，agent 讀到那裡的檔案時才載入。
- **不寫看檔案就知道的事**，也不寫已經有 gate 在擋的規則：gate 失敗的訊息本身就要說清楚怎麼修，
  那才是 agent 會讀到的指示。
- **需要判斷的通用做法放在可選讀的參考文件**。強烈的語氣只留給真正會出事的地方。
- **少給範例，多花心思設計介面**：範例會把 agent 的做法收窄；一個參數清楚的 script 或 Makefile target
  比一段說明更可靠。

只放 `AGENTS.md`，不放 `CLAUDE.md`：Claude Code 從 v2.1.277 起原生讀 `AGENTS.md`，
但同一層或上層只要有 `CLAUDE.md` 或 `CLAUDE.local.md`，它就不讀 `AGENTS.md`。

出處：[The new rules of context engineering for Claude 5 generation models](https://claude.dev/blog/the-new-rules-of-context-engineering-for-claude-5-generation-models/)、
[Claude Code：AGENTS.md](https://code.claude.com/docs/en/memory#agents-md)。
