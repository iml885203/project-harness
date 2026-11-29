# common

不分語言的部分。在你的專案裡原樣放到根目錄，路徑保持不變。

| 檔案 | 做什麼 | 需要專案提供 |
| --- | --- | --- |
| `scripts/verify-budget.sh` | 跑 `verify-precommit` 和 `verify-prepush`；單一測試超過 `VERIFY_UNIT_BUDGET`（預設 5 秒）、整體超過 `VERIFY_BUDGET`（預設 60 秒），或計時擷取失敗時，檢查就會失敗 | `verify-slowest` task：從環境變數 `LOG` 指向的測試輸出印出 `<秒數> <測試名稱>`，最慢的在前 |
| `scripts/verify-docs.sh` | 擋三種寫法：沒附 issue 的 `TODO`／`FIXME`／`HACK`／`XXX` 註解、changelog 或歷史標題、日期開頭的標題或條目 | 這個專案得是 git repo |
| `scripts/verify-size.sh` | 原始碼檔案超過 `VERIFY_SIZE_LIMIT` 行（預設 600）就失敗；已經超過的列在 `.size-allowlist`，只能變短 | 用 pathspec 指定哪些算原始碼，例如 `'*.go' ':!*_test.go'` |
| `scripts/verify-tracked.sh` | 擋 commit 進去的 symlink、`.tools`、`.tmp` 這類本機目錄，以及結尾有斜線的 `.gitignore` 條目 | 參數加上這個語言的 build 產物目錄，例如 `bin` |
| `scripts/verify-agents-md.sh` | `AGENTS.md` 裡 `Tests:` 列的測試都要存在；根目錄的 `AGENTS.md` 不超過 `VERIFY_AGENTS_LINES` 行（預設 150） | 測試名稱要能在非 Markdown 檔裡找到同一個字 |
| `.githooks/pre-commit` | 跑 `verify-precommit` | 這個 task |
| `.githooks/pre-push` | 跑 `verify-prepush` | 這個 task |

script 和 hook 用 `VERIFY_RUNNER` 執行 task；沒設就讀根目錄的單行檔 `.verify-runner`，
都沒有就用 `make --no-print-directory`。

hook 怎麼啟用由語言決定，原則是不要有「clone 之後先跑一次」的步驟（[原則第 3 節](../docs/principles.md)）：
.NET 讓 Husky.Net 在 restore 時安裝，`.husky/pre-commit` 轉呼叫這裡的 `.githooks/pre-commit`；
沒有掛點的語言（Go）才用 `git config core.hooksPath` 直接指到 `.githooks`。

## 只抓不會誤判的寫法

這些 script 只擋那些換個讀法也不可能合理的寫法。像「以前是」「改成」這種寫在句子裡的歷史，
沒有辦法跟一般文字分開而不誤判，所以交給評審判斷，見[文件與決策](../docs/practices/docs-and-decisions.md)。
一個常常誤報的 gate 只會被繞過。

失敗訊息要寫出怎麼修：agent 是在 gate 失敗的那一刻讀到它，這比寫在 `AGENTS.md` 裡更有效。

`TODO` 這類標記可以寫成 `TODO(#12)`，或是在括號裡放 issue 的 URL。
