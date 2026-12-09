# RimPacts Geopolitical Warfare M0 / RimPacts 地缘战争 M0

## English
Experimental distance/route-eligibility integration for RimPacts. The in-game integration checkbox defaults OFF. Enable only in a disposable test save after backing up your save.

### Compatibility model
GWP does **not** require an exact RimPacts or RimWorld SHA-256 fingerprint. It resolves required RimPacts entry points by type and method name. Before installation, the bridge checks required RimPacts API members; each Harmony transpiler checks the live IL anchors, locals, resource-charge points and branch/exception-region boundaries it modifies. If a required method is missing, ambiguous, or structurally incompatible, installation is rolled back and the error is logged. This is a compatibility check, not an assembly security/allowlist gate.

### Build
Run GitHub Actions on `rimpacts-gwp-m0-dev`. CI builds the core and integration and packages the local Mod folder.

### Test status
CI compilation and policy tests are not equivalent to live game validation. Harmony runtime behavior, save compatibility, TPS overhead, world-war regression and external mod interactions still require disposable-save testing.

See [RUNTIME_SMOKE_TEST.md](RUNTIME_SMOKE_TEST.md) and [AUDIT_LOGGING.md](AUDIT_LOGGING.md).

## 中文
这是 RimPacts 的实验性距离／路线准入补丁。游戏内集成开关默认关闭。请先备份存档，只在测试存档副本中启用。

### 兼容性机制
GWP **不再要求 RimPacts 或 RimWorld 的 SHA-256 指纹必须与某个白名单完全一致**。程序会按类型和方法名称动态查找所需的 RimPacts 入口。安装前，桥接层会检查必要的 RimPacts API 成员；每个 Harmony Transpiler 会检查自己即将修改的实时 IL 指令锚点、局部变量、资源扣除位置以及分支／异常区域边界。如果必要方法缺失、存在歧义或 IL 结构不兼容，安装会回滚并记录具体错误。这是补丁兼容性检查，不是程序集安全审查或哈希白名单。

### 编译
在 `rimpacts-gwp-m0-dev` 分支运行 GitHub Actions。CI 会编译核心逻辑与集成程序集，并打包本地 Mod 文件夹。

### 测试状态
CI 编译和规则单元测试不等于真实游戏验证。Harmony 运行时行为、存档兼容性、TPS 开销、世界大战回归及外部 Mod 交互仍需通过独立测试存档验证。
