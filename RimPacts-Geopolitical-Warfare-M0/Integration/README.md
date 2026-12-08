# Integration package

The Mod bootstrap is now wired. It exposes a persisted settings page and an opt-in checkbox (OFF by default). When enabled, startup locates the loaded RimPacts assembly by its component type, verifies both exact binary hashes and all audited method IL fingerprints, then installs the Harmony hooks. Any install exception removes all GWP-owned patches and logs a fail-closed error. Disabling the setting unpatches GWP hooks.

CI stages the integration, native adapter and core assemblies into Mod/Assemblies and uploads a ZIP artifact. This is a disposable-save test package, not a release. It still requires actual game startup and runtime verification before the checkbox should be enabled in a normal save.
