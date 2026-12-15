import { useState } from "react";
import { keurOnderdeelGoed, slaNotitieOp, stuurOnderdeelTerug, zetBudgetVerdeling } from "../api/teambeslissingen";
import { useSpelstatusContext } from "./spelstatus";
import { euro, LIGT_VAST, TELT_MEE } from "./teambeslissingen";
import { TEAMROLLEN, teamRolLabel } from "./teamrollen";
import "./rollentabs.css";

// Vanaf hoeveel seconden voor het einde van de ronde we waarschuwen
const LAATSTE_MINUUT = 60;

// De verdelingen die de Resort manager kan kiezen (zelfde als SimulatieBerekening.Verdelingen)
const VERDELINGEN = { "70/30": 0.7, "50/50": 0.5, "30/70": 0.3 };

// Deel van het budget voor Finance bij een verdeling (afgerond zoals in de backend)
function financeDeelBij(budget, verdeling) {
  return Math.round((budget ?? 0) * VERDELINGEN[verdeling]);
}

// Wie in het team heeft deze rol? ("" als niemand)
function naamVan(team, rol) {
  return team?.teamleden?.find((t) => t.teamRol === rol)?.naam ?? "";
}

function StatusLabel({ status }) {
  return <span className={`rt-status rt-status-${status.toLowerCase()}`}>{status}</span>;
}

// De drie tabs bovenaan: Resort manager, Finance & Operations, People & Experience.
// "form" komt uit useRolFormulier.
export function RolTabs({ form }) {
  return (
    <>
      <div className="rt-tabs" role="tablist" aria-label="Rollen in je team">
        {TEAMROLLEN.map((rol) => {
          const actief = form.tab === rol.waarde;
          const naam = naamVan(form.team, rol.waarde);
          const eigen = form.team?.mijnRol === rol.waarde;

          return (
            <button
              key={rol.waarde}
              type="button"
              role="tab"
              aria-selected={actief}
              className={actief ? "rt-tab rt-tab-actief" : "rt-tab"}
              onClick={() => form.setTab(rol.waarde)}
            >
              <span className="rt-tab-titel">
                {rol.label}
                {eigen && <span className="rt-jij">jij</span>}
              </span>
              <span className="rt-tab-onder">
                {naam || "nog niemand"}
                {rol.waarde !== "manager" && <StatusLabel status={form.status(rol.waarde)} />}
              </span>
            </button>
          );
        })}
      </div>
      <LaatsteMinuutWaarschuwing form={form} />
    </>
  );
}

// In de laatste minuut: waarschuw voor je eigen onderdelen die nog niet meetellen
function LaatsteMinuutWaarschuwing({ form }) {
  const spelstatus = useSpelstatusContext();
  if (spelstatus?.status !== "Actief" || spelstatus.seconden > LAATSTE_MINUUT) return null;

  const open = (form.team?.magBewerken ?? []).filter((o) => !TELT_MEE.includes(form.status(o)));
  if (open.length === 0) return null;

  return (
    <p className="rt-waarschuwing" role="alert">
      Nog minder dan een minuut! {open.map(teamRolLabel).join(" en ")}{" "}
      {open.length === 1 ? "is" : "zijn"} nog niet ingediend. Dien nu in, anders gelden de standaardkeuzes.
    </p>
  );
}

// Boven de velden van een onderdeel: kan ik dit invullen, en wat is de status?
export function OnderdeelUitleg({ form, onderdeel, ookOp }) {
  const naam = naamVan(form.team, onderdeel);
  const status = form.status(onderdeel);
  const reden = onderdeel === "finance" ? form.team?.financeReden : form.team?.peopleReden;

  let tekst;
  if (status === "Goedgekeurd") {
    tekst = "Dit onderdeel is goedgekeurd door de Resort manager en ligt vast voor deze ronde.";
  } else if (status === "Ingediend") {
    tekst = "Dit onderdeel is ingediend. Het ligt vast, tenzij de Resort manager het terugstuurt.";
  } else if (form.bewerkbaar(onderdeel)) {
    // Bewerkbaar maar niet mijn rol: dan ben ik de manager en ontbreekt deze rol in het team
    tekst = form.team?.mijnRol !== onderdeel
      ? `Je vult dit onderdeel in omdat niemand in je team ${teamRolLabel(onderdeel)} is.`
      : `Dit is jouw onderdeel. Je keuzes op ${ookOp} horen er ook bij.`;
  } else {
    tekst = `${naam || teamRolLabel(onderdeel)} vult dit onderdeel in. Jij kunt het alleen bekijken.`;
  }

  return (
    <>
      {status === "Teruggestuurd" && (
        <div className="rt-teruggestuurd" role="alert">
          <strong>Teruggestuurd door de Resort manager</strong>
          <p>Reden: {reden || "geen reden opgegeven"}</p>
          <p>Pas je keuzes aan en dien opnieuw in vóór het einde van de ronde, anders gelden de standaardkeuzes.</p>
        </div>
      )}
      <div className="rt-uitleg">
        <StatusLabel status={status} />
        <p>{tekst}</p>
      </div>
      <BudgetRegel team={form.team} onderdeel={onderdeel} />
      {form.team?.managerNotitie && (
        <div className="rt-notitie-lezen">
          <strong>Strategie van de Resort manager</strong>
          <p>{form.team.managerNotitie}</p>
        </div>
      )}
    </>
  );
}

// Hoeveel van het vrije budget dit onderdeel mag uitgeven (verdeling van de Resort manager),
// en hoeveel de opgeslagen keuzes al uitgeven
function BudgetRegel({ team, onderdeel }) {
  if (!team) return null;
  const deel = onderdeel === "finance" ? team.financeDeel : team.peopleDeel;
  const uitgaven = onderdeel === "finance" ? team.financeUitgaven : team.peopleUitgaven;
  const teVeel = uitgaven > deel;

  return (
    <p className={teVeel ? "rt-budget rt-budget-te-veel" : "rt-budget"}>
      Budget voor dit onderdeel: <strong>{euro(deel)}</strong> ({team.budgetVerdeling} van {euro(team.budget)}).
      {" "}Opgeslagen uitgaven: <strong>{euro(uitgaven)}</strong>.
      {teVeel && " Dat past niet meer: verlaag je uitgaven of vraag de Resort manager om een andere verdeling."}
    </p>
  );
}

// De knoppen onderaan, alleen als je het onderdeel mag invullen
export function OnderdeelKnoppen({ form, onderdeel }) {
  if (!form.bewerkbaar(onderdeel)) return null;

  return (
    <div className="bs-acties-rechts">
      <button type="button" className="bs-knop-tekst" onClick={() => form.reset(onderdeel)} disabled={form.bezig}>
        Resetten
      </button>
      <button type="button" className="bs-knop-secundair" onClick={() => form.opslaan(onderdeel)} disabled={form.bezig}>
        Opslaan als concept
      </button>
      <button type="button" className="ov-knop-primair" onClick={() => form.indienen(onderdeel)} disabled={form.bezig}>
        {form.bezig ? "BEZIG..." : "INDIENEN"}
      </button>
    </div>
  );
}

// De tab van de Resort manager: status per onderdeel, goedkeuren of terugsturen,
// en de strategische notitie. Andere rollen zien hier alleen de status en de notitie.
export function ManagerOverzicht({ form }) {
  const isManager = form.team?.mijnRol === "manager";
  const onderdelen = TEAMROLLEN.filter((r) => r.waarde !== "manager");

  const [bezig, setBezig] = useState(false);
  const [melding, setMelding] = useState(null); // { tekst, fout }
  const [terugBij, setTerugBij] = useState(null); // onderdeel waarvoor het redenveld open staat
  const [reden, setReden] = useState("");
  const [notitie, setNotitie] = useState(null); // null = nog niet gewijzigd, toon de opgeslagen notitie

  const opgeslagenNotitie = form.team?.managerNotitie ?? "";
  const notitieTekst = notitie ?? opgeslagenNotitie;

  // Voert een actie uit, haalt daarna de nieuwe stand op en toont de melding
  async function doe(actie) {
    setBezig(true);
    setMelding(null);
    try {
      const result = await actie();
      await form.herlaad();
      setMelding({ tekst: result.message, fout: false });
      return true;
    } catch (err) {
      setMelding({ tekst: err.message, fout: true });
      return false;
    } finally {
      setBezig(false);
    }
  }

  async function bevestigTerugsturen(onderdeel) {
    if (await doe(() => stuurOnderdeelTerug(onderdeel, reden))) {
      setTerugBij(null);
      setReden("");
    }
  }

  async function bewaarNotitie() {
    if (await doe(() => slaNotitieOp(notitieTekst))) setNotitie(null);
  }

  // Budgetverdeling: direct opslaan bij het kiezen (de backend controleert of alles nog past)
  const verdeling = form.team?.budgetVerdeling ?? "50/50";
  const budget = form.team?.budget ?? 0;

  return (
    <section className="rt-manager">
      <p className="rt-manager-intro">
        {isManager
          ? "Bekijk de keuzes van je team in de andere tabs. Keur een ingediend onderdeel goed of stuur het terug met een reden."
          : `${naamVan(form.team, "manager") || "De Resort manager"} houdt het overzicht over de keuzes van het team.`}
      </p>

      <ul className="rt-manager-lijst">
        {onderdelen.map((rol) => {
          const status = form.status(rol.waarde);

          return (
            <li key={rol.waarde}>
              <div className="rt-manager-rij">
                <div className="rt-manager-tekst">
                  <strong>{rol.label}</strong>
                  <span>{naamVan(form.team, rol.waarde) || "Niemand in het team: de Resort manager mag dit overnemen."}</span>
                </div>
                <StatusLabel status={status} />
                {isManager && (
                  <div className="rt-manager-knoppen">
                    {status === "Ingediend" && (
                      <button type="button" className="bs-knop-secundair" disabled={bezig}
                        onClick={() => doe(() => keurOnderdeelGoed(rol.waarde))}>
                        Goedkeuren
                      </button>
                    )}
                    {LIGT_VAST.includes(status) && terugBij !== rol.waarde && (
                      <button type="button" className="bs-knop-tekst" disabled={bezig}
                        onClick={() => { setTerugBij(rol.waarde); setReden(""); }}>
                        Terugsturen
                      </button>
                    )}
                  </div>
                )}
              </div>

              {/* Redenveld voor terugsturen */}
              {isManager && terugBij === rol.waarde && (
                <div className="rt-terugsturen">
                  <label>
                    <span>Waarom stuur je {rol.label} terug?</span>
                    <textarea value={reden} onChange={(e) => setReden(e.target.value)} maxLength={500} rows={2}
                      placeholder="Bijv. de prijs is te hoog voor onze doelgroep" />
                  </label>
                  <div className="rt-manager-knoppen">
                    <button type="button" className="bs-knop-tekst" onClick={() => setTerugBij(null)} disabled={bezig}>
                      Annuleren
                    </button>
                    <button type="button" className="ov-knop-primair" disabled={bezig || reden.trim().length < 3}
                      onClick={() => bevestigTerugsturen(rol.waarde)}>
                      TERUGSTUREN
                    </button>
                  </div>
                </div>
              )}

              {status === "Teruggestuurd" && (
                <p className="rt-manager-reden">
                  Reden: {(rol.waarde === "finance" ? form.team?.financeReden : form.team?.peopleReden) || "-"}
                </p>
              )}
            </li>
          );
        })}
      </ul>

      {/* Budgetverdeling (extra beslissing van de Resort manager) */}
      <div className="rt-notitie">
        <h2>Budgetverdeling</h2>
        <p>
          Vrij budget deze ronde: <strong>{euro(budget)}</strong>. Elk onderdeel mag alleen zijn eigen deel uitgeven.
        </p>
        {isManager ? (
          <label className="rt-verdeling">
            <span>Finance / People</span>
            <select value={verdeling} disabled={bezig}
              onChange={(e) => doe(() => zetBudgetVerdeling(e.target.value))}>
              {Object.keys(VERDELINGEN).map((v) => (
                <option key={v} value={v}>
                  {v}: Finance {euro(financeDeelBij(budget, v))} / People {euro(budget - financeDeelBij(budget, v))}
                </option>
              ))}
            </select>
          </label>
        ) : (
          <p>
            {verdeling}: Finance {euro(form.team?.financeDeel)} / People {euro(form.team?.peopleDeel)}
          </p>
        )}
        <p className="rt-teller">
          Opgeslagen uitgaven: Finance {euro(form.team?.financeUitgaven)}, People {euro(form.team?.peopleUitgaven)}
        </p>
      </div>

      {/* Strategische notitie */}
      <div className="rt-notitie">
        <h2>Strategische lijn voor deze ronde</h2>
        {isManager ? (
          <>
            <textarea value={notitieTekst} onChange={(e) => setNotitie(e.target.value)} maxLength={500} rows={3}
              placeholder="Bijv. deze ronde investeren we in duurzaamheid en houden we de prijs laag." />
            <div className="rt-manager-knoppen">
              <span className="rt-teller">{notitieTekst.length}/500</span>
              <button type="button" className="bs-knop-secundair" onClick={bewaarNotitie}
                disabled={bezig || notitieTekst === opgeslagenNotitie}>
                Notitie opslaan
              </button>
            </div>
          </>
        ) : (
          <p>{opgeslagenNotitie || "De Resort manager heeft nog geen notitie geschreven."}</p>
        )}
      </div>

      {melding && (
        <p className={melding.fout ? "bs-melding bs-melding-fout" : "bs-melding"} role="status">
          {melding.tekst}
        </p>
      )}
    </section>
  );
}
