# Hostpanel Realtime Register plugin

[Hostpanel](https://github.com/innovayse/hostpanel) |
[Documentation](https://hostpanel.innovayse.com/docs/)

A domain registrar plugin for [Hostpanel](https://github.com/innovayse/hostpanel) that sells and manages domains through
the Realtime Register REST API v2. It is owned and published by Innovayse. It is an external plugin: a separate .NET
class library that references only the published `Hostpanel.Sdk` package and implements `IRegistrarOperationsPlugin`.
It is not part of the host.

- Plugin id: `realtimeregister`, type `Registrar`, capability `registrarOperations`, manifest version 2. It needs a host
  from 0.12.0, the first one that ships the SDK this plugin is built on.
- SDK: `Hostpanel.Sdk` **3.19.0** from nuget.org, pinned in `Directory.Packages.props`.
- Target: `net8.0`.
- License: proprietary, all rights reserved by Innovayse (see `LICENSE`).

> **Test status.** The plugin has **not** been tested against the Realtime Register OT&E test environment yet. All tests
> run against an in-process fake written from the official API documentation
> (<https://dm.realtimeregister.com/docs/api>) and the official PHP SDK. Run the checks under
> "Assumptions to verify in OT&E" before the first release, and update this note when they pass.

## Operator guide

### Settings

The host builds the `RegistrarConnection` of every call from the saved settings, by the `connectionRole` each setting
declares in `plugin.json`:

| Setting | Role | What to enter |
|---|---|---|
| `customer_handle` | `accountName` | The handle of the Realtime Register customer account the domains and contacts are kept under (3 to 40 letters, digits or `- _ @ .`). It is part of every customer path and of every order. |
| `api_key` | `apiKey` | An API key made on the profile page of the Realtime Register portal. A `secret` setting: the host stores it encrypted, it is never shown again, never logged and never put in an error message or a result. It is sent only in the `Authorization: ApiKey <key>` header to the host of the selected environment. |
| `test_mode` | `testMode` | On: every call goes to the OT&E test environment `https://api.yoursrs-ote.com/`, where nothing is registered for real; the production API is never called. Off: every call goes to `https://api.yoursrs.com/`; the OT&E API is never called. Use a key of the matching environment. |

The Integrations page runs the connection test (a read of the customer's credit, which changes nothing) with the saved
settings and says whether the key works for the customer, and whether the test environment is in use.

### What the plugin does

One plugin instance serves one customer. The reference of a domain is its name in lower case, the same on the first
call and on every repeat. Every period is sent in months (years times 12).

| Operation | Calls | Notes |
|---|---|---|
| Check availability | `GET /v2/domains/{domain}/check?renewPrice=true` | An available premium name carries its create and renewal prices, converted exactly from cents. `UnsupportedTld` is refused as `TldNotSupported`. |
| Register | `GET /v2/domains/{domain}`, `POST /v2/customers/{customer}/contacts/{handle}`, `POST /v2/domains/{domain}` | See "Contacts" and "Idempotency". `201 Created` is a finished order; `202 Accepted` is an order the host polls. |
| Transfer in | `GET /v2/domains/{domain}`, `GET /v2/domains/{domain}/transfer`, contacts, `POST /v2/domains/{domain}/transfer` | A transfer under way or done is `AlreadyApplied`. `AuthCodeInvalidError` is `EppCodeInvalid`. The code is at most 64 characters. |
| Renew | `GET /v2/domains/{domain}`, `POST /v2/domains/{domain}/renew` | The body carries `expiryDate`, the expiry the plugin just read, which the API documents as the guard against a repeated renewal. |
| Check an order | `GET /v2/domains/{domain}`, then `GET /v2/domains/{domain}/transfer` | A domain whose status is `PENDING_TRANSFER` or `PENDING_VALIDATION` keeps polling; a transfer that was `cancelled`, `rejected` or `failed` is refused as `TransferNotAllowed`. |
| Cancel a transfer | `GET /v2/domains/{domain}/transfer`, `DELETE /v2/processes/{processId}` | A transfer that already ended is `AlreadyApplied`; one that completed, or that the API will not cancel, is `TransferNotAllowed`. |
| Nameservers | `POST /v2/domains/{domain}/update` with `ns` | The same servers in any order or case are `AlreadyApplied`. At most 10, as the API documents. |
| Registrar lock | `POST /v2/domains/{domain}/update` with `status` | The lock is the client status `CLIENT_TRANSFER_PROHIBITED`. The API lets only client statuses be added or removed, so the plugin sends the current status list with that one word added or removed and every other word unchanged. |
| Prepare an outgoing transfer | as the lock | Removes the lock; the code is then read from the domain. |
| Authorization (EPP) code | `GET /v2/domains/{domain}` | Read from `authcode` of the domain details. A domain without one is refused; the plugin does not generate one on a read. |
| Auto renewal, WHOIS privacy | `POST /v2/domains/{domain}/update` with `autoRenew` or `privacyProtect` | A state already as wanted is `AlreadyApplied`. |
| Read the contact | `GET /v2/domains/{domain}`, `GET /v2/customers/{customer}/contacts/{registrant}` | The API keeps one `name`; the first word becomes the first name. |
| Set the contacts | contacts, `POST /v2/domains/{domain}/update` with `registrant` and `contacts` | `AlreadyApplied` when the domain already points at exactly these contacts. |
| DNS records | `GET /v2/domains/{domain}/zone`, `POST /v2/domains/{domain}/zone/update` | See "DNS". |
| Test the connection | `GET /v2/customers/{customer}/credit` | 401 or 403 is an authentication failure; a vendor that cannot be reached is `Unreachable`. |

### Contacts

The API keeps contacts as objects of their own under the customer, referred to by a handle the caller chooses. The
plugin derives the handle from the contact's fields (`hp-` and the start of their SHA-256), so the same contact always
has the same handle: an order retried after a lost answer finds the contact it made (`ObjectExists`) and a contact used
by many domains is created once. Each of the four roles (registrant, `ADMIN`, `BILLING`, `TECH`) gets the contact the
host passes, or the registrant.

A contact must have a name, one or two address lines, a postal code (at most 16), a city, a two letter country, an
e-mail address and a phone in the API's format `+CC.NNNN` (4 to 17 characters), or it is refused as `ContactInvalid`
before anything is sent. The host stores a phone as the user typed it, and the country calling code cannot be told
apart from the number without the dot, so a phone such as `+15550100` is refused; enter it as `+1.5550100`.

### DNS

The zone of a domain is read and written as a whole record list (`records`), because the API updates a zone that way and
gives a record no id of its own. A record is found by its type, name and value. Every change writes back every record it
did not touch, the records of types the host cannot show (`URL`, `MBOXFW`, `TLSA`, and the others the API lists)
included. The host sees and edits `A`, `AAAA`, `CNAME`, `MX`, `TXT`, `NS`, `SRV` and `CAA`; MX and SRV need a priority,
which the API requires. A domain without a zone at Realtime Register answers `NotFound` for its records.

### Idempotency and failing safely

- **No idempotency key.** The API documents no idempotency key and no request id header (the only one it names is the
  response header `X-Process-Id`). So a registration and a transfer read the domain (and the transfer) first; a domain
  the account holds, or a transfer still running, is answered `AlreadyApplied` and nothing is ordered. When a
  registration is refused with `ObjectExists`, the plugin reads the domain again and answers `AlreadyApplied` if it is
  the account's own, `DomainUnavailable` otherwise.
- **Renewal guard.** A renewal is `AlreadyApplied` when the expiry already is at or past the expiry the host holds plus
  the years, and the request carries `expiryDate` so the API itself refuses a second renewal of the same term.
- **Unknown results throw.** Rate limiting (429 `TooManyRequests`), server and provider errors (5xx, among them
  `ProviderConnectionError` and `ProviderUnavailable`), a missed deadline of 30 seconds, a transport failure and an
  answer that is not the documented one throw. The host keeps the order pending and retries; an order is never reported
  as registered when the plugin does not know. The plugin never retries by itself.
- **Refusals are outcomes.** A refusal is decided from the HTTP status and the documented error `type` only, matched by
  exact name; the vendor's message text is never read, logged or returned. A charge the API asks to acknowledge
  (`BillableAcknowledgmentNeededException`, for example a paid registrant change) is refused as `Other`: the plugin never
  acknowledges a charge on the operator's behalf.

### Not offered, and why

These are genuine limits of the Realtime Register API, not gaps to work around:

- **WHOIS lookup** (`IRegistrarWhoisPlugin`): the API documents no WHOIS lookup for arbitrary names. Only the details of
  the account's own domains can be read.
- **E-mail forwarding** (`IRegistrarEmailForwardingPlugin`): the API has no e-mail forwarding service. Its DNS service
  knows an `MBOXFW` record type, but the documentation does not define its content, so the plugin does not present it as
  forwarding rules. Such records are kept untouched.
- **DNS management switch** (`IRegistrarDnsManagementPlugin`): there is no documented switch that turns DNS hosting of a
  domain on or off.
- **TLD price list** (`GetTldPricingAsync` answers `NotSupported`): `GET /v2/customers/{customer}/pricelist` exists, but
  the documentation defines neither the format of `product` (the name of a top level domain in it), nor the values of
  `action`, nor whether a price is per year or per the registry's minimum period. Turning it into a price per top level
  domain and year would be a guess, and a wrong price would be sold. Prices of premium names come with the availability
  check.
- **Registry attributes** (`ExtendedAttributes`): the API keeps them as contact properties per registry, which the plugin
  does not send yet; an order or a contact change that carries any is refused as `TldNotSupported` instead of being sent
  without them.

### Assumptions to verify in OT&E

The documentation gives no sample bodies, so these points are unverified and must be checked with a test key first:

- An error answer is JSON with a `type` member holding one of the names of the error page. A 400 without one is read as
  an invalid request; nothing else is assumed.
- A domain, a contact, a zone or a transfer that does not exist is answered 404 (API 2.18) or 400 `ObjectDoesNotExist`.
- `GET /v2/domains/{domain}` shows a domain whose registration was accepted with 202 while it is still being created. If
  it does not, a retry finds the running registration through `ObjectExists` and reads the domain again.
- `POST /v2/domains/{domain}/zone/update` with `records` replaces the record list of the zone, and the zone answer's
  `records` holds the zone's own records (not the template's `defaultRecords`).
- The content of `TXT`, `SRV` (`weight port target`, priority apart) and `CAA` is written as the host holds it.
- `period` of a renewal is an integer of months (the docs type it as a string; the official SDK sends an integer).
- A domain update with `status` accepts the full current list with only the client status changed.
- `DELETE /v2/processes/{processId}` cancels an incoming transfer that has not completed.
- The `ApiKey` scheme works with OT&E keys made in the OT&E portal.

## Development

```bash
dotnet build -p:NuGetAudit=false
dotnet test --no-build
```

Read `rules/` before changing anything. Releases are described in `rules/plugin.md`. The marketplace icon is the
official Realtime Register mark (`assets/icon.svg`); the cover and screenshots are not in the repository yet, so the
package holds the assembly, the manifest, the changelog and the icon.
