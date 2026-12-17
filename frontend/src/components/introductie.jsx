import { useEffect, useRef, useState } from "react";
import { getMe } from "../api/auth";
import { getStartprofiel } from "../api/startprofielen";
import { getTeams } from "../api/teams";
import { RESORT_NAMEN } from "./resorts";
import { RESORT_INFO, STANDAARD_INFO } from "./resortinfo";
import { TEAMROLLEN } from "./teamrollen";
import ResortSfeer from "./resortsfeer";
import "./introductie.css";

const euro = new Intl.NumberFormat("nl-NL", { style: "currency", currency: "EUR", maximumFractionDigits: 0 });

// Onthouden dat je de uitleg al hebt gezien (per competitie).
// Lukt opslaan niet (bijv. in een privévenster), dan zie je de uitleg gewoon opnieuw.
function alGezien(sleutel) {
  try {
    return localStorage.getItem(sleutel) === "ja";
  } catch {
    return false;
  }
}
function onthoud(sleutel) {
  try {
    localStorage.setItem(sleutel, "ja");
  } catch {
    // Niet erg: dan komt de uitleg de volgende keer opnieuw
  }
}

// De stappen van de uitleg. Elke stap heeft een korte naam (voor bovenin) en de inhoud.
function maakStappen({ resortNaam, info, profiel, ikRol, bezetteRollen, totaalRondes }) {
  return [
    {
      naam: "Welkom",
      inhoud: (
        <>
          <span className="intro-groot-icoon" aria-hidden="true">{info.icoon}</span>
          <h2>Welkom in {profiel?.locatie ?? "jullie resort"}!</h2>
          <p className="intro-tekst">
            Jullie runnen het <strong>{resortNaam}</strong>. {info.sfeer}
          </p>
          <p className="intro-klein">Klik op Volgende of gebruik de pijltjestoetsen.</p>
        </>
      ),
    },
    {
      naam: "Jullie start",
      inhoud: (
        <>
          <h2>Hier beginnen jullie mee</h2>
          {profiel ? (
            <div className="intro-cijfers">
              <div><span>Budget</span><strong>{euro.format(profiel.startbudget)}</strong></div>
              <div><span>Kamers</span><strong>{profiel.aantalKamers}</strong></div>
              <div><span>Personeel</span><strong>{profiel.aantalMedewerkers}</strong></div>
              <div><span>Bezetting</span><strong>{profiel.bezettingsgraad}%</strong></div>
              <div><span>Kamerprijs</span><strong>{euro.format(profiel.kamerprijs)}</strong></div>
              <div><span>Gasttevredenheid</span><strong>{profiel.gasttevredenheid}/100</strong></div>
            </div>
          ) : (
            <p className="intro-tekst">Startgegevens laden…</p>
          )}
          <p className="intro-klein">Iedere medewerker kan 3 kamers bedienen. Houd daar rekening mee!</p>
        </>
      ),
    },
    {
      naam: "Kansen",
      inhoud: (
        <>
          <h2>Kansen en gevaren</h2>
          <p className="intro-tekst">Elke ronde kan er iets gebeuren. Dit raakt jullie resort het meest:</p>
          <ul className="intro-lijst">
            {info.kansen.map((kans) => <li key={kans} className="intro-kans">{kans}</li>)}
            {info.gevaren.map((gevaar) => <li key={gevaar} className="intro-gevaar">{gevaar}</li>)}
          </ul>
        </>
      ),
    },
    {
      naam: "Jullie team",
      inhoud: (
        <>
          <h2>Jullie team</h2>
          <p className="intro-tekst">Elk teamlid heeft een eigen rol. Samen nemen jullie elke ronde de beslissingen.</p>
          <div className="intro-rollen">
            {TEAMROLLEN.map((rol) => {
              const jij = rol.waarde === ikRol;
              const bezet = jij || bezetteRollen.includes(rol.waarde);
              return (
                <div key={rol.waarde} className={`intro-rol${jij ? " intro-rol-jij" : ""}`}>
                  <strong>{rol.label}</strong>
                  <span>{rol.uitleg}</span>
                  <em>{jij ? "Dit ben jij" : bezet ? "✓ Bezet" : "Nog vrij"}</em>
                </div>
              );
            })}
          </div>
        </>
      ),
    },
    {
      naam: "Zo win je",
      inhoud: (
        <>
          <h2>Zo win je het spel</h2>
          <ul className="intro-lijst intro-lijst-uitleg">
            <li><strong>60%</strong> van je score: doelen behalen</li>
            <li><strong>40%</strong>: je gemiddelde KPI-score over alle rondes</li>
            <li><strong>{totaalRondes} rondes</strong>, met in elke ronde nieuwe beslissingen</li>
            <li>Na de laatste ronde staat de winnaar op het <strong>podium</strong> 🏆</li>
          </ul>
        </>
      ),
    },
    {
      naam: "Klaar",
      inhoud: (
        <>
          <span className="intro-groot-icoon" aria-hidden="true">🚀</span>
          <h2>Jullie zijn er klaar voor!</h2>
          <p className="intro-tekst">
            Zodra de spelbegeleider ronde 1 start, tellen we samen af. Speel ondertussen Strandsprint hieronder.
          </p>
        </>
      ),
    },
  ];
}

// Live balk: hoeveel teamleden hebben zich al aangemeld, en welke rollen zijn bezet?
// Komt er iemand bij, dan licht de balk even op.
function TeamAanwezig({ mijnTeam, ikRol }) {
  const aantal = mijnTeam?.aantalSpelers ?? 0;
  const maximum = mijnTeam?.maximum ?? TEAMROLLEN.length;
  const vorigAantal = useRef(aantal);
  const [nieuw, setNieuw] = useState(false);

  useEffect(() => {
    if (aantal > vorigAantal.current) {
      setNieuw(true);
      const timer = setTimeout(() => setNieuw(false), 1500);
      vorigAantal.current = aantal;
      return () => clearTimeout(timer);
    }
    vorigAantal.current = aantal;
  }, [aantal]);

  if (!mijnTeam) return null;
  const compleet = aantal >= maximum;

  return (
    <div className={`team-aanwezig${nieuw ? " team-aanwezig-nieuw" : ""}${compleet ? " team-aanwezig-compleet" : ""}`} role="status">
      <span className="team-aanwezig-tekst">
        {compleet ? "✓ Jullie team is compleet!" : `${aantal} van ${maximum} teamleden hebben zich aangemeld`}
      </span>
      <div className="team-aanwezig-rollen">
        {TEAMROLLEN.map((rol) => {
          const bezet = rol.waarde === ikRol || mijnTeam.bezetteRollen.includes(rol.waarde);
          return (
            <span key={rol.waarde} className={bezet ? "bezet" : ""} title={bezet ? `${rol.label}: bezet` : `${rol.label}: nog vrij`}>
              {rol.label}{rol.waarde === ikRol ? " (jij)" : ""}
            </span>
          );
        })}
      </div>
    </div>
  );
}

// Introductie op het wachtscherm: een korte uitleg in stappen over je eigen resort, je startcijfers,
// kansen en gevaren, je rol in het team en hoe je wint.
export default function Introductie({ competitieId, totaalRondes }) {
  const sleutel = `gameflow-introductie-${competitieId ?? "geen"}`;
  const [open, setOpen] = useState(() => !alGezien(sleutel));
  const [stap, setStap] = useState(0);
  const [ik, setIk] = useState(null);
  const [profiel, setProfiel] = useState(null);
  const [mijnTeam, setMijnTeam] = useState(null);
  const bezetteRollen = mijnTeam?.bezetteRollen ?? [];

  // Wie ben ik, welk resort heb ik, en met welk startprofiel beginnen we?
  useEffect(() => {
    const controller = new AbortController();
    async function laden() {
      try {
        const account = await getMe();
        if (controller.signal.aborted) return;
        setIk(account);
        if (!account.team) return;
        setProfiel(await getStartprofiel(account.team, controller.signal));
      } catch {
        // Lukt het laden niet, dan laten we de stappen zien met wat we wel hebben
      }
    }
    laden();
    return () => controller.abort();
  }, []);

  // Live: elke 5 seconden kijken wie er al in ons team zit
  const team = ik?.team;
  useEffect(() => {
    if (!team) return;
    const controller = new AbortController();
    async function verversen() {
      try {
        const teams = await getTeams(controller.signal);
        setMijnTeam(teams.find((t) => t.resortType === team) ?? null);
      } catch {
        // Even geen verbinding: bij de volgende keer opnieuw proberen
      }
    }
    verversen();
    const timer = setInterval(verversen, 5000);
    return () => {
      clearInterval(timer);
      controller.abort();
    };
  }, [team]);

  const stappen = maakStappen({
    resortNaam: RESORT_NAMEN[ik?.team] ?? "resort",
    info: RESORT_INFO[ik?.team] ?? STANDAARD_INFO,
    profiel,
    ikRol: ik?.teamRol,
    bezetteRollen,
    totaalRondes: totaalRondes || 8,
  });
  const laatste = stap === stappen.length - 1;

  function sluiten() {
    onthoud(sleutel);
    setOpen(false);
  }

  // Bladeren met de pijltjestoetsen
  useEffect(() => {
    if (!open) return;
    function toets(event) {
      if (event.key === "ArrowRight") setStap((s) => Math.min(s + 1, stappen.length - 1));
      if (event.key === "ArrowLeft") setStap((s) => Math.max(s - 1, 0));
    }
    window.addEventListener("keydown", toets);
    return () => window.removeEventListener("keydown", toets);
  }, [open, stappen.length]);

  // Zonder gekozen resort is er nog niets uit te leggen
  if (!ik?.team) return null;

  const kleur = (RESORT_INFO[ik.team] ?? STANDAARD_INFO).kleur;

  if (!open) {
    return (
      <>
        <ResortSfeer resort={ik.team} />
        <TeamAanwezig mijnTeam={mijnTeam} ikRol={ik.teamRol} />
        <button type="button" className="intro-opnieuw" onClick={() => { setStap(0); setOpen(true); }}>
          Uitleg over jullie resort opnieuw bekijken
        </button>
      </>
    );
  }

  return (
    <>
      <ResortSfeer resort={ik.team} />
      <TeamAanwezig mijnTeam={mijnTeam} ikRol={ik.teamRol} />
      <section className="intro" style={{ "--resort-kleur": kleur }} aria-label="Uitleg over jullie resort">
        <div className="intro-kop">
          <span className="intro-tag">Uitleg · stap {stap + 1} van {stappen.length}</span>
          <button type="button" className="intro-overslaan" onClick={sluiten}>Overslaan</button>
        </div>

        <div className="intro-balk" aria-hidden="true">
          <div style={{ width: `${((stap + 1) / stappen.length) * 100}%` }} />
        </div>

        {/* key: bij elke nieuwe stap speelt de in-animatie opnieuw */}
        <div key={stap} className="intro-stap" aria-live="polite">
          {stappen[stap].inhoud}
        </div>

        <div className="intro-punten">
          {stappen.map((s, index) => (
            <button
              key={s.naam}
              type="button"
              className={index === stap ? "actief" : ""}
              onClick={() => setStap(index)}
              aria-label={`Stap ${index + 1}: ${s.naam}`}
              aria-current={index === stap ? "step" : undefined}
            />
          ))}
        </div>

        <div className="intro-knoppen">
          <button type="button" onClick={() => setStap(stap - 1)} disabled={stap === 0}>← Vorige</button>
          {laatste
            ? <button type="button" className="intro-hoofdknop" onClick={sluiten}>Begrepen!</button>
            : <button type="button" className="intro-hoofdknop" onClick={() => setStap(stap + 1)}>Volgende →</button>}
        </div>
      </section>
    </>
  );
}
