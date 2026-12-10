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
import { slaExtraBeslissingenOp } from "../api/beslissingen";

const TEAM_MENU = [
  { label: "Overzicht", href: "/overzicht", icoon: "overzicht" },
  { label: "Beslissingen", href: "/beslissingen", icoon: "beslissingen" },
  { label: "Ranglijst", href: "/ranglijst", icoon: "ranglijst" },
  { label: "Feedback", href: "/feedback", icoon: "feedback" },
  { label: "Woordspel", href: "/woordspel", icoon: "woordspel" },
];

// Eén beslissingskaart (zelfde opbouw als op de pagina Beslissingen)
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

export default function ExtraBeslissingen() {
  const [opslaanTekst, setOpslaanTekst] = useState("EXTRA BESLISSINGEN OPSLAAN");
  const [doelGroep, setDoelGroep] = useState("Geen");
  const [marketingKanaal, setMarketingKanaal] = useState("Geen");
  const [personeelTraining, setPersoneelTraining] = useState("Geen");
  const [korting, setKorting] = useState("Geen");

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
    setDoelGroep("Geen");
    setMarketingKanaal("Geen");
    setPersoneelTraining("Geen");
    setKorting("Geen");
    setMelding(null);
  };

  const handleOpslaan = async (e) => {
    e.preventDefault();

    // Team en ronde stuurt de frontend niet mee: die bepaalt de backend
    const extraBeslissingData = {
      doelGroep: doelGroep === "Geen" ? null : doelGroep,
      marketingKanaal: marketingKanaal === "Geen" ? null : marketingKanaal,
      personeelTraining: personeelTraining === "Geen" ? null : personeelTraining,
      korting: korting === "Geen" ? null : parseInt(korting),
    };

    setMelding(null);
    try {
      const result = await slaExtraBeslissingenOp(extraBeslissingData);
      setMelding({ tekst: `Extra beslissingen voor ronde ${result.ronde} zijn opgeslagen.`, fout: false });

      setOpslaanTekst("OPGESLAGEN ✓");
      setTimeout(() => {
        setOpslaanTekst("EXTRA BESLISSINGEN OPSLAAN");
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
      kruimel={[`Ronde ${overzicht?.ronde.huidig ?? ""}`, "Extra beslissingen"]}
    >
      {/* KOP */}
      <section className="ov-kop">
        <div>
          <h1>Extra beslissingen</h1>
          <p>Maak aanvullende keuzes voor deze ronde. Sla eerst de standaard beslissingen op.</p>
        </div>

        <div className="ov-kop-acties">
          <RondeKaart ronde={overzicht?.ronde} />
        </div>
      </section>

      {laadFout && <p className="bs-melding bs-melding-fout" role="alert">{laadFout}</p>}
      {overzicht && <TeamStats overzicht={overzicht} />}

      {/* EXTRA BESLISSINGEN */}
      <section className="bs-grid bs-grid-vier">
        <BeslissingKaart
          icoon="host"
          kleur="#327b81"
          titel="Doelgroep"
          uitleg="Op welke soort gasten richt je je vooral?"
        >
          <label className="bs-veld">
            <span>Keuze</span>
            <select value={doelGroep} onChange={(e) => setDoelGroep(e.target.value)}>
              <option value="Geen">Geen</option>
              <option value="gezinnen">gezinnen</option>
              <option value="Studenten">Studenten</option>
              <option value="Particulieren">Particulieren</option>
            </select>
          </label>
        </BeslissingKaart>

        <BeslissingKaart
          icoon="nieuws"
          kleur="#e0822a"
          titel="Marketingkanaal"
          uitleg="Waar promoot je jouw resort vooral?"
        >
          <label className="bs-veld">
            <span>Keuze</span>
            <select value={marketingKanaal} onChange={(e) => setMarketingKanaal(e.target.value)}>
              <option value="Geen">Geen</option>
              <option value="Instagram">Instagram</option>
              <option value="Facebook">Facebook</option>
              <option value="X">X</option>
              <option value="Threads">Threads</option>
            </select>
          </label>
        </BeslissingKaart>

        <BeslissingKaart
          icoon="ster"
          kleur="#7b5ea7"
          titel="Personeeltraining"
          uitleg="Hoeveel training krijgt je personeel?"
        >
          <label className="bs-veld">
            <span>Keuze</span>
            <select value={personeelTraining} onChange={(e) => setPersoneelTraining(e.target.value)}>
              <option value="Geen">Geen</option>
              <option value="Basis">Basis (€ 50)</option>
              <option value="Gemiddeld">Gemiddeld (€ 100)</option>
              <option value="Hoog">Hoog (€ 200)</option>
            </select>
          </label>
        </BeslissingKaart>

        <BeslissingKaart
          icoon="tag"
          kleur="#b3452f"
          titel="Korting"
          uitleg="Hoeveel korting bied je deze ronde aan?"
        >
          <label className="bs-veld">
            <span>Keuze</span>
            <select value={korting} onChange={(e) => setKorting(e.target.value)}>
              <option value="Geen">Geen</option>
              <option value="10">10%</option>
              <option value="15">15%</option>
              <option value="20">20%</option>
              <option value="25">25%</option>
            </select>
          </label>
        </BeslissingKaart>
      </section>

      {/* UITLEG */}
      <div className="bs-info">
        <Icoon naam="waarschuwing" grootte={18} />
        <p>
          <strong>Deze extra beslissingen zijn optioneel.</strong> Ze kunnen invloed hebben op
          bezettingsgraad, gasttevredenheid, personeelsresultaten en winst. Marketingkanalen werken alleen met een marketingbudget. Instagram past bij jong volwassenen, Facebook bij ouderen of gezinnen, X bij particulieren en Threads bij studenten.
        </p>
      </div>

      {melding && (
        <p className={melding.fout ? "bs-melding bs-melding-fout" : "bs-melding"} role="status">
          {melding.tekst}
        </p>
      )}

      {/* KNOPPEN */}
      <div className="bs-acties">
        <button type="button" className="bs-knop-secundair" onClick={() => navigate("/beslissingen")}>
          ← Standaard beslissingen
        </button>
        <div className="bs-acties-rechts">
          <button type="button" className="bs-knop-tekst" onClick={handleReset}>
            Resetten
          </button>
          <button type="button" className="ov-knop-primair" disabled={!overzicht} onClick={handleOpslaan}>
            {opslaanTekst}
          </button>
        </div>
      </div>
    </Layout>
  );
}
