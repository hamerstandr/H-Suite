# H Suite developer libraries

These are Windows-only .NET 10 developer libraries, not installers or standalone end-user applications.

- `hamerstandr.HSuite.Core`: local current-user command bus and completed-download manifest contracts.
- `hamerstandr.HSuite.UI`: WPF appearance and companion status publishing; depends on Core.

Use matching package versions for the suite components. H.UI consumers must enable WPF. Integration with an installed H Suite remains subject to its same-account connection opt-in; importing the package does not start a service, install an application or change settings.

Source: https://github.com/hamerstandr/H-Suite

The repository has no declared general redistribution license. Packaging does not grant additional rights. Use only with the rights holder's permission. Registry access and visibility are managed by the repository/package owner.
