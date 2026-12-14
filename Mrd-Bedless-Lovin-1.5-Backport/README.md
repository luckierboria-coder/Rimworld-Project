# Mrd Bedless Lovin — RimWorld 1.5 回移植

Mrd Bedless Lovin 的 RimWorld 1.5 回移植。

## 状态
- 已对用户 RimWorld 1.5 安装成功编译。
- 保留原 package ID 和 Def 名以兼容存档。
- 英文及简中本地化。
- 含私密互动 JoyGiver/JobDriver、GotSomeLovin 记忆及 Biotech 怀孕兼容路径。

## 恢复资产
克隆/下载后运行一次 `Restore_Assets.bat`，将 `BinaryBase64/spt.png.b64` 解码至 `1.5/Textures/spt.png`。About 预览图可选，不影响玩法。

## 构建
Windows 运行 `Build_RimWorld_1.5.bat`，引用本地游戏 RimWorld 1.5 程序集并输出 `1.5/Assemblies/LovinAnywhere.dll`。已测试构建用 C# 5（/langversion:5），兼容 Windows 附带的 .NET Framework csc.exe。

## 运行测试清单
1. 游戏进入主菜单，无 LovinAnywhere 红字。
2. Romantic meeting point / 浪漫幽会点出现在 Misc。
3. 已有恋人的 Pawn 能取得私密互动娱乐任务。
4. 两 Pawn 到达幽会点并完成互动。
5. 双方获得 GotSomeLovin。
6. 启用 Biotech 时怀孕逻辑无红字。
7. 互动后存读档一次，复查日志。

## 备注
已连接 GitHub 写入器提交 UTF-8 文本，故贴图存 Base64 并用 BAT 恢复。DLL 有意使用 Build_RimWorld_1.5.bat 在本地对安装的 1.5 程序集重建。

---

# Mrd Bedless Lovin — RimWorld 1.5 Backport

RimWorld 1.5 backport of **Mrd Bedless Lovin**.

## Status
- Compiles successfully against the user's RimWorld 1.5 installation.
- Keeps the original package ID and Def names for save compatibility.
- English + Simplified Chinese localization included.
- Includes the private interaction JoyGiver/JobDriver, GotSomeLovin memory, and Biotech pregnancy compatibility path.

## Restore asset
Run `Restore_Assets.bat` once after cloning/downloading the repository. It decodes the included `BinaryBase64/spt.png.b64` back to:

`1.5/Textures/spt.png`

The About preview image is optional and is not required for gameplay.

## Build
Run `Build_RimWorld_1.5.bat` on Windows. It references the RimWorld 1.5 assemblies from the local game installation and outputs:

`1.5/Assemblies/LovinAnywhere.dll`

The tested build uses C# 5 (`/langversion:5`) for compatibility with the .NET Framework `csc.exe` bundled with Windows.

## Runtime test checklist
1. Game reaches the main menu without LovinAnywhere red errors.
2. `Romantic meeting point / 浪漫幽会点` appears under Misc.
3. A pawn with an existing lover can receive the private interaction joy job.
4. Both pawns reach the meeting point and complete the interaction.
5. Both receive `GotSomeLovin`.
6. With Biotech active, pregnancy logic produces no red errors.
7. Save/load once after an interaction and re-check the log.

## Notes
The connected GitHub writer commits UTF-8 text files, so the texture is stored as Base64 and restored by the included BAT. The compiled DLL is intentionally rebuilt locally against the installed RimWorld 1.5 assemblies using `Build_RimWorld_1.5.bat`.
