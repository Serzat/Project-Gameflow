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
        uitleg: "Koop maximaal twee kamers per ronde voor € 600 per kamer, tot tien kamers.",
        details: "Nieuwe kamers vergroten vanaf de volgende ronde alleen de capaciteit. Kijk bij Overzicht hoeveel kamernachten je misloopt door een tekort aan kamers of personeel. Reken op € 100 vaste lasten per kamer per ronde en één medewerker per twee kamers. In de laatste ronde is bouwen gesloten.",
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
            "Elke nieuwe maatregel geeft eenmalig punten en verlaagt de energiekosten vanaf deze ronde. Isolatie geeft +12 en bespaart € 40 per ronde. Het contract bepaalt de toeslag.",
    },
    {
        icoon: "settings",
        kleurKlasse: "bs-kleur-petrol",
        titel: "Onderhoud & service (Finance)",
        uitleg: "Het onderhoudsniveau voor kamers en faciliteiten (Minimaal, Normaal, Maximaal).",
        details:
            "In Standaard kost maximaal onderhoud € 350. Het geeft +3 gasttevredenheid en vanaf 75 nog +1.",
    },
    {
        icoon: "host",
        kleurKlasse: "bs-kleur-paars",
        titel: "Personeel (People)",
        uitleg: "Het aantal medewerkers (1 t/m 6).",
        details:
            "In Standaard kun je per ronde maximaal twee medewerkers aannemen of ontslaan. De nieuwe ploeg begint de volgende ronde. Je betaalt nu € 150 per nieuwe medewerker of verliest 5 punten personeelstevredenheid per ontslag. Loon is € 400 per persoon per ronde. In de laatste ronde blijft je ploeg gelijk.",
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
        uitleg: "Grijs of Groen (€ 75 per ronde, +3 duurzaamheid).",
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
            "Training verhoogt de personeelstevredenheid. In Standaard halveert de trainingsbonus vanaf 75 personeelstevredenheid. Tevreden personeel helpt de volgende ronde de gasten.",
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