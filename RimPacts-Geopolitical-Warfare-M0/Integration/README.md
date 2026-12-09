# Integration package / 集成包

## English
The Mod bootstrap exposes a persisted settings page and an opt-in checkbox (OFF by default). When enabled, GWP locates the loaded RimPacts assembly by its component type, resolves the required strategic entry points by method name, validates the bridge API members and installs Harmony hooks.

There is no RimPacts/RimWorld file SHA-256 allowlist, no metadata-token allowlist and no pre-recorded method IL hash gate. Each transpiler still validates the live IL pattern, local-variable types, call sites and exception-region boundaries it is about to modify. This prevents blind patching of an incompatible method without rejecting a compatible rebuild merely because its binary hash changed.

If installation throws, GWP removes all GWP-owned Harmony patches and logs the actual compatibility error. Disabling the setting unpatches GWP hooks.

CI stages the integration, native adapter and core assemblies into `Mod/Assemblies` and uploads a ZIP artifact. This remains a disposable-save test package, not a release.

## 中文
Mod 启动入口提供可保存的设置页面和一个默认关闭的手动启用开关。启用后，GWP 会通过主世界组件类型定位已加载的 RimPacts 程序集，按方法名称解析所需的战略军事入口，检查桥接 API 成员，然后安装 Harmony 钩子。

现在不再使用 RimPacts／RimWorld 文件 SHA-256 白名单、不再使用 Metadata Token 白名单，也不再使用预先记录的目标方法 IL 哈希门槛。每个 Transpiler 仍会检查自己即将修改的实时 IL 指令结构、局部变量类型、调用位置和异常区域边界。这样既避免盲目修改不兼容的方法，也不会仅仅因为重新编译后 DLL 哈希变化就拒绝兼容版本。

如果安装过程中发生异常，GWP 会撤销所有由 GWP 自己安装的 Harmony 补丁，并记录实际兼容性错误。关闭设置后也会卸载 GWP 钩子。

CI 会将集成程序集、原生寻路适配器和核心程序集放入 `Mod/Assemblies` 并生成 ZIP。当前仍是测试包，不是正式发布版。
