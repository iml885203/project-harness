[English](README.md) · **繁體中文**

# Project Harness

Project Harness 提供可重用的檢查、模板，以及可執行的 Go 和 .NET 範例，讓你為專案建立驗證流程。範例示範如何在本機、Git hooks 和 CI 執行相同的檢查，涵蓋格式、靜態分析、測試和原始碼行數等專案規則。

選定一個 commit，再把需要的檔案複製到自己的 repo。各 repo 自行維護規則、門檻、工具版本與後續更新。要採用新版時，複製需要的檔案並評審差異。

![採用流程。選定 Project Harness 的 commit，複製完整範例或單項檢查，再到自己的 repo 執行。](docs/images/adoption-zh-TW.svg)

## 先試跑一項檢查

從這份 checkout 的根目錄執行共用行數檢查，檢查 Go 範例。你需要 Git，以及有標準工具的 Unix shell。

```sh
(cd examples/go && sh ../../common/scripts/verify-size.sh '*.go' ':!*_test.go')
```

內附的範例會成功結束，不會印出訊息。超過預設 600 行的原始碼會列出路徑與行數。檢查使用 Git pathspec 選取檔案，移植到其他專案時請依原始碼範圍調整。

## 新 repo 採用完整範例

Checkout 要採用的 commit，再從其根目錄執行。選用 `go` 或 `dotnet`，把 `target` 設成尚未存在的目錄。建議先在一次性目錄跑通範例，再換成自己的程式碼。

```sh
lang=go
target="../my-project"
mkdir "$target" &&
  cp -R "examples/$lang/." "$target/" &&
  cp -R common/.githooks common/scripts "$target/" &&
  cd "$target" &&
  git init &&
  git add .
```

從新 repo 的根目錄執行所選語言的指令。兩個範例都需要支援 `git hook run` 的 Git、Bash、sh 和標準 Unix 工具。

**Go** 需要 make、curl 和 Go 1.27.0 以上。首次驗證會下載固定版本的 golangci-lint。

```sh
make COMMON=. hooks
COMMON=. git hook run pre-commit
COMMON=. git hook run pre-push
make COMMON=. verify
./bin/app World
```

**.NET** 需要 [global.json](examples/dotnet/global.json) 指定的 .NET 10 SDK feature band，首次 restore 需存取 NuGet。

```sh
dotnet restore App.slnx
git hook run pre-commit
git hook run pre-push
COMMON=. dotnet run build.cs -- verify
dotnet run --project src/App -- World
```

驗證成功時結束狀態為 0，最後一個指令會印出 `hello, World`。[Go 範例](examples/go)和 [.NET 範例](examples/dotnet)說明改名、套件鎖定與 hook 設定。兩者都附有用於獨立 repo 的 `.gitlab-ci.yml`。請依 runner 設定調整 tags，或在其他 CI 服務中採用對應的 verify 指令與工具版本。

## 既有 repo 先加一項檢查

從目標 repo 根目錄執行，先把 `source` 指向選定版本的 checkout。下例複製行數檢查並用於 Go 原始碼。

```sh
source="/absolute/path/to/project-harness"
mkdir -p scripts
cp -i "$source/common/scripts/verify-size.sh" scripts/
sh scripts/verify-size.sh '*.go' ':!*_test.go'
```

檢查通過後，把指令接入自己的驗證入口或 CI。[共用腳本與 hooks](common)列出其他檢查及其輸入。接入 hook 前，先檢查目標 repo 的 `core.hooksPath`，再把採用的檢查合併到既有 hook 入口。

## 參考文件

- [AGENTS.md 模板](templates/AGENTS.md)、[goal 模板](templates/goal.md)和 [issue 模板](templates/.gitlab/issue_templates/Default.md)。按需複製並填寫，在目標 repo 的 `AGENTS.md` 記錄入口與檢查位置。
- [新增語言](docs/new-language.md)
- [設計原則](docs/principles.md)
- [工程實務](docs/practices)
- [來源與移植範圍](docs/provenance.md)

## 授權

[MIT](LICENSE)
