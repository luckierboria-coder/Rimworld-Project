undefined

## M5.3 — Manual right-click work dispatch (2026-12-15)

- Added a narrowly scoped postfix to the vanilla humanlike right-click order builder. It checks only the clicked cell for an RX97 horse/yak cart and enumerates that cart's existing pending hitch requests.
- Each valid pending hitch request receives a bilingual menu entry naming its exact side/animal. The entry is shown only for the currently supplied player-controlled, spawned, undrafted colonist and only when the existing worker/path/reservation checks pass.
- Clicking revalidates the same request object and generation ID, creates the existing hitch JobDef, and issues it to that exact colonist with TryTakeOrderedJob. This bypasses Handling priority but does not bypass physical eligibility, pathing, reservations, rope ownership or the shared JobDriver.
- Automatic WorkGiver dispatch remains enabled. Both paths use the same request token and reservation model; no new tick, global scan, persistent state or parallel job implementation is introduced.
- Added T12 manual-dispatch runtime acceptance. CI compilation is required before considering the code compile-verified; no in-game acceptance is claimed until T12 is executed.
