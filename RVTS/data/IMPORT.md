Use Python 3.14+ (older Python requires libzstd for the supplied vanilla archive). Install Pillow, then run from repository root:

`python RVTS/scripts/extract_seeds.py --vanilla /path/to/Assets.zip --mo '/path/to/MO resource.zip' --output RVTS/.runtime/candidates`

Extracts seven hash-verified candidate PNGs from the supplied archives. It does not add them to the approved gallery. Inspect each candidate and associated Def; register the selected PNG groups via upstream add_reference_group. Store the private library outside the public Git tree or in ignored RVTS/private-library. For MO use custom + source label and distinctive tags; restrict actual style selection to reviewed candidates. Preserve source image hashes in evidence. Do not publish the resulting images or original archives.

The seven source hashes were verified and the original images visually examined on 2026-12-14. See ../knowledge/reference-observations.md. The private catalog is not yet hosted on GitHub. Before adding groups, verify current source rights and inspect the applicable Def if using an anchor/template or material shader. The upstream catalog permits custom style families; MO must be tagged MO, never use unrelated anime references.
