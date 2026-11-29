# Go 範例

這個目錄只放 Go 才需要的東西；不分語言的 script 和 hook 在 [../../common](../../common)，
由 Makefile 的 `COMMON` 變數取用。兩者合起來，就是一個把原則（[../../docs/principles.md](../../docs/principles.md)）
全部實作出來的最小 Go 專案。

先依[根目錄的採用說明](../../README.zh-TW.md#新-repo-採用完整範例)展平並初始化獨立 repo，
再安裝 hooks。第一次執行 `verify` 會下載鎖定版本的 golangci-lint。

## 在自己的專案裡照著做

1. 把 `common/` 的檔案和這個目錄的檔案都放到專案根目錄，Makefile 改成 `COMMON := .`。
2. 改 `go.mod` 的 module 路徑，同時改 import 裡的 `example.com/app`；
   把 `Makefile` 的 `bin/app` 改成新的名字。
3. 刪掉 `internal/greet` 和 `cmd/app`，換成你自己的程式碼。
4. 用 [../../templates/AGENTS.md](../../templates/AGENTS.md) 開 `AGENTS.md`。
   這個目錄的 `AGENTS.md` 可以當成填好的參考。
5. `make hooks && make verify`。

## 裡面有什麼（都是 Go 專用）

| 檔案 | 作用 |
| --- | --- |
| `Makefile` | target 名稱跟 principles.md 第 2 節一致；`verify-slowest` 從 `go test -v` 的 `--- PASS` 行列出最慢的單一測試；`verify-size` 只算非測試的 `.go` 檔；`TEST_COUNT` 控制每個測試跑幾次 |
| `.golangci.yaml` | 24 個 linter；`paralleltest` 和 `tparallel` 要求測試平行執行；`forbidigo` 擋 `fmt.Print*` 和 `log.*`；`nolintlint` 規定停用時要指定 linter 並附上原因；`gocyclo` 15 |
| `scripts/install-golangci.sh` | 下載鎖定版本的 release 並驗 checksum |
| `.gitlab-ci.yml` | 只跑 `make verify`，第一次用到 lint 時才下載工具；CI 的整體預算放寬到 300 秒，`TEST_COUNT=2` 讓打亂順序的測試跑兩次 |
| `.gitignore` | 目錄不加結尾斜線，`.tools` 才擋得到 symlink |

`cmd/app` 示範了 `main` 只負責接線、`run` 透過注入的 `io.Writer` 輸出，
所以整合測試不需要啟動 process。
