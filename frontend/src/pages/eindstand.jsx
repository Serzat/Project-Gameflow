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

function winnaarVan(teams, key) {
  return teams.reduce((beste, team) => (!beste || team[key] > beste[key] ? team : beste), null);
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

        {ranglijst.length > 0 && (
          <section className="es-prijzen" aria-label="Prijzen per KPI">
            <h2>Prijzen per onderdeel</h2>
            <div className="es-prijzen-rij">
              {PRIJZEN.map((prijs) => {
                const winnaar = winnaarVan(ranglijst, prijs.key);
                return (
                  <div key={prijs.key} className="es-prijs">
                    <span>{prijs.titel}</span>
                    <strong>{winnaar.naam}</strong>
                    <em>{winnaar[prijs.key]}{prijs.eenheid}</em>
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
