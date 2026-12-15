undefined

## M5.3 — Manual right-click work dispatch (2026-12-15)

- Implemented ManualDraftOrderHooks on the vanilla FloatMenuMakerMap.AddHumanlikeOrders entry point. The postfix inspects only the clicked cell and only adds orders for a spawned player-controlled colonist targeting a stopped player RX97 draft cart.
- Adds one option per valid pending hitch request, preserving exact left/right role and animal identity. Clicking revalidates the same request token and dispatches the existing MVRDA_HitchDraftAnimal job to the selected colonist via TryTakeOrderedJob; Handling priority is bypassed, but shared work validation, reservations and physical JobDriver behavior remain mandatory.
- Added English and Simplified Chinese labels and T12 acceptance coverage. Automatic WorkGiver remains unchanged and shares the same request index/token system.
- Status at implementation: source/configuration committed to the feature branch; CI and actual in-game behavior must be checked separately. No gameplay pass is claimed.
