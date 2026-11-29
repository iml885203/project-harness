# 新增一個語言的範例

新範例要在 `examples/<language>/` 底下做出一個能跑的最小專案，只放這個語言才需要的東西。
通用的部分已經在 [common/](../common) 裡，透過 task runner 的 `COMMON` 變數取用（Makefile 或 `build.cs` 皆同），不要複製一份。
填不了的位置，在範例的 README 寫明原因。

## 語言要自己填的位置

| 位置 | 要做到什麼 | Go 範例的做法 |
| --- | --- | --- |
| 格式 | 有沒排好的格式就失敗，並印出 diff | `golangci-lint fmt --diff`（gofumpt） |
| lint | 用嚴格的規則集，停用時必須指定 linter 並附上原因 | `.golangci.yaml`，`nolintlint` |
| 禁用的寫法 | 專案的慣例由 lint 擋，不靠 review | `forbidigo` 擋 `fmt.Print*` 與 `log.*` |
| 依賴乾淨 | lockfile 跟宣告不一致就失敗 | `go mod tidy -diff` |
| build | 編譯或打包 | `go build` |
| 測試 | 全部的單元與整合測試，關掉快取、打亂順序；CI 每個測試跑兩次 | `go test -race -shuffle=on -count=$(TEST_COUNT) ./...` |
| 平行測試 | 測試預設平行執行，共用狀態要由 lint 擋下或寫明原因 | `paralleltest`、`tparallel` |
| 最慢的測試 | `verify-slowest` 從 `LOG` 印出每個測試的 `<秒數> <測試名稱>`，最慢的在前；測試輸出要帶每個測試自己的時間 | `go test -v`，用 awk 讀 `--- PASS` 行 |
| 原始碼範圍 | 給 `verify-size` 的 pathspec，排除測試和產生的程式碼 | `'*.go' ':!*_test.go'` |
| build 產物 | 給 `verify-tracked` 的目錄名稱；`.gitignore` 不加結尾斜線 | `bin` |
| 工具安裝 | 鎖版本、驗 checksum；能由依賴管理裝的就不另外裝（.NET：dotnet local tool 和 `global.json`），不行就由第一個用到它的 task 裝進 `.tools/` | `verify-tools` 呼叫 `scripts/install-golangci.sh` |
| hook 啟用 | 掛在大家本來就會跑的安裝依賴上，不要有「先跑一次」的步驟；沒有掛點才留 `hooks` task | 沒有掛點，`make hooks` 把 `core.hooksPath` 指到 `.githooks` |
| task runner | 用這個語言開發者習慣的 runner 實作原則第 2 節的 task；不是 make 就寫 `.verify-runner` | 沒有原生 runner，用 make |
| CI | 只跑 `verify`，關掉自動安裝 hook，可以放寬預算 | `.gitlab-ci.yml` |

## 從 common/ 取用的部分

| 位置 | 檔案 | task 要做的事 |
| --- | --- | --- |
| 時間預算 | `scripts/verify-budget.sh` | `verify` 呼叫它 |
| 文件與 TODO | `scripts/verify-docs.sh` | `verify-docs` 呼叫它，並放進 `verify-precommit` |
| 檔案大小 | `scripts/verify-size.sh` | `verify-size` 帶上原始碼的 pathspec 呼叫它，放進 `verify-precommit` |
| 不該 commit 的檔案 | `scripts/verify-tracked.sh` | `verify-tracked` 帶上 build 產物目錄呼叫它，放進 `verify-precommit` |
| `AGENTS.md` | `scripts/verify-agents-md.sh` | `verify-agents-md` 呼叫它，放進 `verify-precommit` |
| hooks | `.githooks/` | 語言的 hook 工具（或 `hooks` task）啟用後，hook 轉呼叫它 |

.NET 的做法見 [examples/dotnet](../examples/dotnet)：格式、lint、依賴、測試各欄都有對應，入口是 `build.cs`，hook 由 Husky.Net 在 restore 時自動安裝，所以沒有 `tools`、`hooks` task；差異（lint 在 build 時跑、沒有 shuffle）寫在它的 README。

task runner 的 task 名稱（make 的 target、`build.cs` 的參數）要跟 [principles.md](principles.md) 第 2 節一致：common 的
script 靠這些名稱呼叫你的 task，agent 換到不同語言的專案，也還是用同一組指令。

完成之後，在 repo 根目錄的 `.gitlab-ci.yml` 加一個 job，在新範例的目錄裡跑 `verify`。
