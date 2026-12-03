# The plugin

> **Required:** every member documented, every block braced, every change tested.
> [documentation.md](documentation.md) · [code-style.md](code-style.md) · [testing.md](testing.md)

This repository holds one Hostpanel registrar plugin for Realtime Register, published by Innovayse. The plugin contract
is the `Hostpanel.Sdk` NuGet package, pinned to one released version in `Directory.Packages.props`. Move the pin
deliberately, with a `CHANGELOG.md` entry.

## Layout

```
src/Innovayse.Hostpanel.Plugins.RealtimeRegister/
  plugin.json                  the manifest the host reads
  Domain/                      pure rules and value types, with no HTTP: names, the connection, contacts and their
                               handles, periods, money, status words, DNS records, the operation names
    Enums/                     the enums, with explicit values
  Application/                 the entry point (RealtimeRegisterRegistrarPlugin) and the operations it hands work to
    Interfaces/                ports: the calls the plugin makes to Realtime Register, as IRealtimeRegisterApi
  Infrastructure/              everything that touches the outside world
    Configuration/             paths and query keys
    Mapping/                   wire shapes to Domain types and back, and an error answer to a failure
    Wire/                      Realtime Register's JSON shapes (*Wire), which never leave Infrastructure
tests/Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests/   mirrors src/, plus Architecture/ and Support/
```

Dependencies point inward only: Infrastructure may use Application and Domain, Application may use Domain, Domain uses
nothing of ours. The entry point is the one Application class allowed to build the Infrastructure client, because the
host creates the plugin and the plugin has to compose itself. `Architecture/LayerDependencyTests` enforces this.

## The manifest (`plugin.json`)

- `id` is the plugin id: lower case, digits and single hyphens, never changed after release.
- `author` is `Innovayse`. `type` is `Registrar`. `capabilities` lists `registrarOperations` and nothing else. The
  Realtime Register API documents no WHOIS lookup, no e-mail forwarding service and no DNS hosting switch, so
  `IRegistrarWhoisPlugin`, `IRegistrarEmailForwardingPlugin` and `IRegistrarDnsManagementPlugin` are not implemented and
  the plugin never answers an operation it cannot do.
- `entryPoint` is the full name of the plugin class and must be updated if the class moves.
- `version` equals `<Version>` in the project file and the release tag, without the `v`.
- `settings` hold the customer handle, the API key (a secret) and the test mode switch; the host maps them to the
  `RegistrarConnection` it hands over, and the plugin reads nothing else.

## What a plugin may and may not do

- **Never carry the host's assemblies.** The SDK is referenced with `ExcludeAssets="runtime"`: the host already
  loads it.
- **Reach Realtime Register only through `IPanelTransport`.** The plugin never creates its own `HttpClient`.
- **Production and the OT&E test environment never mix.** `RealtimeRegisterConnection.TryCreate` is the one place that
  picks the address; a connection whose test mode and address disagree is refused and nothing is sent.
- **Never log or report a key, an authorization code, a contact or a registrar response body.**
- **Refusals, missing domains and unsupported operations are outcomes**, never exceptions. Throw only when the result is
  unknown (429, 5xx, a deadline, an answer that is not Realtime Register's), so the host retries.
- **Every change reads the registrar first**, so a repeat is answered `AlreadyApplied`. The API has no idempotency key,
  so a registration and a transfer look the domain up before they order, and a renewal sends the expiry it read, which
  the API documents as the guard against a repeated renewal.
- **No external product names, internal system names or real account data** in code, comments, fixtures or
  documentation.

## Signing and release

An uploaded package carries a detached Ed25519 signature, `plugin.sig`, at its root, made by the release workflow in the
protected `release` environment. The private key never enters this repository.

1. Bump `<Version>` in the project file, `version` in `plugin.json`, and add a `CHANGELOG.md` section headed
   `## [X.Y.Z]` with at least 10 characters of notes.
2. Merge to `main`; `ci.yml` must be green.
3. Push the tag `vX.Y.Z`. `release.yml` verifies the versions, builds and tests, then stops at the `release`
   environment, signs the package and uploads it to the plugin marketplace.
