import { useState, useEffect } from "react";
import { useNavigate } from "react-router";
import "./overzicht.css";
import "./beslissingen.css";
import Layout from "../components/layout";
import Icoon from "../components/icoon";
import TeamStats from "../components/teamstats";
import RondeKaart from "../components/rondekaart";
import { RESORT_NAMEN } from "../components/resorts";
import { useRolFormulier } from "../components/teambeslissingen";
import { ManagerOverzicht, OnderdeelKnoppen, OnderdeelUitleg, RolTabs } from "../components/rollentabs";
import { getOverzicht } from "../api/overzicht";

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
  const navigate = useNavigate();

  // Team, ronde en KPI's van de ingelogde speler (zelfde gegevens als het overzicht)
  const [overzicht, setOverzicht] = useState(null);
  const [laadFout, setLaadFout] = useState("");
  const form = useRolFormulier(overzicht);

  useEffect(() => {
    const controller = new AbortController();
    getOverzicht(controller.signal)
      .then(setOverzicht)
      .catch((err) => {
        if (err.name !== "AbortError") setLaadFout(err.message);
      });
    return () => controller.abort();
  }, [form.team?.competitieId, form.team?.ronde]);

  // Zelfde tabs en opslaan per onderdeel als op de pagina Beslissingen
  const w = form.waarden;
  const standaard = overzicht?.team.richtprijs != null;
  const klein = overzicht?.team.kleineStart;
  const ploeg = form.team?.beginMedewerkers ?? overzicht?.team.aantalMedewerkers ?? 1;
  const nettoPrijs = Number(w.kamerprijs) * (1 - (Number(w.korting) || 0) / 100);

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
          <p>Aanvullende keuzes voor deze ronde. Ze horen bij hetzelfde onderdeel als op de pagina Beslissingen.</p>
        </div>

        <div className="ov-kop-acties">
          <RondeKaart ronde={overzicht?.ronde} />
        </div>
      </section>

      {laadFout && <p className="bs-melding bs-melding-fout" role="alert">{laadFout}</p>}
      {form.fout && <p className="bs-melding bs-melding-fout" role="alert">{form.fout}</p>}
      {overzicht && <TeamStats overzicht={overzicht} />}

      <RolTabs form={form} />

      {form.tab === "manager" && <ManagerOverzicht form={form} />}

      {/* FINANCE & OPERATIONS: korting en energiecontract */}
      {form.tab === "finance" && (
        <>
          <OnderdeelUitleg form={form} onderdeel="finance" ookOp="Beslissingen (prijs, investering, duurzaamheid, onderhoud)" />
          {/* Korting en energiecontract */}
          <section className="bs-grid bs-grid-vier">
            <BeslissingKaart icoon="tag" kleur="#b3452f" titel="Korting"
              uitleg={`Na korting betaalt de gast € ${nettoPrijs.toFixed(2).replace(".", ",")} per nacht.`}>
              <label className="bs-veld">
                <span>Keuze</span>
                <select value={w.korting} onChange={form.zet("korting")} disabled={!form.bewerkbaar("finance")}>
                  <option value="Geen">Geen</option>
                  <option value="10">10%</option>
                  <option value="15">15%</option>
                  <option value="20">20%</option>
                  <option value="25">25%</option>
                </select>
              </label>
            </BeslissingKaart>

            <BeslissingKaart icoon="blad" kleur="#327b81" titel="Energiecontract"
              uitleg="Grijze of groene stroom? Groen kost elke ronde geld, maar verhoogt elke ronde je duurzaamheid.">
              <label className="bs-veld">
                <span>Keuze</span>
                <select value={w.energiecontract} onChange={form.zet("energiecontract")} disabled={!form.bewerkbaar("finance")}>
                  <option value="Grijs">{standaard ? "Grijs (€ 0 toeslag, -1 duurzaamheid)" : "Grijs (geen extra kosten)"}</option>
                  <option value="Groen">Groen (€ {klein ? 100 : 75} toeslag per ronde, +3 duurzaamheid)</option>
                </select>
              </label>
            </BeslissingKaart>
          </section>
        </>
      )}

      {/* PEOPLE & EXPERIENCE: doelgroep, marketingkanaal, training en gastenprogramma */}
      {form.tab === "people" && (
        <>
          <OnderdeelUitleg form={form} onderdeel="people" ookOp="Beslissingen (medewerkers en marketing)" />
          <section className="bs-grid bs-grid-vier">
            <BeslissingKaart icoon="host" kleur="#327b81" titel="Doelgroep"
              uitleg="Op welke soort gasten richt je je vooral?">
              <label className="bs-veld">
                <span>Keuze</span>
                <select value={w.doelGroep} onChange={form.zet("doelGroep")} disabled={!form.bewerkbaar("people")}>
                  <option value="Geen">Geen</option>
                  <option value="gezinnen">gezinnen</option>
                  <option value="Studenten">Studenten</option>
                  <option value="Particulieren">Particulieren</option>
                </select>
              </label>
            </BeslissingKaart>

            <BeslissingKaart icoon="nieuws" kleur="#e0822a" titel="Marketingkanaal"
              uitleg="Waar promoot je jouw resort vooral?">
              <label className="bs-veld">
                <span>Keuze</span>
                <select value={w.marketingKanaal} onChange={form.zet("marketingKanaal")} disabled={!form.bewerkbaar("people")}>
                  <option value="Geen">Geen</option>
                  <option value="Instagram">Instagram</option>
                  <option value="Facebook">Facebook</option>
                  <option value="X">X</option>
                  <option value="Threads">Threads</option>
                </select>
              </label>
            </BeslissingKaart>

            <BeslissingKaart icoon="ster" kleur="#7b5ea7" titel="Personeeltraining"
              uitleg="Hoeveel training krijgt je personeel?">
              <label className="bs-veld">
                <span>Keuze</span>
                <select value={w.personeelTraining} onChange={form.zet("personeelTraining")} disabled={!form.bewerkbaar("people")}>
                  <option value="Geen">Geen</option>
                  <option value="Basis">Basis (€ {klein ? 40 * ploeg : standaard ? 100 : 50})</option>
                  <option value="Gemiddeld">Gemiddeld (€ {klein ? 75 * ploeg : standaard ? 225 : 100})</option>
                  <option value="Hoog">Hoog (€ {klein ? 125 * ploeg : standaard ? 400 : 200})</option>
                </select>
              </label>
            </BeslissingKaart>

            <BeslissingKaart icoon="zon" kleur="#d4a017" titel="Gastenprogramma"
              uitleg="Een extra service voor je gasten.">
              <label className="bs-veld">
                <span>Keuze</span>
                <select value={w.gastenprogramma} onChange={form.zet("gastenprogramma")} disabled={!form.bewerkbaar("people")}>
                  <option value="Geen">Geen</option>
                  <option value="Welkomstpakket">Welkomstpakket (€ {standaard ? 200 : 100}, +{standaard ? 2 : 1} gasttevredenheid)</option>
                  <option value="Activiteitenprogramma">Activiteitenprogramma (€ {standaard ? 450 : 250}, +{standaard ? 4 : 2} gasttevredenheid)</option>
                </select>
              </label>
            </BeslissingKaart>
          </section>
        </>
      )}

      {/* UITLEG */}
      {form.tab !== "manager" && (
        <div className="bs-info">
          <Icoon naam="waarschuwing" grootte={18} />
          <p>
            <strong>Deze extra beslissingen zijn optioneel.</strong> Ze kunnen invloed hebben op
            bezettingsgraad, gasttevredenheid, personeelsresultaten en winst. Marketingkanalen werken alleen met een marketingbudget. Instagram past bij jong volwassenen, Facebook bij ouderen of gezinnen, X bij particulieren en Threads bij studenten.
          </p>
        </div>
      )}

      {form.melding && (
        <p className={form.melding.fout ? "bs-melding bs-melding-fout" : "bs-melding"} role="status">
          {form.melding.tekst}
        </p>
      )}

      {/* KNOPPEN */}
      <div className="bs-acties">
        <button type="button" className="bs-knop-secundair" onClick={() => navigate("/beslissingen")}>
          ← Standaard beslissingen
        </button>
        {form.tab !== "manager" && <OnderdeelKnoppen form={form} onderdeel={form.tab} />}
      </div>
    </Layout>
  );
}
