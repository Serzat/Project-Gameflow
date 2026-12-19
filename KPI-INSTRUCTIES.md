# Standaard spelen en testen

Gebruik een nieuwe competitie in een aparte testdatabase. De applicatie leest de nieuwe doelen bij het opstarten in. De doelen en de weging gelden ook voor bestaande standaardcompetities. Oude rondes worden daarbij niet opnieuw gesimuleerd. De meegeleverde EF-migratie 20261219143000_ExtraKamers voegt één kolom toe aan beslissingen. Bestaande rijen krijgen 0. De API past de migratie toe bij het starten in Development. Gebruik bij deployment de bestaande migratiebundle met deze nieuwe versie.

## Personeel testen in Standaard

Voor versie 5 is de meegeleverde migratie 20261219155000_Kamervraag nodig. Deze voegt twee optionele velden toe aan TeamStanden voor gevraagde en geboekte kamernachten. In Development past de API de migratie automatisch toe. Gebruik een nieuwe competitie voor de vergelijking. De database bewaart het afgesproken totaal voor de volgende ronde. De keuzes in People zijn relatief aan de ploeg aan het begin van de ronde. Een concept opnieuw opslaan telt dezelfde aanstelling dus niet dubbel.

1. Begin met vijf kamers en twee medewerkers. Kies bij Beslissingen onder People & Experience voor twee medewerkers aannemen. Sla op, open het formulier opnieuw en dien de keuze in. Controleer dat er € 300 van het People-budget wordt gebruikt voor werving.
2. In ronde 1 werken twee medewerkers voor € 800. De bezetting kan maximaal 80% worden. Vanaf ronde 2 zijn vier medewerkers in dienst voor € 1.600 per ronde. Kies Geen wijzigingen en normaal onderhoud. De werving wordt niet opnieuw betaald.
3. Ontsla in ronde 3 één medewerker. Dat kost in deze ronde vijf punten personeelstevredenheid. Andere effecten zoals training tellen apart mee. Ronde 4 begint met drie medewerkers en € 1.200 loon.
4. De ploeg blijft tussen één en zes personen. Je kunt maximaal twee medewerkers per ronde aannemen of ontslaan. De laatste ronde is de ploeg definitief. Een concept of teruggestuurd onderdeel wijzigt de ploeg niet.

## Lokaal starten

Controleer eerst de SQL Server-verbinding van de API. Voer in de projectmap de volgende opdrachten uit met .NET 10 en Node.js.

```powershell
dotnet test backend/GameflowTests/GameflowTests.csproj
dotnet run --project backend/Gameflow.Api
```

Open een tweede terminal in de projectmap.

```powershell
Set-Location frontend
npm ci
npm run dev
```

Met Docker Compose kun je ook de bestaande instructies uit README.md volgen. Gebruik een eigen projectnaam en een aparte database voor de proef.

## Speeltest met de groep

1. Kies als spelbegeleider Standaard en maak een nieuwe competitie met twee tot vier teams. Gebruik acht rondes van drie minuten. Laat de spelers vóór de start deelnemen.
2. Controleer of alle teams met €2.500, vijf kamers, twee medewerkers en 40% bezetting starten. De eerste richtprijs vóór events is €42.
3. Laat één team de kamerprijs gelijk houden en één team per ronde op de bezetting reageren. Houd de overige keuzes eerst gelijk. Dien Finance en People op tijd in. Concepten en teruggestuurde keuzes tellen niet mee.
4. Vergelijk na elke ronde de betaalde prijs, bezetting, winst en behaalde doelen. Noteer afzonderlijke events. Controleer dat Feedback en Ranglijst dezelfde totaalscore geven.
5. Wissel van aanpak in een tweede competitie. Vergelijk de resultaten over meerdere wedstrijden.

## Rekenregels

De richtprijs vóór events is €42 bij minder dan 83 gevraagde kamernachten in de vorige ronde, €45 bij 83–104 en €49 vanaf 105. De prijs na korting bepaalt de opbrengst en het effect op de vraag. Een lage prijs levert maximaal zeven extra vraagpunten en één extra punt gasttevredenheid op. Een kamer van €50 met 20% korting en een kamer van €40 zonder korting geven bij gelijke overige keuzes hetzelfde resultaat.

Elke medewerker bedient maximaal twee kamers. Personeelstevredenheid beïnvloedt de gasttevredenheid vanaf de volgende ronde. Grijze stroom geeft elke ronde −1 duurzaamheid en groene stroom +3. Een welkomstpakket geeft +2 gasttevredenheid en het activiteitenprogramma +4. Vanaf 75 gasttevredenheid wordt dit +1 en +2. Elk team heeft dezelfde eventpool en krijgt 75% van het basiseffect. Individuele gebeurtenissen kunnen per team verschillen.

## Score en eindklassement

De gemiddelde rondescore telt voor 60%. De tien doelen tellen elk voor vier punten. De punten per ronde komen uit groei vanaf de startwaarden tot de volgende normen.

| KPI | Start | Volle punten bij | Punten |
|---|---:|---:|---:|
| Budget | € 2.500 | € 10.000 | 10 |
| Winst | € 0 | € 2.000 | 20 |
| Bezetting | 40% | 75% | 15 |
| Gasten | 50 | 100 | 20 |
| Personeel | 50 | 100 | 15 |
| Duurzaamheid | 30 | 70 | 10 |
| Marktaandeel | 2% | 4% | 10 |

Een lege ronde of een ongewijzigd formulier geeft geen rondepunten of nieuwe doelen. Dit geldt wanneer de netto kamerprijs gelijk blijft aan de vorige lijstprijs, het aantal medewerkers gelijk blijft en er geen vrije uitgaven zijn. Eerder gebouwde voorzieningen opnieuw selecteren kost niets. De bezetting is dan maximaal 15% (maximaal 10% bij één medewerker, lager bij uitbreiding). Vaste kosten blijven gelden en positieve budgetevents vervallen. Eerder behaalde doelen blijven staan.

Dezelfde aanpak betekent dezelfde teamgrootte, hetzelfde marketingbudget, hetzelfde gastenprogramma en maximaal € 2 verschil in prijs na korting. De derde, vierde en volgende toepassing kost respectievelijk 6, 12 en 18 vraagpunten en levert geen nieuwe doelen op. De vorige vraag telt voor 80% mee. Ook niet-opeenvolgende rondes tellen mee.

Na acht rondes komen alleen teams met minimaal drie verschillende actieve aanpakken en een positieve totaalscore in het eindklassement. De eerste keuze van elke aanpak is het vergelijkingspunt. Het team behoudt zijn score als het buiten het klassement valt. Als niemand voldoet, is er geen winnaar.

## Controles zonder events

- Laat Winter acht rondes niets doen. Controleer in ronde 1 een verlies van € 730 en een budget van € 1.770. Controleer na ronde 8 nul punten en nul doelen.
- Laat Beach het scenario uit StandaardCompetitieTests spelen. De verwachte eindstand is € 18.913, acht doelen, vier aanpakken en 70,0 punten.
- Test de herhalingsregel door drie keer € 45, twee medewerkers, € 100 marketing en normaal onderhoud te kiezen. Controleer in ronde 3 de melding over zes vraagpunten.
- Kies in een nieuwe competitie in ronde 1 bij Finance twee kamers, € 40 per nacht, minimaal onderhoud en geen andere uitgaven. Dien Finance in. De kosten van de bouw zijn € 1.200. Controleer dat de omzet van ronde 1 op vijf kamers is gebaseerd en dat ronde 2 met zeven kamers begint. Selecteer in ronde 2 geen extra kamers en controleer dat er in ronde 3 nog zeven zijn. Een concept of teruggestuurde aanvraag levert geen kamers op.

## Vraag, capaciteit en werkdruk

Een kamernacht is één kamer voor één nacht. De markt begint met 60 kamernachten per ronde van 30 nachten. De nieuwe vraag is 80% van de vorige vraag plus 12 nachten. Per vraagpunt uit prijs, marketing, gasttevredenheid en herhaling komt daar 1,25 nacht bij of af. Per eventpunt voor bezetting verandert de vraag met 1,5 nacht. Rond eenmaal af op hele nachten met een minimum van nul. Een passieve ronde heeft maximaal 22 aanvragen, bij één medewerker maximaal 15.

De boekingen zijn het minimum van de vraag, 30 nachten per beschikbare kamer en 60 nachten per medewerker. Alleen geboekte nachten leveren omzet op. Elke 15 extra geboekte nachten geven één procentpunt meer marktaandeel. De bezettingsgraad blijft een aparte KPI.

| Vraag | Kamers | Personeel | Geboekt | Bezetting | Omzet bij € 45 zonder extra omzet |
|---|---:|---:|---:|---:|---:|
| 120 | 5 | 3 | 120 | 80% | € 5.400 |
| 120 | 7 | 3 | 120 | 57% | € 5.400 |
| 120 | 10 | 3 | 120 | 40% | € 5.400 |
| 204 | 10 | 3 | 180 | 60% | € 8.100 |
| 204 | 10 | 4 | 204 | 68% | € 9.180 |

Werkdruk is het aantal geboekte nachten gedeeld door de personeelscapaciteit. Tot en met 60% krijgen gasten +2 en medewerkers +1. Tot en met 80% krijgen gasten +1 en medewerkers 0. Tussen 80% en 90% krijgen beide 0. Boven 90% krijgen gasten −2 en medewerkers −4. Andere effecten zoals training tellen apart mee.

## Kamers en energie

Finance kan per ronde 0, 1 of 2 kamers kopen voor € 600 per stuk. Het maximum is tien kamers. In de laatste ronde is bouwen gesloten. Nieuwe kamers beginnen leeg. Vanaf de volgende ronde kost elke kamer € 100 per ronde. Bij zeven kamers en twee medewerkers is de maximale bezetting 57%. Met drie medewerkers is dat 85% en met vier 100%.

Onder de KPI-kaarten toont Overzicht de rekening van de laatst verwerkte ronde. De basis is € 150. Slimme aansturing bespaart € 15, ventilatie € 25, isolatie € 40 en zonnepanelen € 60. Elke maatregel telt eenmalig mee en blijft daarna geld besparen. De toeslag voor groen is € 75. Isolatie met groen geeft dus € 185 aan energiekosten. De eenmalige investering in isolatie van € 400 staat daar los van. De duurzaamheidsscore zelf verlaagt de rekening niet.

## Terugkerende kosten in Standaard

| Keuze | Bedrag per ronde | Bonus onder 75 | Bonus vanaf 75 |
|---|---:|---:|---:|
| Onderhoud minimaal | € 50 | −5 | −5 |
| Onderhoud normaal | € 150 | 0 | 0 |
| Onderhoud maximaal | € 350 | +3 | +1 |
| Training basis | € 100 | +2 | +1 |
| Training gemiddeld | € 225 | +4 | +2 |
| Training hoog | € 400 | +6 | +3 |
| Welkomstpakket | € 200 | +2 | +1 |
| Activiteitenprogramma | € 450 | +4 | +2 |

Training gebruikt de personeelstevredenheid aan het begin van de ronde. Onderhoud en het gastenprogramma gebruiken de gasttevredenheid. Van het onderhoud zit € 50 al in de vaste lasten. Daarom reserveert Finance bij maximaal onderhoud € 300 van het vrije budget.

De verwachte waarden komen uit een apart rekenmodel. Voer de .NET-tests uit voordat je de wijzigingen samenvoegt.
