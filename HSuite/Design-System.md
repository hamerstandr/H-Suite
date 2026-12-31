# H Suite visual system
One product, several applications. Keep the existing engines, data, pairing, and permissions; presentation never changes security semantics.

## Visual language
- Shared window backgrounds: deep navy #12243B, elevated #20304C and teal #32CFC2; alternate violet theme #C195FF; foreground #F3FAFF, muted #C7DAEA. Apply semantic state hues consistently; success remains green, warning amber, danger coral.
- Glass-like surfaces: translucent layered cards with a restrained rim and 12–18 dip radius. Do not rely on blur or color alone. Use system high-contrast fallback; respect user keyboard navigation.
- One crisp glyph per action with a visible localized label whenever space allows. Ensure keyboard focus, tooltip/accessible name, and adequate target size. Eight-point spacing, no duplicate primary actions, compact widths with wrapping, no clipped text.
- Shared H Suite product identity: original app icons at 16/24/32/48/64/128/256 where available, same icon on the application binary, corresponding window and launcher. Taskbar controls represent actual actionable state, not decorative overlays.
- Persian RTL is default; numbers, media times, URLs and IP addresses retain logical LTR. Preserve alternate language options. Desktop and mobile show the same core actions, but mobile uses vertically stacked cards and simple progressive disclosure.
- Installer art: original geometric H monogram matching the teal/navy family, no external artwork; native wizard controls and dependency checks remain unchanged. Two BMP assets are used only by the installer.

## Native tab controls
Use the shared H.UI `SuiteTabControlStyle` and `SuiteTabItemStyle`, not a duplicate application-local template. The header rail and content surface are distinct; the selected tab has a glass sheen, a light indicator, and contrasting text. Pointer hover and keyboard focus are independent states. The native WPF TabPanel supports all four tab placements (left/right follow WPF’s mirrored flow direction in RTL), wraps compact top/bottom headers, and preserves keyboard selection. Header icons and text should bind to the containing TabItem's Foreground rather than hardcoded colors. Application-specific palette and selected content remain local. Observable native high-contrast system brushes take precedence over the decorative sheen. Dark-only applications retain their existing window theme; both shared palettes must pass contrast QA.
 
## Acceptance
For each application, verify minimum and normal sizes, readable text and buttons, visible focus, taskbar/window icons where applicable, no accidental changes to existing app state, and preserved functional paths. Record actual desktop/device results separately from unit tests and synthetic layouts. Public installer signatures and physical device checks must never be implied by local QA.
