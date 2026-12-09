# Native path adapter prototype — not a mod

Actual 1.7.9790 metadata/IL: WorldPathing.FloodPathsWithCost is public, takes a list of PlanetTile starts, an integer edge callback, impassability predicate and a float termination callback. The latter returns true to stop. FindPath reads WorldPathGrid's cached layer movement difficulty, multiplies by ticks per move (3300 with no caravan), applies the road multiplier separately and truncates to integer. The adapter reuses this cost and the game's own flood search; it scales native ticks by four to represent the 1.5 and 2.25 multipliers exactly. It uses a per-admission cache only and never keeps diplomatic state across events. Exact comparisons are within the callback's float integer precision range; limits above that range explicitly fail rather than silently changing policy. The permissible UI range and arbitrary fractional settings still need verification.

Revised per user: use native passability on all tiles, including ocean; do not invent an ocean cost or enable impassable sea travel. A natively passable ocean tile still receives the 1.5 multiplier. NPC bilateral treaty coverage, occupation ownership, native Strategy Mode restrictions, direct puppet orders, special/fallback offense paths and already scheduled offensives require further audit. Do not distribute as an installable mod.

Compile against the user's exact game DLLs (renamed to original assembly filenames, stored only on a private/local machine): dotnet build Native/RimPacts.GWP.Native.csproj -c Release -p:GameRefs=/path/to/refs

CI smoke build against a separately published 1.7.5028 RimRef package only checks source compatibility with that reference build; it is not a 1.7.9790 validation. Never distribute the reference assemblies or the user-supplied binaries.


## 中文说明 / Chinese summary
该目录记录 GWP 原生寻路适配器的技术依据。GWP 复用 RimWorld 自己的移动难度、道路倍率、可通行性和 FloodPathsWithCost 搜索，不另造路径引擎。原版不可通行地块始终不可通行；允许通行的海洋地块再按配置倍率计费。此文档中的历史版本号和参考程序集信息仅用于说明编译依据，不构成运行时哈希白名单。
