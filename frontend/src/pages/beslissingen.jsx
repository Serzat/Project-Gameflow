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
  const navigate = useNavigate();

  // Team, ronde en KPI's van de ingelogde speler (zelfde gegevens als het overzicht)
  const [overzicht, setOverzicht] = useState(null);
  const [laadFout, setLaadFout] = useState("");

  useEffect(() => {
    const controller = new AbortController();
    getOverzicht(controller.signal)
      .then(setOverzicht)
      .catch((err) => {
        if (err.name !== "AbortError") setLaadFout(err.message);
      });
    return () => controller.abort();
  }, []);

  // Tabs per rol, de keuzes van het team en opslaan/indienen per onderdeel
  const form = useRolFormulier(overzicht);
  const w = form.waarden;
  const uitFinance = !form.bewerkbaar("finance");
  const uitPeople = !form.bewerkbaar("people");

  // NIEUW: toegestane kamerprijzen zijn afhankelijk van het startprofiel.
  const startprijs = overzicht?.team.startprijs ?? 45;
  const prijzen = [-5, 0, 5, 10].map(verschil => startprijs + verschil);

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
          <p>Elke rol vult zijn eigen onderdeel in. De tabs van je teamgenoten kun je bekijken.</p>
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

      {/* FINANCE & OPERATIONS: prijs, investering, duurzaamheid, onderhoud (korting staat op Extra beslissingen) */}
      {form.tab === "finance" && (
        <>
          <OnderdeelUitleg form={form} onderdeel="finance" ookOp="Extra beslissingen (korting)" />
          <section className="bs-grid">
            <BeslissingKaart icoon="tag" kleur="#e0822a" titel="Kamerprijs"
              uitleg="Bepaal de gemiddelde prijs per kamer per nacht.">
              <label className="bs-veld">
                <span>Prijs per nacht (€)</span>
                <select value={w.kamerprijs} onChange={form.zet("kamerprijs")} disabled={uitFinance}>
                  {prijzen.map(prijs => <option key={prijs} value={prijs}>€ {prijs}</option>)}
                </select>
              </label>
            </BeslissingKaart>

            <BeslissingKaart icoon="sleutel" kleur="#b3452f" titel="Investeringen"
              uitleg="Investeer in nieuwe faciliteiten of uitbreidingen.">
              <label className="bs-veld">
                <span>Type investering</span>
                <select value={w.typeInvestering} onChange={form.zet("typeInvestering")} disabled={uitFinance}>
                  {Object.entries(INVESTERINGEN).map(([naam, kosten]) => <option key={naam} value={naam}>{naam} (€ {kosten})</option>)}
                </select>
              </label>
              <label className="bs-veld">
                <span>Kosten (€)</span>
                <span>€ {INVESTERINGEN[w.typeInvestering]} (eenmalig)</span>
                <small>Eerder gekozen? Dan € 0.</small>
              </label>
            </BeslissingKaart>

            <BeslissingKaart icoon="blad" kleur="#4f8a4a" titel="Duurzaamheid"
              uitleg="Kies een duurzaamheidsmaatregel.">
              <label className="bs-veld">
                <span>Maatregel</span>
                <select value={w.duurzaamheidMaatregel} onChange={form.zet("duurzaamheidMaatregel")} disabled={uitFinance}>
                  {Object.entries(MAATREGELEN).map(([naam, kosten]) => <option key={naam} value={naam}>{naam} (€ {kosten})</option>)}
                </select>
              </label>
              <label className="bs-veld">
                <span>Kosten (€)</span>
                <span>€ {MAATREGELEN[w.duurzaamheidMaatregel]} (eenmalig)</span>
                <small>Eerder gekozen? Dan € 0.</small>
              </label>
            </BeslissingKaart>

            <BeslissingKaart icoon="settings" kleur="#264f4b" titel="Onderhoud & service"
              uitleg="Kies het onderhoudsniveau voor kamers en faciliteiten.">
              <label className="bs-veld">
                <span>Onderhoudsniveau</span>
                <select value={w.onderhoudsNiveau} onChange={form.zet("onderhoudsNiveau")} disabled={uitFinance}>
                  <option value="Minimaal">Minimaal (€ 50)</option>
                  <option value="Normaal">Normaal (€ 100)</option>
                  <option value="Maximaal">Maximaal (€ 200)</option>
                </select>
              </label>
            </BeslissingKaart>
          </section>
        </>
      )}

      {/* PEOPLE & EXPERIENCE: personeel en marketing (training, kanaal en doelgroep staan op Extra beslissingen) */}
      {form.tab === "people" && (
        <>
          <OnderdeelUitleg form={form} onderdeel="people" ookOp="Extra beslissingen (training, kanaal en doelgroep)" />
          <section className="bs-grid">
            <BeslissingKaart icoon="host" kleur="#7b5ea7" titel="Personeel"
              uitleg="Pas het aantal medewerkers aan. Elke extra medewerker kost € 400 per ronde en telt mee in het budget van People.">
              <label className="bs-veld">
                <span>Aantal medewerkers</span>
                <select value={w.aantalMedewerkers} onChange={form.zet("aantalMedewerkers")} disabled={uitPeople}>
                  {[1, 2, 3, 4, 5, 6].map(aantal => <option key={aantal} value={aantal}>{aantal}</option>)}
                </select>
              </label>
            </BeslissingKaart>

            <BeslissingKaart icoon="trend" kleur="#327b81" titel="Marketing"
              uitleg="Stel het marketingbudget en de focus in.">
              <label className="bs-veld">
                <span>Budget (€)</span>
                <select value={w.marketingBudget} onChange={form.zet("marketingBudget")} disabled={uitPeople}>
                  {[0, 100, 300, 600].map(budget => <option key={budget} value={budget}>€ {budget}</option>)}
                </select>
              </label>
              <label className="bs-veld">
                <span>Focus</span>
                <select value={w.marketingFocus} onChange={form.zet("marketingFocus")} disabled={uitPeople}>
                  <option value="Alle doelgroepen">Alle Doelgroepen</option>
                  <option value="Jong volwassenen">Jong volwassenen</option>
                  <option value="Ouderen">Ouderen</option>
                </select>
              </label>
            </BeslissingKaart>
          </section>
        </>
      )}

      {form.melding && (
        <p className={form.melding.fout ? "bs-melding bs-melding-fout" : "bs-melding"} role="status">
          {form.melding.tekst}
        </p>
      )}

      {/* KNOPPEN */}
      <div className="bs-acties">
        <button type="button" className="bs-knop-secundair" onClick={() => navigate("/extra-beslissingen")}>
          Extra beslissingen
          <Icoon naam="pijlRechts" grootte={16} />
        </button>
        <button type="button" className="bs-knop-secundair" onClick={() => navigate("/beslissingen/uitleg")}>
          Uitleg beslissingen
        </button>
        {form.tab !== "manager" && <OnderdeelKnoppen form={form} onderdeel={form.tab} />}
      </div>
    </Layout>
  );
}
