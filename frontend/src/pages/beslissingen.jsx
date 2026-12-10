import { useState, useEffect } from "react";
import { useNavigate } from "react-router";
import "./overzicht.css";
import "./beslissingen.css";
import Layout from "../components/layout";
import Icoon from "../components/icoon";
import TeamStats from "../components/teamstats";
import RondeKaart from "../components/rondekaart";
import { RESORT_NAMEN } from "../components/resorts";
import { getOverzicht } from "../api/overzicht";
import { slaBeslissingenOp } from "../api/beslissingen";

// NIEUW: bedragen uit het KPI-rekenmodel; de backend berekent de werkelijke kosten.
const INVESTERINGEN = { Geen: 0, Bar: 300, Gym: 400, "Spa & Wellness": 800, Casino: 1000 };
const MAATREGELEN = { Geen: 0, "Slimme aansturing en verlichting": 150, "Ventilatie en waterbesparing": 250, Isolatie: 400, "Zonnepanelen installeren": 600 };

const TEAM_MENU = [
  { label: "Overzicht", href: "/overzicht", icoon: "overzicht" },
  { label: "Beslissingen", href: "/beslissingen", icoon: "beslissingen" },
  { label: "Ranglijst", href: "/ranglijst", icoon: "ranglijst" },
  { label: "Feedback", href: "/feedback", icoon: "feedback" },
  { label: "Woordspel", href: "/woordspel", icoon: "woordspel" },
];

// Eén beslissingskaart: icoon, titel, uitleg en daaronder de velden.
// "kleur" geeft het icoon een eigen kleur, net als de KPI-kaarten op het overzicht.
function BeslissingKaart({ icoon, kleur, titel, uitleg, children }) {
  return (
    <article className="bs-kaart" style={{ "--bs-kleur": kleur }}>
      <div className="bs-kaart-kop">
        <span className="bs-kaart-icoon">
          <Icoon naam={icoon} grootte={18} />
        </span>
        <div>
          <h2>{titel}</h2>
          <p>{uitleg}</p>
        </div>
      </div>
      <div className="bs-velden">{children}</div>
    </article>
  );
}

export default function Beslissingen() {
  const [opslaanTekst, setOpslaanTekst] = useState("BESLISSINGEN OPSLAAN");
  const [kamerprijs, setKamerprijs] = useState("");
  const [marketingBudget, setMarketingBudget] = useState("0");
  const [marketingFocus, setMarketingFocus] = useState("Alle doelgroepen");
  const [aantalMedewerkers, setAantalMedewerkers] = useState("2");
  const [typeInvestering, setTypeInvestering] = useState("Geen");
  const [duurzaamheidMaatregel, setDuurzaamheidMaatregel] = useState("Geen");
  const [onderhoudsNiveau, setOnderhoudsNiveau] = useState("Minimaal");

  const navigate = useNavigate();

  // Team, ronde en KPI's van de ingelogde speler (zelfde gegevens als het overzicht)
  const [overzicht, setOverzicht] = useState(null);
  const [laadFout, setLaadFout] = useState("");
  const [melding, setMelding] = useState(null); // { tekst, fout }

  useEffect(() => {
    const controller = new AbortController();
    getOverzicht(controller.signal)
      .then((data) => {
        setOverzicht(data);
        setKamerprijs(String(data.kpis.find(k => k.key === "kamerprijs")?.waarde ?? data.team.startprijs));
        setAantalMedewerkers(String(data.team.aantalMedewerkers));
      })
      .catch((err) => {
        if (err.name !== "AbortError") setLaadFout(err.message);
      });
    return () => controller.abort();
  }, []);

  // NIEUW: toegestane kamerprijzen zijn afhankelijk van het startprofiel.
  const startprijs = overzicht?.team.startprijs ?? 45;
  const prijzen = [-5, 0, 5, 10].map(verschil => startprijs + verschil);

  const handleReset = (e) => {
    e.preventDefault();
    setKamerprijs(String(startprijs));
    setMarketingBudget("0");
    setMarketingFocus("Alle doelgroepen");
    setAantalMedewerkers(String(overzicht?.team.aantalMedewerkers ?? 2));
    setTypeInvestering("Geen");
    setDuurzaamheidMaatregel("Geen");
    setOnderhoudsNiveau("Minimaal");
    setMelding(null);
  };

  const handleOpslaan = async (e) => {
    e.preventDefault();
    // Team en ronde stuurt de frontend niet mee: die bepaalt de backend
    const beslissingData = {
      kamerprijs: parseFloat(kamerprijs) || 0,
      marketingBudget: parseFloat(marketingBudget) || 0,
      marketingFocus: marketingFocus,
      aantalMedewerkers: parseInt(aantalMedewerkers) || 0,
      typeInvestering: typeInvestering,
      investeringKosten: INVESTERINGEN[typeInvestering],
      duurzaamheidMaatregel: duurzaamheidMaatregel,
      duurzaamheidKosten: MAATREGELEN[duurzaamheidMaatregel],
      onderhoudsNiveau: onderhoudsNiveau,
    };

    setMelding(null);
    try {
      const result = await slaBeslissingenOp(beslissingData);
      setMelding({ tekst: `Beslissingen voor ronde ${result.ronde} zijn opgeslagen.`, fout: false });

      // Tekst tijdelijk veranderen naar Opgeslagen!
      setOpslaanTekst("OPGESLAGEN ✓");
      setTimeout(() => {
        setOpslaanTekst("BESLISSINGEN OPSLAAN");
      }, 2000);
    } catch (error) {
      setMelding({ tekst: error.message, fout: true });
    }
  };

  return (
    <Layout
      menuItems={TEAM_MENU}
      gebruiker={{
        naam: overzicht?.team.speler ?? "",
        rol: RESORT_NAMEN[overzicht?.team.resortType] ?? "Speler",
      }}
      kruimel={[`Ronde ${overzicht?.ronde.huidig ?? ""}`, "Beslissingen"]}
    >
      {/* KOP */}
      <section className="ov-kop">
        <div>
          <h1>Beslissingen</h1>
          <p>Maak hier de beslissingen van jouw team voor de huidige ronde.</p>
        </div>

        <div className="ov-kop-acties">
          <RondeKaart ronde={overzicht?.ronde} />
        </div>
      </section>

      {laadFout && <p className="bs-melding bs-melding-fout" role="alert">{laadFout}</p>}
      {overzicht && <TeamStats overzicht={overzicht} />}

      {/* BESLISSINGEN */}
      <section className="bs-grid">
        <BeslissingKaart
          icoon="tag"
          kleur="#e0822a"
          titel="Kamerprijs"
          uitleg="Bepaal de gemiddelde prijs per kamer per nacht."
        >
          <label className="bs-veld">
            <span>Prijs per nacht (€)</span>
            <select value={kamerprijs} onChange={(e) => setKamerprijs(e.target.value)}>
              {prijzen.map(prijs => <option key={prijs} value={prijs}>€ {prijs}</option>)}
            </select>
          </label>
        </BeslissingKaart>

        <BeslissingKaart
          icoon="trend"
          kleur="#327b81"
          titel="Marketing"
          uitleg="Stel het marketingbudget en de focus in."
        >
          <label className="bs-veld">
            <span>Budget (€)</span>
            <select value={marketingBudget} onChange={(e) => setMarketingBudget(e.target.value)}>
              {[0, 100, 200, 300].map(budget => <option key={budget} value={budget}>€ {budget}</option>)}
            </select>
          </label>
          <label className="bs-veld">
            <span>Focus</span>
            <select value={marketingFocus} onChange={(e) => setMarketingFocus(e.target.value)}>
              <option value="Alle doelgroepen">Alle Doelgroepen</option>
              <option value="Jong volwassenen">Jong volwassenen</option>
              <option value="Ouderen">Ouderen</option>
            </select>
          </label>
        </BeslissingKaart>

        <BeslissingKaart
          icoon="host"
          kleur="#7b5ea7"
          titel="Personeel"
          uitleg="Pas het aantal medewerkers aan."
        >
          <label className="bs-veld">
            <span>Aantal medewerkers</span>
            <select value={aantalMedewerkers} onChange={(e) => setAantalMedewerkers(e.target.value)}>
              {[1, 2, 3, 4, 5, 6].map(aantal => <option key={aantal} value={aantal}>{aantal}</option>)}
            </select>
          </label>
        </BeslissingKaart>

        <BeslissingKaart
          icoon="sleutel"
          kleur="#b3452f"
          titel="Investeringen"
          uitleg="Investeer in nieuwe faciliteiten of uitbreidingen."
        >
          <label className="bs-veld">
            <span>Type investering</span>
            <select value={typeInvestering} onChange={(e) => setTypeInvestering(e.target.value)}>
              {Object.entries(INVESTERINGEN).map(([naam, kosten]) => <option key={naam} value={naam}>{naam} (€ {kosten})</option>)}
            </select>
          </label>
          <label className="bs-veld">
            <span>Kosten (€)</span>
            <span>€ {INVESTERINGEN[typeInvestering]} (eenmalig)</span>
            <small>Eerder gekozen? Dan € 0.</small>
          </label>
        </BeslissingKaart>

        <BeslissingKaart
          icoon="blad"
          kleur="#4f8a4a"
          titel="Duurzaamheid"
          uitleg="Kies een duurzaamheidsmaatregel."
        >
          <label className="bs-veld">
            <span>Maatregel</span>
            <select
              value={duurzaamheidMaatregel}
              onChange={(e) => setDuurzaamheidMaatregel(e.target.value)}
            >
              {Object.entries(MAATREGELEN).map(([naam, kosten]) => <option key={naam} value={naam}>{naam} (€ {kosten})</option>)}
            </select>
          </label>
          <label className="bs-veld">
            <span>Kosten (€)</span>
            <span>€ {MAATREGELEN[duurzaamheidMaatregel]} (eenmalig)</span>
            <small>Eerder gekozen? Dan € 0.</small>
          </label>
        </BeslissingKaart>

        <BeslissingKaart
          icoon="settings"
          kleur="#264f4b"
          titel="Onderhoud & service"
          uitleg="Kies het onderhoudsniveau voor kamers en faciliteiten."
        >
          <label className="bs-veld">
            <span>Onderhoudsniveau</span>
            <select value={onderhoudsNiveau} onChange={(e) => setOnderhoudsNiveau(e.target.value)}>
              <option value="Minimaal">Minimaal (€ 50)</option>
              <option value="Normaal">Normaal (€ 100)</option>
              <option value="Maximaal">Maximaal (€ 200)</option>
            </select>
          </label>
        </BeslissingKaart>
      </section>

      {melding && (
        <p className={melding.fout ? "bs-melding bs-melding-fout" : "bs-melding"} role="status">
          {melding.tekst}
        </p>
      )}

      {/* KNOPPEN */}
      <div className="bs-acties">
        <button type="button" className="bs-knop-tekst" onClick={handleReset}>
          Resetten
        </button>
        <div className="bs-acties-rechts">
          <button type="button" className="bs-knop-secundair" onClick={() => navigate("/extra-beslissingen")}>
            Extra beslissingen
            <Icoon naam="pijlRechts" grootte={16} />
          </button>
          <button type="button" className="ov-knop-primair" disabled={!overzicht} onClick={handleOpslaan}>
            {opslaanTekst}
          </button>
        </div>
      </div>
    </Layout>
  );
}
