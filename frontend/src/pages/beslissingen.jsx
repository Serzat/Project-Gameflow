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

  // Tabs per rol, de keuzes van het team en opslaan/indienen per onderdeel
  const w = form.waarden;
  const uitFinance = !form.bewerkbaar("finance");
  const uitPeople = !form.bewerkbaar("people");

  // NIEUW: toegestane kamerprijzen zijn afhankelijk van het startprofiel.
  const standaard = overzicht?.team.richtprijs != null;
  const kamers = overzicht?.team.aantalKamers ?? 5;
  const laatste = overzicht && (form.team?.ronde ?? overzicht.ronde.huidig) >= overzicht.ronde.totaal;
  const ploeg = form.team?.beginMedewerkers ?? overzicht?.team.aantalMedewerkers ?? 2;
  const nieuwAantal = Number(w.aantalMedewerkers);
  const verschil = nieuwAantal - ploeg;
  const volgendeKamers = kamers + Number(w.extraKamers);
  const maximum = Math.min(100, Math.floor(200 * nieuwAantal / volgendeKamers));
  const maxExtra = laatste ? 0 : Math.max(0, Math.min(2, 10 - kamers));
  const effecten = { "Geen": [0,0], "Slimme aansturing en verlichting": [5,15], "Ventilatie en waterbesparing": [8,25], "Isolatie": [12,40], "Zonnepanelen installeren": [15,60] };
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

      {overzicht?.team.richtprijs != null && (
        <div className="bs-melding">
          <strong>Standaard</strong>
          <p>Geen actieve keuze betekent verlies, maximaal 15% bezetting (lager bij uitbreiding of één medewerker), nul rondepunten en geen nieuwe doelen. Alleen het standaardformulier indienen telt niet.</p>
          <p>Bij dezelfde personeelsbezetting, hetzelfde marketingbudget en gastenprogramma en een nettoprijs binnen € 2 van eerdere keuzes daalt de vraag vanaf de derde keer met 6, 12 en daarna 18 punten. In die rondes kun je geen nieuwe doelen halen. Voor het eindklassement heb je drie verschillende aanpakken en een positieve totaalscore nodig.</p>
        </div>
      )}
      <RolTabs form={form} />

      {form.tab === "manager" && <ManagerOverzicht form={form} />}

      {/* FINANCE & OPERATIONS: prijs, investering, duurzaamheid, onderhoud (korting staat op Extra beslissingen) */}
      {form.tab === "finance" && (
        <>
          <OnderdeelUitleg form={form} onderdeel="finance" ookOp="Extra beslissingen (korting)" />
          <section className="bs-grid">
            <BeslissingKaart icoon="tag" kleur="#e0822a" titel="Kamerprijs"
              uitleg={overzicht?.team.richtprijs != null
                ? `Richtprijs op basis van de vraag is € ${overzicht.team.richtprijs} vóór events. De prijs na korting bepaalt de vraag.`
                : "Bepaal de gemiddelde prijs per kamer per nacht."}>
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
              uitleg="Een nieuwe maatregel geeft eenmalig punten en verlaagt vanaf deze ronde de energiekosten. Dezelfde maatregel telt één keer.">
              <label className="bs-veld">
                <span>Maatregel</span>
                <select value={w.duurzaamheidMaatregel} onChange={form.zet("duurzaamheidMaatregel")} disabled={uitFinance}>
                  {Object.entries(MAATREGELEN).map(([naam, kosten]) => <option key={naam} value={naam}>{naam} (€ {kosten})</option>)}
                </select>
              </label>
              <label className="bs-veld">
                <span>Kosten (€)</span>
                <span>€ {MAATREGELEN[w.duurzaamheidMaatregel]} (eenmalig)</span>
                <small>+{effecten[w.duurzaamheidMaatregel]?.[0]} duurzaamheid · € {effecten[w.duurzaamheidMaatregel]?.[1]} besparing per ronde</small>
                <small>Eerder gekozen? Dan € 0.</small>
              </label>
            </BeslissingKaart>

            {standaard && <BeslissingKaart icoon="sleutel" kleur="#264f4b" titel="Kamers uitbreiden"
              uitleg={laatste ? "In de laatste ronde kun je niet meer bouwen." : "Extra kamers trekken zelf geen gasten aan. Betaal nu € 600 per kamer. Vanaf de volgende ronde kost elke extra kamer € 100 per ronde. Eén medewerker bedient maximaal twee kamers."}>
              <label className="bs-veld">
                <span>Extra kamers (maximaal 10 in totaal)</span>
                <select value={w.extraKamers} onChange={form.zet("extraKamers")} disabled={uitFinance || !maxExtra}>
                  {[0, 1, 2].filter(n => n <= maxExtra).map(n => <option key={n} value={n}>{n} extra (€ {n * 600})</option>)}
                </select>
              </label>
              <div className="bs-veld">
                <span>Nu {kamers} kamers{!laatste && ` · Volgende ronde ${kamers + Number(w.extraKamers)}`}</span>
                <small>Voor volledige bezetting heb je dan minimaal {Math.ceil(volgendeKamers / 2)} medewerkers nodig.</small>
              </div>
            </BeslissingKaart>}

            <BeslissingKaart icoon="settings" kleur="#264f4b" titel="Onderhoud & service"
              uitleg={standaard ? "Minimaal verlaagt de gasttevredenheid met 5. Maximaal geeft +3, vanaf 75 tevredenheid nog +1." : "Kies het onderhoudsniveau voor kamers en faciliteiten."}>
              <label className="bs-veld">
                <span>Onderhoudsniveau</span>
                <select value={w.onderhoudsNiveau} onChange={form.zet("onderhoudsNiveau")} disabled={uitFinance}>
                  <option value="Minimaal">Minimaal (€ 50)</option>
                  <option value="Normaal">Normaal (€ {standaard ? 150 : 100})</option>
                  <option value="Maximaal">Maximaal (€ {standaard ? 350 : 200})</option>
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
              uitleg={standaard ? (laatste ? "Laatste ronde. De huidige ploeg blijft in dienst." : "Wijzigingen gaan volgende ronde in. Werving kost nu € 150 per persoon. Ontslag kost nu 5 punten personeelstevredenheid per persoon.") : "Pas het aantal medewerkers aan."}>
              <label className="bs-veld">
                <span>{standaard ? `Nu in dienst: ${ploeg} · € ${400 * ploeg} loon` : "Aantal medewerkers"}</span>
                <select value={w.aantalMedewerkers} onChange={form.zet("aantalMedewerkers")} disabled={uitPeople || (standaard && laatste)}>
                  {standaard ? [-2, -1, 0, 1, 2].filter(n => ploeg + n >= 1 && ploeg + n <= 6).map(n =>
                    <option key={n} value={ploeg + n}>{n === 0 ? "Geen wijzigingen" :
                      `${Math.abs(n)} medewerker${Math.abs(n) === 1 ? "" : "s"} ${n > 0 ? "aannemen" : "ontslaan"}`}</option>
                  ) : [1, 2, 3, 4, 5, 6].map(aantal => <option key={aantal} value={aantal}>{aantal}</option>)}
                </select>
              </label>
              {standaard && !laatste && <div className="bs-veld" aria-live="polite">
                <span>Volgende ronde: {nieuwAantal} medewerkers · € {400 * nieuwAantal} loon</span>
                <small>{verschil > 0 ? `Nu € ${verschil * 150} wervingskosten` : verschil < 0 ? `Nu ${verschil * 5} personeelstevredenheid` : "Geen wervingskosten of ontslag"}</small>
                <small>Bij {volgendeKamers} kamers is maximaal {maximum}% bezetting mogelijk. Eén medewerker bedient twee kamers. De werkdruk hangt af van de boekingen.</small>
              </div>}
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
