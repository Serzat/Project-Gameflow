import { useEffect, useState } from "react";
import { Link } from "react-router";
import Layout from "../components/layout";
import { getRanglijst } from "../api/ranglijst";
import { useSpelstatusContext } from "../components/spelstatus";
import "./eindstand.css";

const TEAM_MENU = [
  { label: "Overzicht", href: "/overzicht", icoon: "overzicht" },
  { label: "Beslissingen", href: "/beslissingen", icoon: "beslissingen" },
  { label: "Ranglijst", href: "/ranglijst", icoon: "ranglijst" },
  { label: "Feedback", href: "/feedback", icoon: "feedback" },
  { label: "Woordspel", href: "/woordspel", icoon: "woordspel" },
];

const HOST_MENU = [
  { label: "Startprofiel", href: "/startprofiel", icoon: "profiel" },
  { label: "Competitie", href: "/competitie", icoon: "host" },
  { label: "Spelers", href: "/host", icoon: "host" },
  { label: "Beslissingen", href: "/beslissingen-overzicht", icoon: "beslissingen" },
  { label: "Ranglijst", href: "/ranglijst", icoon: "ranglijst" },
  { label: "Woordspel", href: "/woordspel", icoon: "woordspel" },
];

// Zelfde volgorde als de ranglijst: score, dan doelen, dan KPI-score, dan naam
function sorteer(teams) {
  return [...teams].sort((a, b) =>
    b.score - a.score || b.behaaldeDoelen - a.behaaldeDoelen || b.gemiddeldeKpi - a.gemiddeldeKpi || a.naam.localeCompare(b.naam));
}

// Prijzen per KPI: welk team scoorde het hoogst op dit onderdeel?
const PRIJZEN = [
  { key: "bezetting", titel: "Beste bezetting", eenheid: "%" },
  { key: "gast", titel: "Beste gastbeleving", eenheid: " / 100" },
  { key: "duurzaam", titel: "Meest duurzaam", eenheid: " / 100" },
];

// Alle teams met de hoogste waarde. Bij een gelijke stand delen ze de prijs.
function winnaarsVan(teams, key) {
  const hoogste = Math.max(...teams.map((team) => team[key]));
  return teams.filter((team) => team[key] === hoogste);
}

// WAAROM WINT DIT TEAM?
// De score is 60% doelen + 40% gemiddelde KPI-score (zie ScoreBerekening.Totaal in de backend).
const getal = new Intl.NumberFormat("nl-NL", { maximumFractionDigits: 1 });
const euro = new Intl.NumberFormat("nl-NL", { style: "currency", currency: "EUR", maximumFractionDigits: 0 });

const doelPunten = (team) => (team.totaalDoelen > 0 ? (60 * team.behaaldeDoelen) / team.totaalDoelen : 0);
const kpiPunten = (team) => 0.4 * team.gemiddeldeKpi;

// Onderdelen waarop de winnaar de beste van alle teams kan zijn
const BESTE_IN = [
  { key: "winst", icoon: "💰", tekst: (t) => `Meeste winst in de laatste ronde: ${euro.format(t.winst)}` },
  { key: "bezetting", icoon: "🏨", tekst: (t) => `Hoogste bezettingsgraad: ${t.bezetting}%` },
  { key: "gast", icoon: "😊", tekst: (t) => `Tevredenste gasten: ${t.gast} / 100` },
  { key: "duurzaam", icoon: "🌱", tekst: (t) => `Meest duurzaam: ${t.duurzaam} / 100` },
];

function redenenVoor(winnaar, nummer2, teams) {
  const redenen = [];
  if (nummer2) {
    if (winnaar.behaaldeDoelen > nummer2.behaaldeDoelen) {
      redenen.push({ icoon: "🎯", tekst: `Meeste doelen behaald: ${winnaar.behaaldeDoelen} van ${winnaar.totaalDoelen} (${nummer2.naam} haalde er ${nummer2.behaaldeDoelen})` });
    } else if (winnaar.behaaldeDoelen === nummer2.behaaldeDoelen && winnaar.gemiddeldeKpi === nummer2.gemiddeldeKpi) {
      redenen.push({ icoon: "🤝", tekst: `Staat precies gelijk met ${nummer2.naam}. Bij een gelijke stand beslist de alfabetische volgorde.` });
    } else if (winnaar.behaaldeDoelen === nummer2.behaaldeDoelen) {
      redenen.push({ icoon: "📈", tekst: `Evenveel doelen als ${nummer2.naam}, maar een hogere KPI-score: ${getal.format(winnaar.gemiddeldeKpi)} tegen ${getal.format(nummer2.gemiddeldeKpi)}` });
    } else {
      redenen.push({ icoon: "📈", tekst: `Minder doelen dan ${nummer2.naam}, maar goedgemaakt met een veel hogere KPI-score: ${getal.format(winnaar.gemiddeldeKpi)} tegen ${getal.format(nummer2.gemiddeldeKpi)}` });
    }
  }
  // Alleen als de winnaar écht de beste is, dus hoger dan alle andere teams (niet gelijk)
  const anderen = teams.filter((t) => t !== winnaar);
  for (const onderdeel of BESTE_IN) {
    if (anderen.length > 0 && anderen.every((t) => winnaar[onderdeel.key] > t[onderdeel.key])) {
      redenen.push({ icoon: onderdeel.icoon, tekst: onderdeel.tekst(winnaar) });
    }
  }
  if (nummer2 && winnaar.score > nummer2.score) {
    redenen.push({ icoon: "🥇", tekst: `Voorsprong op nummer 2: ${getal.format(winnaar.score - nummer2.score)} punten` });
  }
  return redenen;
}

function WaaromGewonnen({ ranglijst, afgelopen }) {
  const [winnaar, nummer2] = ranglijst;
  const doelen = doelPunten(winnaar);
  const kpi = kpiPunten(winnaar);
  return (
    <section className="es-waarom" aria-label={`Waarom wint ${winnaar.naam}`}>
      <h2>{afgelopen ? `Waarom wint ${winnaar.naam}?` : `Waarom staat ${winnaar.naam} bovenaan?`}</h2>

      <div className="es-opbouw">
        <div className="es-opbouw-balk" aria-hidden="true">
          <div className="es-opbouw-doelen" style={{ width: `${doelen}%` }} />
          <div className="es-opbouw-kpi" style={{ width: `${kpi}%` }} />
        </div>
        <div className="es-opbouw-uitleg">
          <span><i className="es-bol es-bol-doelen" />Doelen: {getal.format(doelen)} van 60 punten</span>
          <span><i className="es-bol es-bol-kpi" />KPI-score: {getal.format(kpi)} van 40 punten</span>
          <strong>Totaal: {getal.format(winnaar.score)} punten</strong>
        </div>
      </div>

      <ul className="es-redenen">
        {redenenVoor(winnaar, nummer2, ranglijst).map((reden) => (
          <li key={reden.tekst}>
            <span aria-hidden="true">{reden.icoon}</span>
            {reden.tekst}
          </li>
        ))}
      </ul>

      <p className="es-formule">De score bestaat voor 60% uit behaalde doelen en voor 40% uit de gemiddelde KPI-score over alle rondes.</p>
    </section>
  );
}

// Confetti-stukjes: plek, kleur en vertraging volgen uit het nummer, zodat het er elke keer hetzelfde uitziet
const CONFETTI_KLEUREN = ["#d9a441", "#e58a24", "#264f4b", "#9fb3b0", "#c08a5b"];

function Confetti() {
  return (
    <div className="es-confetti" aria-hidden="true">
      {Array.from({ length: 30 }, (_, i) => (
        <span
          key={i}
          style={{
            left: `${(i * 37) % 100}%`,
            background: CONFETTI_KLEUREN[i % CONFETTI_KLEUREN.length],
            animationDelay: `${1.4 + (i % 10) * 0.15}s`,
          }}
        />
      ))}
    </div>
  );
}

// Eén blok op het podium
function PodiumPlek({ team, plek, isSpelbegeleider }) {
  if (!team) return <div className={`es-plek es-plek-${plek} es-plek-leeg`} />;
  return (
    <div className={`es-plek es-plek-${plek}${!isSpelbegeleider && team.eigen ? " es-plek-eigen" : ""}`}>
      <div className="es-team">
        {plek === 1 && <span className="es-kroon" aria-hidden="true">👑</span>}
        <span className="es-medaille">{plek}</span>
        <strong>{team.naam}</strong>
        <span>{team.score} punten</span>
        {!isSpelbegeleider && team.eigen && <em>Jouw team</em>}
      </div>
      <div className="es-blok">{plek}</div>
    </div>
  );
}

export default function Eindstand() {
  const spelstatus = useSpelstatusContext();
  const isSpelbegeleider = spelstatus?.isSpelbegeleider === true;
  const afgelopen = spelstatus?.status === "Voltooid";
  const [teams, setTeams] = useState([]);
  const [melding, setMelding] = useState("Eindstand laden…");

  useEffect(() => {
    const controller = new AbortController();
    getRanglijst(controller.signal)
      .then((gegevens) => {
        setTeams(Array.isArray(gegevens?.teams) ? gegevens.teams : []);
        setMelding("");
      })
      .catch((err) => {
        if (err.name !== "AbortError") setMelding(err.message);
      });
    return () => controller.abort();
  }, []);

  const ranglijst = sorteer(teams);
  const [eerste, tweede, derde] = ranglijst;
  const rest = ranglijst.slice(3);

  // Persoonlijke regel voor het eigen team, bijvoorbeeld "Jullie zijn 2e geworden!"
  const eigenPlek = ranglijst.findIndex((team) => team.eigen) + 1;
  let eigenTekst = "";
  if (!isSpelbegeleider && eigenPlek > 0) {
    if (!afgelopen) eigenTekst = `Jullie staan nu ${eigenPlek}e.`;
    else if (eigenPlek === 1) eigenTekst = "Gefeliciteerd, jullie hebben gewonnen!";
    else eigenTekst = `Jullie zijn ${eigenPlek}e geworden!`;
  }

  return (
    <Layout
      menuItems={isSpelbegeleider ? HOST_MENU : TEAM_MENU}
      gebruiker={isSpelbegeleider
        ? { naam: "Spelbegeleider", rol: "Spelbegeleider" }
        : { naam: spelstatus?.teamNaam || "Speler", rol: "Speler" }}
      kruimel={["Eindstand"]}
    >
      <div className="es-pagina">
        {afgelopen && ranglijst.length > 0 && <Confetti />}
        <div className="es-kop">
          <span className="es-tag">{afgelopen ? "Competitie afgelopen" : "Tussenstand"}</span>
          <h1>{afgelopen && eerste ? `${eerste.naam} wint!` : "Eindstand"}</h1>
          <p>
            {afgelopen
              ? "Alle rondes zijn gespeeld. Dit is de definitieve stand."
              : "Het spel is nog bezig. De eindstand staat vast na de laatste ronde."}
          </p>
        </div>

        {eigenTekst && <p className="es-eigen-tekst">{eigenTekst}</p>}

        {melding && <div className="es-melding" role="status">{melding}</div>}

        {ranglijst.length > 0 && (
          <div className="es-podium" aria-label="Podium met de top 3">
            <PodiumPlek team={tweede} plek={2} isSpelbegeleider={isSpelbegeleider} />
            <PodiumPlek team={eerste} plek={1} isSpelbegeleider={isSpelbegeleider} />
            <PodiumPlek team={derde} plek={3} isSpelbegeleider={isSpelbegeleider} />
          </div>
        )}

        {rest.length > 0 && (
          <ol className="es-rest" start={4}>
            {rest.map((team) => (
              <li key={team.resortType ?? team.naam} className={!isSpelbegeleider && team.eigen ? "es-rest-eigen" : ""}>
                <span>{team.naam}{!isSpelbegeleider && team.eigen ? " (jouw team)" : ""}</span>
                <strong>{team.score} punten</strong>
              </li>
            ))}
          </ol>
        )}

        {ranglijst.length > 0 && <WaaromGewonnen ranglijst={ranglijst} afgelopen={afgelopen} />}

        {ranglijst.length > 0 && (
          <section className="es-prijzen" aria-label="Prijzen per KPI">
            <h2>Prijzen per onderdeel</h2>
            <div className="es-prijzen-rij">
              {PRIJZEN.map((prijs) => {
                const winnaars = winnaarsVan(ranglijst, prijs.key);
                const gedeeld = winnaars.length > 1;
                return (
                  <div key={prijs.key} className="es-prijs">
                    <span>{prijs.titel}</span>
                    <strong>{gedeeld ? "Gedeeld" : winnaars[0].naam}</strong>
                    <em>
                      {winnaars[0][prijs.key]}{prijs.eenheid}
                      {gedeeld && ` · ${winnaars.map((team) => team.naam).join(", ")}`}
                    </em>
                  </div>
                );
              })}
            </div>
          </section>
        )}

        <div className="es-links">
          <Link className="es-terug" to="/ranglijst">Bekijk de volledige ranglijst</Link>
          {afgelopen && !isSpelbegeleider && spelstatus?.teamId && (
            <Link
              className="es-terug"
              to={`/feedback?competitie=${spelstatus.competitieId}&team=${spelstatus.teamId}&ronde=${spelstatus.rondeNummer}`}
            >
              Feedback van de laatste ronde
            </Link>
          )}
        </div>
      </div>
    </Layout>
  );
}
