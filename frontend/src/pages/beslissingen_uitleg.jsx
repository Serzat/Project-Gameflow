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
            "Verbetert je duurzaamheidsscore en past bij gasten die waarde hechten aan een groen resort.",
    },
    {
        icoon: "settings",
        kleurKlasse: "bs-kleur-petrol",
        titel: "Onderhoud & service (Finance)",
        uitleg: "Het onderhoudsniveau voor kamers en faciliteiten (Minimaal, Normaal, Maximaal).",
        details:
            "Hoger onderhoud kost meer, maar voorkomt achterstallige staat en helpt de kwaliteit en gasttevredenheid op peil te houden.",
    },
    {
        icoon: "host",
        kleurKlasse: "bs-kleur-paars",
        titel: "Personeel (People)",
        uitleg: "Het aantal medewerkers (1 t/m 6).",
        details:
            "Genoeg personeel zorgt voor vlotte service en minder druk per medewerker; te weinig kan ten koste gaan van de gastervaring.",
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
            "Kan helpen om kamers sneller gevuld te krijgen, maar verlaagt direct de marge per boeking.",
    },
    {
        icoon: "blad",
        kleurKlasse: "bs-kleur-blauwgroen",
        titel: "Energiecontract (Finance · Extra)",
        uitleg: "Grijs of Groen (€ 75 per ronde, +3 duurzaamheid).",
        details:
            "Groene stroom is een terugkerende rondekost, maar verhoogt elke ronde je duurzaamheid.",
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
            "Versterkt de vaardigheden en inzet van je team tegen een rondekost.",
    },
    {
        icoon: "zon",
        kleurKlasse: "bs-kleur-goud",
        titel: "Gastenprogramma (People · Extra)",
        uitleg: "Geen, Welkomstpakket of Activiteitenprogramma.",
        details:
            "Kost geld per ronde, maar verhoogt elke ronde de gasttevredenheid.",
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