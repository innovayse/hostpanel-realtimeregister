# Changelog

All notable changes to this plugin are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the plugin follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.1] - 2026-12-04

### Added

- The listing icon: the official Realtime Register logo from the vendor's website, shipped as `assets/icon.svg` and named
  by `icon` in `plugin.json`, so the marketplace and the admin show it instead of the colour block.

## [1.0.0]

### Changed

- `Hostpanel.Sdk` pin raised from 3.11.0 to 3.19.0 and `minHostVersion` from 0.10.0 to 0.12.0, the first host release
  that ships the structured contact phone (`RegistrarContact.PhoneNumber`, `RegistrarPhone`).
- A contact's phone is formatted from the parts the host sends (`RegistrarContact.PhoneNumber`, `Hostpanel.Sdk`
  3.19.0, host 0.12.0), so a number the user typed without the dot after the country calling code is accepted. A host that
  sends no parts gets the earlier behaviour: the text must already be `+CC.NNNN`, otherwise the contact is refused.

### Added

- The Realtime Register registrar plugin on `Hostpanel.Sdk` 3.11.0 (`IRegistrarOperationsPlugin`, capability
  `registrarOperations`): availability with premium prices, registration, transfer in with its check and cancel,
  renewal with the documented `expiryDate` guard, nameservers, the registrar lock, the authorization code, auto
  renewal, WHOIS privacy, the contacts and the DNS records of a zone hosted at Realtime Register, and the connection
  test.
- Settings: the customer handle, the API key as an encrypted secret, and the switch to the OT&E test environment.
- Not offered, because the API does not document them: the WHOIS lookup, e-mail forwarding, the DNS management switch
  and the TLD price list.
