# RimPacts GWP M0 — disposable-save runtime smoke test

This is a development test package, not a release. Do not enable the integration in the primary save.

## Before starting
1. Back up the entire RimWorld save and the current mod list/load order.
2. Install the CI artifact ZIP as a local mod folder (the ZIP contains `About` and `Assemblies`).
3. Enable Harmony, RimPacts, then RimPacts GWP M0.
4. Start the game with GWP integration disabled first. Confirm the main menu and settings page load.
5. In the mod settings, enable **Enable experimental RimPacts distance restrictions**. Enable **Log rejected route details** for this test only.
6. Load a disposable copy of a world save.

## Startup pass criteria
- Player.log contains `Distance eligibility hooks installed` and `Patched methods: 35`.
- There is no `Integration failed closed`, `Transpiler returned an invalid`, `InvalidProgramException`, or Harmony patch exception.
- If either audited assembly hash differs, GWP must refuse installation. Do not bypass the fingerprint guard.

## Route-policy cases
Test with controlled factions/settlements and record the attacker, target, native path cost, and result:
1. Own territory and unowned tiles use native movement cost.
2. A passable ocean tile uses native movement cost ×1.5; a natively impassable ocean remains impassable.
3. Friendly ally-of-attacker territory uses ×1.0.
4. A target ally's territory blocks transit unless RimPacts regards the tile owner as an attacker-declared war enemy (war declaration remains RimPacts-owned).
5. A friendly treaty without alliance uses ×1.5.
6. A neutral/no-friendly-treaty third-party tile uses the active war cap (60 normal / 120 world war), not a free route.
7. A route at exactly 60 (or 120 during world war) is allowed; a route above the cap is rejected.
8. If the cheapest route to B2 passes through an enemy settlement B1, B2 is rejected unless a non-B1 route has exactly the same minimum cost.

## Military-entry cases
Exercise ordinary offensive selection, world-war offensive and auto-retake, puppet order, world-war assault quest and map raid, and every special direct-order route listed in ATTACK_ENTRYPOINT_COVERAGE.md. For player-paid orders, confirm a rejected route consumes neither silver nor royal favor. For punitive actions, confirm no power is deducted if no legal target exists.

## Persistence and rollback
- Save, exit, reload; verify the configured limit and enable flag persist.
- Disable the integration in settings; restart and confirm GWP-owned hooks are removed.
- Repeat one legal and one illegal attack after reload.
- Monitor the log for errors and compare TPS before/after a period of faction simulation.

## Report back
Send the complete Player.log from this disposable run, the tested save's mod list/load order, and the case-by-case results. Do not send your primary save unless explicitly requested.
