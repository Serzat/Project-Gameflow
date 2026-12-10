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
  const [kamerprijs, setKamerprijs] = useState("40");
  const [marketingBudget, setMarketingBudget] = useState("5000");
  const [marketingFocus, setMarketingFocus] = useState("Alle doelgroepen");
  const [aantalMedewerkers, setAantalMedewerkers] = useState("10");
  const [typeInvestering, setTypeInvestering] = useState("Spa & Wellness");
  const [investeringKosten, setInvesteringKosten] = useState("100000");
  const [duurzaamheidMaatregel, setDuurzaamheidMaatregel] = useState("Zonnepanelen installeren");
  const [duurzaamheidKosten, setDuurzaamheidKosten] = useState("150000");
  const [onderhoudsNiveau, setOnderhoudsNiveau] = useState("Minimaal");

  const navigate = useNavigate();

  // Team, ronde en KPI's van de ingelogde speler (zelfde gegevens als het overzicht)
  const [overzicht, setOverzicht] = useState(null);
  const [laadFout, setLaadFout] = useState("");
  const [melding, setMelding] = useState(null); // { tekst, fout }

  useEffect(() => {
    const controller = new AbortController();
    getOverzicht(controller.signal)
      .then(setOverzicht)
      .catch((err) => {
        if (err.name !== "AbortError") setLaadFout(err.message);
      });
    return () => controller.abort();
  }, []);

  const handleReset = (e) => {
    e.preventDefault();
    setKamerprijs("40");
    setMarketingBudget("5000");
    setMarketingFocus("Alle doelgroepen");
    setAantalMedewerkers("10");
    setTypeInvestering("Spa & Wellness");
    setInvesteringKosten("100000");
    setDuurzaamheidMaatregel("Zonnepanelen installeren");
    setDuurzaamheidKosten("150000");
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
      investeringKosten: parseFloat(investeringKosten) || 0,
      duurzaamheidMaatregel: duurzaamheidMaatregel,
      duurzaamheidKosten: parseFloat(duurzaamheidKosten) || 0,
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
              <option value="40">40</option>
              <option value="80">80</option>
              <option value="120">120</option>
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
              <option value="5000">5000</option>
              <option value="10000">10000</option>
              <option value="15000">15000</option>
              <option value="20000">20000</option>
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
            <input
              type="number"
              min="0"
              value={aantalMedewerkers}
              onChange={(e) => setAantalMedewerkers(e.target.value)}
            />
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
              <option value="Spa & Wellness">Spa & Wellness</option>
              <option value="Bar">Bar</option>
              <option value="Casino">Casino</option>
              <option value="Gym">Gym</option>
            </select>
          </label>
          <label className="bs-veld">
            <span>Kosten (€)</span>
            <input
              type="number"
              min="0"
              value={investeringKosten}
              onChange={(e) => setInvesteringKosten(e.target.value)}
            />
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
              <option value="Zonnepanelen installeren">Zonnepanelen installeren</option>
              <option value="Isolatie">Isolatie</option>
              <option value="Slimme aansturing en verlichting">Slimme aansturing en verlichting</option>
              <option value="Ventilatie en waterbesparing">Ventilatie en waterbesparing</option>
            </select>
          </label>
          <label className="bs-veld">
            <span>Kosten (€)</span>
            <input
              type="number"
              min="0"
              value={duurzaamheidKosten}
              onChange={(e) => setDuurzaamheidKosten(e.target.value)}
            />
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
              <option value="Minimaal">Minimaal</option>
              <option value="Normaal">Normaal</option>
              <option value="Maximaal">Maximaal</option>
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
          <button type="button" className="ov-knop-primair" onClick={handleOpslaan}>
            {opslaanTekst}
          </button>
        </div>
      </div>
    </Layout>
  );
}