# Gameflow – KPI- en rondeverwerking

## Installatie

Dit pakket bevat alleen nieuwe en gewijzigde bestanden voor `Project-Gameflow(8).rar`. Maak eerst een commit/back-up op je eigen branch. Pak de ZIP uit in de hoofdmap van het project (waar `backend` en `frontend` staan); overschrijf de overeenkomstige bestanden. Er worden geen bestaande bestanden verwijderd. Gebruik niet een oude, deels gespeelde competitie voor de eerste test.

Stop de backend. Voer vanuit de hoofdmap in PowerShell uit:

```powershell
cd backend/Gameflow.Api
dotnet build
dotnet ef migrations add KpiRondeVerwerking
dotnet ef database update
dotnet run
```

De migratie is bewust niet vooraf gegenereerd: in de voorbereidingsomgeving is geen .NET SDK of SQL Server aanwezig. De gewijzigde modellen en `GameflowDb` zijn aanwezig; EF genereert de migratie en snapshot op jouw machine. Controleer dat de migratie uitsluitend de kolommen, indexen en het type van marktaandeel hieronder wijzigt, niet hele tabellen verwijdert. Als `dotnet ef` ontbreekt, installeer de toolversie die past bij EF Core 10. Stop bij een build- of migratiefout. Maak de migratie één keer en commit hem met de andere wijzigingen; teamgenoten hoeven daarna alleen `dotnet ef database update` uit te voeren. Gebruik je bestaande ontwikkelingsdatabase en controleer de connection string. Geen database verwijderen.

In een andere terminal, vanuit de projecthoofdmap:

```powershell
cd frontend
npm install
npm run dev
```

Tests vanuit de projecthoofdmap:

```powershell
dotnet test backend/GameflowTests/GameflowTests.csproj
```

## Aangepast rekenmodel

- Een ronde blijft 30 kamernachten. Omzet wordt berekend per bezette kamernacht, niet per unieke gast. Kamerprijzen volgen het startprofiel: -5, gelijk, +5, +10. Marketing: 0/100/200/300; personeel: 1–6. De backend valideert de keuzes en bepaalt kosten.
- Marketingfocus en kanalen werken alleen met een marketingbudget. Instagram past bij jong volwassenen, Facebook bij ouderen/gezinnen, X bij particulieren, Threads bij studenten. Een passend kanaal geeft +3 vraag, anders +1; geen kanaal +0. Brede focus +2, specifieke focus +3; gekozen doelgroep +2.
- Bar €300 (+3 tevredenheid, €3 extra omzet per nacht); Gym €400 (+6, €2); Spa & Wellness €800 (+9, €5); Casino €1000 (+4, €6). Alleen de eerste aankoop kost geld en verhoogt de tevredenheid direct; extra omzet blijft bestaan. Duurzaamheidsmaatregelen leveren naast de eenmalige scorebonus een blijvende energiebesparing van €15/25/40/60 per ronde op (energiekosten minimaal €0).
- De optionele uitgaven mogen niet boven het beschikbare budget uitkomen: marketing, nieuwe investeringen, nieuwe maatregelen, extra onderhoud boven minimaal en training. Normale operationele kosten kunnen verlies en een negatief budget veroorzaken; geen nieuwe optionele uitgaven zolang budget negatief is. Geen beslissing betekent vorige prijs en personeel, geen optionele uitgaven en minimaal onderhoud.
- Marktaandeel wordt met twee decimalen opgeslagen. Bezetting is maximaal 100% en maximaal de personeelscapaciteit. De bezettingsscore is 15 × min(1, bezetting/75); boven 75% geen extra punten, maar ook geen dubbele straf. De overige 6 gewichten blijven zoals in het oorspronkelijke document.
- Rondescore = 7 KPI-onderdelen samen (max 100, 1 decimaal). Totaalscore = 40% gemiddelde rondescore + 60% percentage behaalde doelen uit alle levels. Bij gelijke totaalscore eerst meer behaalde doelen, daarna hogere gemiddelde KPI-score, daarna teamnaam. Doelen tellen pas na een berekende ronde, blijven behaald en worden per competitie bijgehouden. Dezelfde totaalscore staat in Feedback en Ranglijst.
- Niet haalbare kamerdoelen vervangen door budgetdoelen; kamerprijs-, winst- en enkele marktaandeel-/personeelsdoelen aangepast aan het profiel. Kameruitbreiding is niet toegevoegd.
- `TeamStanden`: competitie-id, omzet, kosten, rondescore, decimal marktaandeel; unieke combinatie competitie/team/ronde. `BehaaldeDoelen` en `RondeTrekkingen` krijgen ook competitie-id en samengestelde unieke indexen. Nieuwe competitie-id wordt niet hergebruikt zolang opgeslagen resultaten bestaan.
- Rondeverwerking loopt via de bestaande serverstatuspolling, directe overzicht/feedback/ranglijstverzoeken en het starten van de volgende ronde. De server verwerkt alle teams in één SQL-transactie met één procesvergrendeling; de timer stuurt pas door zodra de server bevestigt dat de verwerking klaar is. Na het verstrijken van de serverdeadline zijn beslissingen niet meer te wijzigen. Er is geen achtergrondworker toegevoegd.

## Handmatige acceptatietest

1. Maak een nieuwe standaardcompetitie met twee teams, rondes van drie minuten; log in als twee spelers in verschillende teams.
2. Start ronde 1, kies verschillende beslissingen. Controleer dat ongeldige bedragen en te hoge optionele uitgaven geweigerd worden; een geldig besluit wordt opgeslagen.
3. Wacht tot de timer afloopt. Feedback moet echte omzet/kosten/winst, rondescore en totaalscore tonen; beide teams staan in de ranglijst. Controleer in SSMS:

```sql
SELECT CompetitieId, ResortType, RondeNummer, Omzet, Kosten, Winst, Budget, Marktaandeel, Rondescore
FROM TeamStanden ORDER BY CompetitieId, RondeNummer, ResortType;
SELECT CompetitieId, ResortType, DoelId, RondeNummer FROM BehaaldeDoelen;
```

4. Vernieuw de pagina meerdere keren: er mag maar één TeamStand per team/ronde bestaan. Probeer via Swagger na afloop beslissingen op te slaan: verwacht 400.
5. Start ronde 2. Herhaal dezelfde investering/maatregel: kosten voor de herhaling zijn €0; de faciliteit blijft omzet geven. Het vorige budget is het vertrekpunt. Laat één team niets indienen: het krijgt een standaardresultaat.
6. Speel acht rondes; controleer dat doelen uit beide levels meetellen. Ranglijst en feedback moeten dezelfde totaalscore hebben. Maak een nieuwe competitie en controleer dat resultaten en doelen van de vorige niet meekomen.

## Verificatie en resterende punten

De vijf gewijzigde JSX-bestanden zijn syntactisch gecontroleerd. Een onafhankelijke Python-rekencontrole heeft voor elk van de vijf startprofielen een mogelijk pad gevonden waarmee alle 10 doelen binnen acht rondes gehaald kunnen worden, zonder willekeurige events. Dit bewijst haalbaarheid, niet dat alle strategieën of profielen even sterk zijn. De C#-tests zijn toegevoegd, maar nog niet uitgevoerd; volledige build, SQL-migratie en browser-/multiplayer-test moeten lokaal gebeuren.

Competitie, Team en Ronde blijven in de bestaande `SpelGegevens`-lijsten; een backendherstart beëindigt dus de actieve sessie. Alleen KPI-resultaten, doelen, events en beslissingen worden per competitie opgeslagen. Duurzame competitieopslag, expliciete speler-competitiekoppeling, gelijktijdige competities en een echte achtergrondworker blijven apart werk. Gebruik voor de eerste test één actieve competitie. Oude deels ingediende keuzes met de oude bedragen zijn niet compatibel; begin een nieuwe competitie.
