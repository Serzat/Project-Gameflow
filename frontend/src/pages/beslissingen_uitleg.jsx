import { useState, useEffect } from "react";
import { useNavigate } from "react-router";
import "./overzicht.css";
import "./beslissingen.css";
import Layout from "../components/layout";
import Icoon from "../components/icoon";
import RondeKaart from "../components/rondekaart";
import { RESORT_NAMEN } from "../components/resorts";
import { getOverzicht } from "../api/overzicht";

const TEAM_MENU = [
    { label: "Overzicht", href: "/overzicht", icoon: "overzicht" },
    { label: "Beslissingen", href: "/beslissingen", icoon: "beslissingen" },
    { label: "Ranglijst", href: "/ranglijst", icoon: "ranglijst" },
    { label: "Feedback", href: "/feedback", icoon: "feedback" },
    { label: "Woordspel", href: "/woordspel", icoon: "woordspel" },
];

const STANDAARD_BESLISSINGEN = [
    {
        icoon: "sleutel",
        kleurKlasse: "bs-kleur-petrol",
        titel: "Kamers uitbreiden (Finance · Standaard)",
        uitleg: "Maximaal twee extra kamers per ronde, tot tien kamers. Bij een kleine start kost de tweede kamer € 300 en elke volgende € 100 meer.",
        details: "Nieuwe kamers openen de volgende ronde. Vaste kosten € 100 per kamer per ronde.",
    },
    {
        icoon: "tag",
        kleurKlasse: "bs-kleur-amber",
        titel: "Kamerprijs (Finance)",
        uitleg: "De prijs per kamer per nacht rondom je startprijs.",
        details:
            "Een hogere prijs levert meer opbrengst per geboekte kamer, maar kan de bezettingsgraad drukken als gasten het te duur vinden.",
    },
    {
        icoon: "sleutel",
        kleurKlasse: "bs-kleur-rood",
        titel: "Investeringen (Finance)",
        uitleg: "Eenmalige investering in een faciliteit (Geen, Bar, Gym, Spa & Wellness, Casino).",
        details:
            "Vergroot de aantrekkelijkheid van je resort. Een eenmalige keuze kost alleen de eerste keer dat je hem kiest (daarna € 0).",
    },
    {
        icoon: "blad",
        kleurKlasse: "bs-kleur-groen",
        titel: "Duurzaamheid (Finance)",
        uitleg: "Eenmalige maatregel (o.a. Slimme aansturing, Isolatie, Zonnepanelen).",
        details:
            "Eenmalig per maatregel. Bij gelijkblijvend energieverbruik bespaar je de aankoopprijs in zes rondes. De besparing groeit mee met het aantal kamers.",
    },
    {
        icoon: "settings",
        kleurKlasse: "bs-kleur-petrol",
        titel: "Onderhoud & service (Finance)",
        uitleg: "Het onderhoudsniveau voor kamers en faciliteiten (Minimaal, Normaal, Maximaal).",
        details:
            "In Standaard geeft maximaal onderhoud tot +3. Bij herhaling of boven 60 maximaal +2, vanaf 75 nog +1 en vanaf 85 geen bonus.",
    },
    {
        icoon: "host",
        kleurKlasse: "bs-kleur-paars",
        titel: "Personeel (People)",
        uitleg: "Het aantal medewerkers (1 t/m 6).",
        details:
            "Wijzigingen gaan de volgende ronde in. Werving € 150, loon € 400 per ronde, ontslag −5 tevredenheid.",
    },
    {
        icoon: "trend",
        kleurKlasse: "bs-kleur-blauwgroen",
        titel: "Marketingbudget & focus (People)",
        uitleg: "Budget en doelgroepfocus (Alle doelgroepen, Jong volwassenen, Ouderen).",
        details:
            "Meer marketing trekt extra vraag aan en je focus bepaalt welke groep gasten je extra aanspreekt.",
    },
];

const EXTRA_BESLISSINGEN = [
    {
        icoon: "tag",
        kleurKlasse: "bs-kleur-rood",
        titel: "Korting (Finance · Extra)",
        uitleg: "Tijdelijke korting (Geen, 10%, 15%, 20%, 25%).",
        details:
            "In Standaard levert een lage prijs maximaal 7 extra vraagpunten en 1 punt gasttevredenheid op. Meer korting verlaagt daarna alleen je opbrengst.",
    },
    {
        icoon: "blad",
        kleurKlasse: "bs-kleur-blauwgroen",
        titel: "Energiecontract (Finance · Extra)",
        uitleg: "Grijs of Groen (+3 duurzaamheid per ronde).",
        details:
            "Groene stroom verhoogt elke ronde je duurzaamheid. In Standaard kost grijze stroom elke ronde 1 punt duurzaamheid.",
    },
    {
        icoon: "host",
        kleurKlasse: "bs-kleur-blauwgroen",
        titel: "Doelgroep (People · Extra)",
        uitleg: "Richt je extra op gezinnen, Studenten of Particulieren.",
        details:
            "Helpt om je aanbod en marketingkanaal beter op een specifieke groep af te stemmen.",
    },
    {
        icoon: "nieuws",
        kleurKlasse: "bs-kleur-amber",
        titel: "Marketingkanaal (People · Extra)",
        uitleg: "Instagram, Facebook, X of Threads.",
        details:
            "Werkt het best samen met een marketingbudget en een passende doelgroep (bijv. Instagram bij jong volwassenen, Facebook bij ouderen/gezinnen, X bij particulieren, Threads bij studenten).",
    },
    {
        icoon: "ster",
        kleurKlasse: "bs-kleur-paars",
        titel: "Personeeltraining (People · Extra)",
        uitleg: "Geen, Basis, Gemiddeld of Hoog.",
        details:
            "Bij een kleine start kost training € 40, € 75 of € 125 per medewerker voor +3, +6 of +9. Hoog na Hoog of boven 60 geeft maximaal +6, vanaf 80 maximaal +1.",
    },
    {
        icoon: "zon",
        kleurKlasse: "bs-kleur-goud",
        titel: "Gastenprogramma (People · Extra)",
        uitleg: "Geen, Welkomstpakket of Activiteitenprogramma.",
        details:
            "In Standaard kost het pakket € 200 en het programma € 450. Vanaf 75 gasttevredenheid halveert de bonus.",
    },
];

function UitlegKaart({ item }) {
    return (
        <article className={`bs-kaart ${item.kleurKlasse}`}>
            <div className="bs-kaart-kop">
        <span className="bs-kaart-icoon">
          <Icoon naam={item.icoon} grootte={18} />
        </span>
                <div>
                    <h2>{item.titel}</h2>
                    <p>{item.uitleg}</p>
                </div>
            </div>
            <div className="bs-velden">
                <p className="bs-uitleg-tekst">{item.details}</p>
            </div>
        </article>
    );
}

export default function BeslissingenUitleg() {
    const navigate = useNavigate();
    const [overzicht, setOverzicht] = useState(null);

    useEffect(() => {
        const controller = new AbortController();
        getOverzicht(controller.signal)
            .then(setOverzicht)
            .catch((err) => {
                if (err.name !== "AbortError") {
                    // Uitleg blijft ook zonder overzicht-data leesbaar
                }
            });
        return () => controller.abort();
    }, []);

    return (
        <Layout
            menuItems={TEAM_MENU}
            gebruiker={{
                naam: overzicht?.team.speler ?? "",
                rol: RESORT_NAMEN[overzicht?.team.resortType] ?? "Speler",
            }}
            kruimel={[`Ronde ${overzicht?.ronde.huidig ?? ""}`, "Beslissingen", "Uitleg"]}
        >
            <section className="ov-kop">
                <div>
                    <button
                        type="button"
                        className="bs-knop-secundair bs-terug-boven"
                        onClick={() => navigate("/beslissingen")}
                    >
                        ← Terug naar beslissingen
                    </button>
                    <h1>Uitleg beslissingen</h1>
                    <p>Wat elke standaard- en extra beslissing inhoudt voordat je keuzes indient.</p>
                </div>

                <div className="ov-kop-acties">
                    <RondeKaart ronde={overzicht?.ronde} />
                </div>
            </section>

            <h2 className="bs-sectie-titel">Standaard beslissingen</h2>
            <section className="bs-grid">
                {STANDAARD_BESLISSINGEN.map((item) => (
                    <UitlegKaart key={item.titel} item={item} />
                ))}
            </section>

            <h2 className="bs-sectie-titel">Extra beslissingen</h2>
            <section className="bs-grid">
                {EXTRA_BESLISSINGEN.map((item) => (
                    <UitlegKaart key={item.titel} item={item} />
                ))}
            </section>
        </Layout>
    );
}