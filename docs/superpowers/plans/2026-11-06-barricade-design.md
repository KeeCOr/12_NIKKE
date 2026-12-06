# Barricades to match industrial road

User requested visual coherence for barricades. References: stage_1_oblique road, obsolete high-glow tech barricade, existing concrete/broken props and current actual Game renders. Adopt weathered concrete, dull steel, restrained ochre hazard bands and low silhouettes; avoid large blue displays and mismatched damage assets.

- [x] Generate one transparent aligned three-state industrial barricade sheet and import native Sprite rects with shared width/bottom pivots.
- [x] Apply same family to the 3 defensive barricades and 3 road obstacles, preserving widths by depth, logical roots/health/path/attack rules and existing contact shadows.
- [x] Verify actual damage-driven sprite transitions and floor alignment, full regression tests and 3-resolution rendering; review and build1.7.7 to the established sole delivery path.

Verified: EditMode73/73, PlayMode20/20; damage-state and 3-resolution actual renders; independent review no actionable issues; v1.7.7 delivered and initialized. Self-check4/5: objective tests/render/build passed, subjective art fit remains user judgment. Apply after MapViewPass when deliberately regenerating scene art.
