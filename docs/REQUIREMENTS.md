# Krav och auktionsregler

Regler för auktionstjänsten. Reglerna beslutas och skrivs här **innan** de implementeras; varje regel ska ha tester. Avvikelser mellan regel och kod följs upp i [BUGS.md](BUGS.md) (`AV-xx`).

**Status:** ✅ Implementerad och testad · 🔨 Beslutad, ej implementerad · ❓ Ej beslutad

## Auktionstyp

**Engelsk auktion (stigande).** Budgivarna höjer öppet. Högsta giltiga bud vinner när tiden går ut, och slutpriset är vinnarens bud. Köp nu och förlängning (anti-sniping) ingår inte.

Varor och användare i testdata är påhittade (mockdata). **Produktkategori: köksredskap** (beslut 2026-12-03), t.ex. "Gjutjärnsgryta 4 l", "Kockkniv 20 cm", "Kaffekvarn manuell".

## Regler för bud

| ID | Regel | Status | Tester / avvikelse |
| --- | --- | --- | --- |
| R-01 | Endast inloggade användare får lägga bud. | ✅ | TC-05 (manuell) |
| R-02 | Belopp anges i kronor med **högst två decimaler** (t.ex. 19,90). | ✅ | TC-15, `BidRules` |
| R-03 | Belopp får vara högst **9 999 999 999,99** (ryms i `DECIMAL(12,2)`). | ✅ | `BidRulesTests`, TC-16, TC-22, TC-23; AV-02 |
| R-04 | Startpriset är **0 kr**. Ett bud på 0 eller negativt belopp nekas. Första budet räknas som en höjning från startpriset och måste därför vara minst **0,50 kr** (ersätter 1 kr-regeln från 2026-12-01). | ✅ | `BidRulesTests`; AV-09; TC-24, TC-25 |
| R-05 | Säljaren får **inte** buda på sin egen auktion. Svar: **403 Forbidden**. | 🔨 | AV-04; TC-18 |
| R-06 | Ett nytt bud måste vara minst **0,50 kr högre än nuvarande högsta bud**. Högsta bud 100 → nästa bud minst 100,50; 100,49 och lika bud (100) nekas. | 🔨 | AV-05; TC-19 |
| R-07 | Bud tas emot till och med sluttiden; bud efter sluttiden nekas. | 🔨 | AV-12, AV-13 |
| R-08 | Budets tid sätts av servern (UTC), inte av klienten. | ✅ | Kod: `BidRepository` |
| R-09 | Beloppet får skickas **både som JSON-tal och som text**: `100` och `"100"` godkänns. Samma regler (R-02–R-06) gäller efter tolkningen, så `"10.555"` nekas precis som `10.555`. | ✅ (beteendet finns redan) | AV-03; TC-17 |

## Gränsfall

| Fall | Regel | Status |
| --- | --- | --- |
| **Lika bud** | Budet som lades **först** (tidigast serverns tid) gäller. Ett senare bud med samma belopp är inte högre än högsta budet och nekas enligt R-06. | 🔨 |
| **Inga bud** | Auktionen avslutas utan vinnare; `winnerId` och `currentPrice` är `null`. | ✅ (TC-06 visar `null` före bud) |
| **Ett enda bud** | Det budet vinner, och slutpriset är budets belopp. | 🔨 (testas när R-04 är klar) |
| **Bud exakt vid sluttiden** | **Gäller.** Ett bud med servertid lika med `endTime` är giltigt. Auktionen räknas som avslutad först när tiden är **efter** `endTime`. | 🔨 (AV-13) |
| **Bud efter sluttiden** | Nekas med 400 `"Auction has ended."`. | ✅ (AV-12, `BidRepositoryTests`) |
| **Samtidiga bud** | Två bud som kommer nästan samtidigt får inte båda godkännas som "högsta" om de inte är högre än varandra. Kräver att kontroll och sparande sker atomärt i databasen. | ❓ |

**Tidsprecision:** Tider lagras i UTC med mikrosekunder (`DATETIME(6)`). "Först" avgörs av serverns tid; vid exakt samma tid avgör budets id (lägst id först).

## Användare och behörighet

| ID | Regel | Status |
| --- | --- | --- |
| R-20 | Alla registrerade användare får skapa auktioner. | ✅ |
| R-21 | En auktion kräver namn (1–200 tecken) och en sluttid i framtiden. | ✅ |
| R-22 | Admin-roll och vilka åtgärder som kräver admin (t.ex. avbryta auktion). | ❓ |

## Öppna frågor

- **Samtidiga bud:** Hur kontroll + sparande görs atomärt (transaktion med radlås).
- **Admin:** Vilka åtgärder, och hur blir en användare admin?

## Beslutslogg

| Datum | Beslut |
| --- | --- |
| 2026-12-01 | Auktionstyp: engelsk auktion. |
| 2026-12-01 | Minsta bud 1,00 kr; decimaler (högst två) tillåtna. |
| 2026-12-01 | Säljaren får inte buda på egen auktion (403). |
| 2026-12-01 | Lika bud: det först lagda gäller. Ett enda bud vinner. Bud exakt vid sluttiden gäller. |
| 2026-12-02 | Belopp får skickas både som tal och som text (`100` och `"100"`), R-09. AV-03 accepteras utan kodändring. |
| 2026-12-03 | Startpris 0 kr, bud på 0 eller negativt nekas. Minsta höjning 0,50 kr, även för första budet (minst 0,50). Ersätter 1 kr-regeln (R-04, R-06). |
| 2026-12-03 | Mockdata: produktkategori köksredskap. |
