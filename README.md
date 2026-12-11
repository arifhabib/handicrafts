# Handicrafts

Web prodavnica suvenirnice Handicrafts iz Starog grada u Mostaru, s personalizacijom proizvoda.
Projektni zadatak iz predmeta Razvoj softvera I, FIT Mostar, 2026/27.

- **Autor:** Arif Habib, IB170206
- **Kanban tabla:** [github.com/users/arifhabib/projects/2](https://github.com/users/arifhabib/projects/2)
- **Model baze:** [dokumenti/handicrafts-er-dijagram.png](dokumenti/handicrafts-er-dijagram.png)

## O aplikaciji

Pored standardne ponude suvenira po kategorijama (bakrorezi i bakrene slike, bakreni setovi, ručni rad od stakla, drveta,
keramike i bakra, lampe, magneti, narukvice), kupci mogu naručiti personalizovane proizvode:

| Vrsta personalizacije | Šta kupac dodaje | Opcije |
| --- | --- | --- |
| Bakrorez (bakrena povelja) | tekst, vlastita slika ili gotov motiv | jedna dimenzija |
| Štampa na majicu | tekst i/ili slika | veličina, boja, strana |
| Štampa na šolju | tekst i/ili slika | boja |

Obični i personalizovani proizvodi mogu biti u istoj narudžbi. Narudžba s personalizacijom plaća se online unaprijed
(Stripe, KM ili EUR), nakon što radnja potvrdi cijenu i rok izrade.

**Uloge:** kupac, uposlenik, administrator.

## Flow: narudžba s personalizacijom

| Korak | Opis | Issue |
| --- | --- | --- |
| 1 | Kupac bira proizvod i opcije (npr. veličina i boja majice) | #8, #9 |
| 2 | Dodaje tekst, sliku ili gotov motiv i vidi pregled i cijenu | #10 |
| 3 | Dodaje proizvod u korpu (uz obične proizvode) i šalje narudžbu, koja čeka potvrdu radnje | #11 |
| 4 | Uposlenik potvrđuje cijenu i rok izrade ili odbija narudžbu | #12 |
| 5 | Kupac plaća cijelu narudžbu karticom, u KM ili EUR | #14 |
| 6 | Uposlenik izrađuje proizvod; kupac dobija obavijest i QR kod | #16, #17 |
| 7 | Kupac preuzima narudžbu u radnji (QR kod) ili je dobija dostavom, pa ocjenjuje proizvod | #16, #21 |

**Poslovna pravila**
- Narudžba koja nije plaćena u roku od 48 sati nakon potvrde automatski se otkazuje.
- Otkazivanje je moguće dok narudžba nije u izradi; ako je plaćena, vraća se puni iznos.
- Nepreuzeta narudžba (14 dana) ne dobija povrat novca jer je proizvod personalizovan.
- Zaliha običnih proizvoda rezerviše se pri slanju narudžbe i vraća ako se narudžba otkaže.
- Uz svaku uplatu i povrat čuvaju se valuta, iznos i kurs (1 EUR = 1,95583 KM).

## Tehnologije

ASP.NET Core (.NET 10, Clean Architecture, CQRS), Entity Framework Core, SQL Server, Angular 21 s Angular Materialom.
Projekat je nastao iz početnog projekta predmeta; uputstva za pokretanje su u [STARTER-README.md](STARTER-README.md).

## Folderi

| Folder | Sadržaj |
| --- | --- |
| `Market.Backend` | Web API |
| `Market.Frontend` | Angular aplikacija |
| `dokumenti` | ER dijagram i screenshotovi sličnih aplikacija |
| `dokumenti/screenshots` | screenshotovi po issueima (npr. `12-potvrda-narudzbe.png`) |
| `db-backups` | backup baze (zip) |
