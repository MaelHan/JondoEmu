# Bourse aux Kamas et Ogrines — private market (2026-12-14)

The **native** Unity client uses its own Bourse aux Kamas panel. The previous
server's generic HAAPI fallback answered `{}` to the client's
`/json/Dofus/v3/Bak/*` requests, so rates, bids and balances could not load.

## Private-server behavior

- Market prices are **calculated from actual player-funded bids and completed
  transactions**, not copied from the live official Ankama exchange or invented.
  On a fresh market with no offers the bid/ask and average course are zero:
  players need to create the first offer.
- One active offer per account, server and side; escrow ensures the seller owns
  their deposited Kamas or available, **unlinked** Ogrines.
- Ogrines obtained in a BaK trade are linked to the receiving account; they
  **cannot be offered again** and expire after 90 days. The native store and
  account-service payments consume linked lots earliest-expiring first.
  Ogrines bought via local shop are unlinked until traded.
- Kama deposits and withdrawals are debited/credited atomically with the
  exchange buffer. The public route selects **only the currently authenticated
  character** and holds its session turn to synchronize live Kamas and the
  durable database. Direct changes to another player's character are rejected.
- Server-owned order books match price/time priority, partial fills,
  non-self-trading, 180,000 Ogrines/order and bounded Kamas/price. Sales, debits,
  credits, linked lots and receipts commit in one SQLite transaction.
- Canceling an offer refunds only the unfilled escrow; retries cannot refund
  it twice. A repeated identical purchase request can recover its receipt for
  up to 60 seconds; this prevents duplicate payment after a lost response,
  but deliberately delays **another identical purchase for 60 seconds**.
- Native contract includes course/rate directions, market offer lists,
  account offers, offer creation and cancellation, direct purchases,
  sale history, Kama buffers, deposit and withdrawal. All requests require
  an authenticated launch token and cannot switch accounts by supplying an ID.
- No connection to real-money payment, external Ankama wallets or public official
  marketplace. The private Bourse is entirely independent.

## Dependencies and known integration gate

**Blank native Shop tab:** shop categories have a separate, preceding
authentication issue. The native `BakApiTokenRequest` (game protocol `lrd`)
must receive a validated `BakApiKeyEvent`; older deployed builds sent an
empty key and ignored the request. Merely adding the BaK HTTP endpoints does
not fix the screenshot. The native bootstrap fix is being validated separately
before integrating both changes into a release.

The client uses built-in generated `Com.Ankama.HaapiDofus` routes; no new
web view should replace or overlay the original tabs. Once the bootstrap issue
is repaired, check the exact response payloads and native client UI end-to-end.
Do not declare a functional player purchase until it has passed native QA.

## QA

Run the repository's isolated runner with a **separate, marked** QA root:
```powershell
.\.github\scripts\Test-ShopIsolated.ps1 -QaRoot D:\DofusInfinite\Maintenance\QA\bak-exchange-20261214 -Filter 'FullyQualifiedName~BakExchangeTests'
```
The tests use invented accounts and a private SQLite DB. Do not copy or deploy
the isolated server assembly over the live PTS without merging the protected
PTS fixes (quests, Heroes, permissions and native shop key refresh).
