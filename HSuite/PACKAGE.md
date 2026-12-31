# H Suite developer libraries

These are Windows-only .NET 10 developer libraries, not installers or standalone end-user applications.

- `hamerstandr.HSuite.Core`: local current-user command bus and completed-download manifest contracts.
- `hamerstandr.HSuite.UI`: WPF appearance and companion status publishing; depends on Core.

Use the matching 1.2.20 package versions for the suite components. For a WPF project targeting net10.0-windows, add `dotnet add package hamerstandr.HSuite.UI --version 1.2.20` after the tagged packages are published to the authorized GitHub registry. H.Core is a transitive dependency in the same version. H.UI consumers must enable WPF. Integration with an installed H Suite remains subject to its same-account connection opt-in; importing the package does not start a service, install an application or change settings.

Source: https://github.com/hamerstandr/H-Suite

The repository has no declared general redistribution license. Packaging does not grant additional rights. Use only with the rights holder's permission. Registry access and visibility are managed by the repository/package owner.

### Shared typography and controls
H.UI bundles the original Vazirmatn v33.003 static Regular, Medium, SemiBold and Bold faces under SIL Open Font License 1.1, with the full source license in `H.UI/Fonts/OFL.txt`, also included as `licenses/Vazirmatn-OFL.txt` in the UI NuGet archive. Upstream: https://github.com/rastikerdar/vazirmatn/tree/v33.003/fonts/ttf . No system-wide font installation or network font request is needed. Existing icon, emoji and monospaced fonts remain unchanged. Shared rounded tab headers and horizontal/vertical scrollbars preserve native WPF selection, track, keyboard and high contrast behavior; Android uses its packaged Vazirmatn resource, with widget font choices preserved.

The release workflow packs both libraries, checks the exact archive manifest and license hash, then restores/builds/runs a fresh package-only consumer from a local feed. It verifies the shared palette, WPF glyph fallback and Core contract. Registry publication is separate from any Windows installer; a source-only preview is not a signed application release.
