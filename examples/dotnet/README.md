# .NET 範例

這個目錄只放 .NET 才需要的東西；不分語言的 script 和 hook 在 [../../common](../../common)，
由環境變數 `COMMON`（預設 `../../common`）取用。兩者合起來，就是一個把原則（[../../docs/principles.md](../../docs/principles.md)）
全部實作出來的最小 .NET 專案。

先依[根目錄的採用說明](../../README.zh-TW.md#新-repo-採用完整範例)展平並初始化獨立 repo，
再用 `dotnet restore App.slnx` 安裝 hooks，並執行 `COMMON=. dotnet run build.cs -- verify`。

沒有 `tools`、`hooks` 這兩個 task：SDK 由 `global.json` 鎖定（版本不符時 `dotnet` 自己拒絕，不用另外檢查），
工具（Husky.Net）是 `.config/dotnet-tools.json` 裡的 dotnet local tool，hook 由 Husky.Net 在 restore 之後安裝。

## hook 怎麼自動安裝

`Directory.Solution.targets` 是 Husky.Net 文件裡的 attach target：`dotnet restore` 之後執行
`dotnet tool restore` 和 `dotnet husky install`，用 `.husky/_/install.stamp` 做 incremental，
`.config/dotnet-tools.json` 沒變就不再跑。放在 solution 層級，是因為 `dotnet restore App.slnx` 不會對各個專案
執行 `Restore` target，放在 csproj 或 `Directory.Build.targets` 都不會觸發，solution 層級則剛好每次 restore 一次。
這個專案都是單一 target framework，所以不需要 `IsCrossTargetingBuild` 的判斷。

`.husky/pre-commit`、`.husky/pre-push` 只是轉呼叫 [../../common/.githooks](../../common/.githooks)
裡的同名 script（`COMMON=.`）：它們已經讀 `.verify-runner`、印出怎麼跳過，只留這一份，
不另外在 `.husky/` 重寫一次 `dotnet run build.cs -- verify-precommit`，也不用 Husky.Net 的 `task-runner.json`
（它的 `${staged}` 之類的功能這裡用不到）。

兩個關閉的條件：

- `HUSKY=0`：CI 設這個，pipeline 不需要 hook。
- 目錄下沒有 `.git`：`husky install` 會改整個 repo 的 `core.hooksPath`，而這個範例是 harness repo 的子目錄，
  在裡面 build 不該動 harness 的 git 設定。只有範例自己就是 git root（複製出去的專案）才會自動安裝。

## 為什麼用 build.cs

入口是 `build.cs`，一個 .NET 10 的 file-based app（`dotnet run build.cs -- <task>`，不需要額外套件）：

- .NET 開發者看得懂的 C#，不用另外學 make 的語法。
- Windows 沒有 make，`dotnet` 則是本來就有。
- task 名稱和其他語言一致（[../../docs/principles.md](../../docs/principles.md) 第 2 節），agent 換語言不用換指令。
- 規則本身都在 MSBuild 裡（`Directory.Build.props`、analyzer、lockfile），`build.cs` 只負責串接，不重複規則。
- 共用的 gate（時間預算、文件、檔案大小、`AGENTS.md`）是 sh，所以 Windows 要有 Git Bash。
  hook 和 `verify` 靠 `.verify-runner`（一行 `dotnet run build.cs --`）找到入口。

`Directory.Build.props` 也會套用到 `build.cs`：`Console` 受 `BannedSymbols.txt` 限制，所以檔頭有附原因的
`#pragma warning disable RS0030`（入口 process 擁有真正的 console，和 `Program.cs` 一樣）；
lockfile 設定則用 `#:property RestorePackagesWithLockFile=false` 關掉，因為 file-based app 沒有專案目錄可放
`packages.lock.json`，而它也沒有套件要鎖。`build.cs` 算原始碼，`verify-size` 會數它的行數。

## 在自己的專案裡照著做

1. 把 `common/` 的檔案和這個目錄的檔案都放到專案根目錄，`COMMON` 在真正的專案裡是 `.`（設環境變數 `COMMON=.`，或改 `build.cs` 的預設值）。
2. 把 `App` 改成自己的名字（`App.slnx`、兩個 csproj、`namespace`、`build.cs` 的 `Solution`）。
3. 刪掉 `Greeting.cs`、`Cli.cs` 和對應的測試，換成你自己的程式碼。
4. 用 [../../templates/AGENTS.md](../../templates/AGENTS.md) 開 `AGENTS.md`。這個目錄的 `AGENTS.md` 可以當成填好的參考。
5. 改了 `PackageReference` 之後跑 `dotnet restore --force-evaluate`，更新每個專案的 `packages.lock.json`。
6. `git init`（還沒有 repo 的話）、`dotnet restore App.slnx`（hook 在這一步裝好）、`COMMON=. dotnet run build.cs -- verify`。

## 裡面有什麼（都是 .NET 專用）

| 檔案 | 作用 |
| --- | --- |
| `build.cs` | task 名稱跟 principles.md 第 2 節一致；測試透過 VSTest TRX 回報每個案例的原始時間，`verify-slowest` 依這些紀錄排序；`verify-size` 只算非測試的 `.cs` 檔 |
| `Directory.Build.props` | 全部專案共用：`TreatWarningsAsErrors`、`AnalysisLevel` latest-recommended、`EnforceCodeStyleInBuild`、lockfile、BannedApiAnalyzers |
| `BannedSymbols.txt` | 擋 `Console`、`new HttpClient()`、`Random`、`Thread.Sleep`、`Task.Wait`、`Task<T>.Result`，每一條都寫了該用什麼 |
| `global.json` | 鎖 SDK 10.0.401，`rollForward` 只允許 `latestPatch` |
| `.config/dotnet-tools.json` | 鎖 Husky.Net 0.9.1（dotnet local tool） |
| `Directory.Solution.targets` | restore 之後自動安裝 hook（上面的說明） |
| `.husky/` | `pre-commit`、`pre-push`，轉呼叫 `common/.githooks` |
| `scripts/verify-suppressions.sh` | 停用規則要指定規則代號並附原因（原則第 5 條） |
| `packages.lock.json` | 每個專案一份，套件版本固定，`dotnet restore --locked-mode` 驗 content hash |
| `.verify-runner` | 一行 `dotnet run build.cs --`，告訴 hook 和 `verify-budget.sh` 用哪個入口 |
| `.gitlab-ci.yml` | 設 `HUSKY=0`，跑 `dotnet run build.cs -- verify`（`verify-deps` 做 locked restore）；CI 的整體預算放寬到 300 秒 |
| `.gitignore` | 目錄不加結尾斜線，`.tools` 才擋得到 symlink；`husky install` 產生的範例 `task-runner.json` 也在這裡擋掉 |

lint 在 build 時才跑，因為 `EnforceCodeStyleInBuild` 需要編譯器；所以 pre-commit 只檢查空白格式
（`dotnet format whitespace`），不要把 `dotnet format style` 放進去。

`Cli.Run(args, output, error)` 透過注入的 `TextWriter` 輸出，`Program.cs` 只接線，
所以整合測試不需要啟動 process。`Program.cs` 是唯一碰真正標準串流的地方，
用附原因的 `#pragma` 通過 `BannedSymbols.txt`。

## 測試的平行與順序

`verify` 對每筆實際執行的測試套用 5 秒預算，包括每筆 Theory 參數。若測試沒有
產生可用的 TRX 計時，檢查會失敗並說明原因。從 harness 根目錄執行
`sh tests/verify-dotnet-timing.sh /path/to/scratch` 可用一次性專案重跑計時回歸驗證。

xUnit 預設讓不同的 test collection 平行執行（每個 test class 自成一個 collection，
class 內的測試依序跑），所以測試之間不能共用 static 狀態。

這裡沒有 Go 的 `TEST_COUNT` 加 shuffle：xUnit v2 沒有內建打亂順序的機制，
自己寫一個等於發明一個假的保證，所以不放。順序無關靠平行執行和不共用狀態的慣例維持。

## 用 digest 釘住 SDK image

CI 的 image 用 manifest list 的 digest 釘住，同時 `global.json` 釘同一個版本。
digest 要查實際解析出來的，不要憑記憶寫：

```
curl -sI -H 'Accept: application/vnd.docker.distribution.manifest.list.v2+json' \
  https://mcr.microsoft.com/v2/dotnet/sdk/manifests/10.0.401 | grep -i docker-content-digest
```

Accept header 一定要是 manifest list（或同時帶 OCI index）。只帶 OCI index 時，
mcr.microsoft.com 會回舊格式的單一 manifest，拿到的 digest 不是 multi-arch 的那一個。
升級 SDK 時，`global.json`、`.gitlab-ci.yml` 的 tag 和 digest 一起改。
