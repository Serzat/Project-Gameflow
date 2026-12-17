import { useEffect, useState } from "react";
import { Link } from "react-router";
import Layout from "../components/layout";
import "./ranglijst.css";
import { getRanglijst } from "../api/ranglijst";
import { useSpelstatusContext } from "../components/spelstatus";

// Winst tonen als euro's, zonder centen
const euro = new Intl.NumberFormat("nl-NL", { style: "currency", currency: "EUR", maximumFractionDigits: 0 });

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

const OPTIES = [
  { key: "score", naam: "Totaalscore", eenheid: "punten" },
  { key: "behaaldeDoelen", naam: "Behaalde doelen", eenheid: "doelen" },
  { key: "bezetting", naam: "Bezettingsgraad", eenheid: "%" },
  { key: "gast", naam: "Gasttevredenheid", eenheid: "punten" },
  { key: "duurzaam", naam: "Duurzaamheid", eenheid: "punten" },
];

function hoogsteTeam(teams, veld) {
  return teams.reduce((hoogste, team) => !hoogste || team[veld] > hoogste[veld] ? team : hoogste, null);
}

// Pijltje naast de positie: gestegen (▲), gezakt (▼) of gelijk gebleven (–) sinds de vorige ronde
function PlekPijl({ vorigePlek, plek }) {
  if (!vorigePlek) return null; // ronde 1: nog niets om mee te vergelijken
  const verschil = vorigePlek - plek;
  if (verschil > 0) {
    return <span className="ranglijst-pijl ranglijst-pijl-omhoog" title={`${verschil} plek(ken) gestegen`}>▲{verschil}</span>;
  }
  if (verschil < 0) {
    return <span className="ranglijst-pijl ranglijst-pijl-omlaag" title={`${-verschil} plek(ken) gezakt`}>▼{-verschil}</span>;
  }
  return <span className="ranglijst-pijl ranglijst-pijl-gelijk" title="Zelfde plek als vorige ronde">–</span>;
}

export default function Ranglijst() {
  const spelstatus = useSpelstatusContext();
  const [sortering, setSortering] = useState("score");
  const [teams, setTeams] = useState([]);
  const [opgeslagenRonde, setRonde] = useState({ huidig: 1, totaal: 8 });
  const isSpelbegeleider = spelstatus?.isSpelbegeleider === true;
  const ronde = spelstatus?.competitieId != null
    ? { huidig: spelstatus.rondeNummer, totaal: spelstatus.totaalRondes }
    : opgeslagenRonde;
  const [melding, setMelding] = useState("Ranglijst laden…");

  // NIEUW: alleen echte scores uit de backend tonen.
  useEffect(() => {
    const controller = new AbortController();

    let timer;
    async function laden() {
      try {
        const gegevens = await getRanglijst(controller.signal);
        if (controller.signal.aborted || !Array.isArray(gegevens?.teams)) return;
        setTeams(gegevens.teams);
        setRonde({ huidig: gegevens.ronde, totaal: gegevens.aantalRondes });
        setMelding("");
      } catch (err) {
        if (!controller.signal.aborted) setMelding(err.message);
      } finally {
        if (!controller.signal.aborted) timer = setTimeout(laden, 5000);
      }
    }
    laden();
    return () => {
      clearTimeout(timer);
      controller.abort();
    };
  }, []);

  const ranglijst = [...teams].sort((a, b) => b[sortering] - a[sortering] || b.behaaldeDoelen - a.behaaldeDoelen || b.gemiddeldeKpi - a.gemiddeldeKpi || a.naam.localeCompare(b.naam));
  // De spelbegeleider heeft geen eigen team.
  const eigenTeam = isSpelbegeleider ? null : teams.find((team) => team.eigen);
  const eigenPositie = eigenTeam ? ranglijst.indexOf(eigenTeam) + 1 : 0;
  const verschil = eigenTeam ? Math.round((eigenTeam[sortering] - ranglijst[0][sortering]) * 10) / 10 : 0;
  const gekozenOptie = OPTIES.find((optie) => optie.key === sortering);
  const topBezetting = hoogsteTeam(teams, "bezetting");
  const topGast = hoogsteTeam(teams, "gast");
  const topDuurzaam = hoogsteTeam(teams, "duurzaam");

  return (
    <Layout
      menuItems={isSpelbegeleider ? HOST_MENU : TEAM_MENU}
      gebruiker={isSpelbegeleider
        ? { naam: "Spelbegeleider", rol: "Spelbegeleider" }
        : { naam: spelstatus?.teamNaam || eigenTeam?.naam || "Speler", rol: "Speler" }}
      kruimel={[`Ronde ${ronde.huidig}`, "Ranglijst"]}
    >
      <div className="ranglijst-page">
        <div className="ranglijst-heading">
          <div>
            <h1>Ranglijst</h1>
            <p>{isSpelbegeleider ? "Bekijk de prestaties van de teams in de competitie." : "Vergelijk de prestaties van jouw team met andere teams in de competitie."}</p>
          </div>
          <div className="ranglijst-ronde">
            <strong>{ronde.huidig === 0 ? "Nog niet gestart" : `Ronde ${ronde.huidig} / ${ronde.totaal}`}</strong>
          </div>
        </div>

        {spelstatus?.status === "Voltooid" && (
          <Link className="ranglijst-eindstand-knop" to="/eindstand">Alle rondes zijn gespeeld · Bekijk de eindstand met podium</Link>
        )}

        {melding && <div className="ranglijst-demo" role="status">{melding} De laatst opgehaalde stand blijft zichtbaar.</div>}

        {eigenTeam && <div className="ranglijst-stats">
          <div className="ranglijst-stat ranglijst-stat-blauw">
            <p>Jouw positie</p><strong>{eigenPositie}e plaats</strong>
          </div>
          <div className="ranglijst-stat ranglijst-stat-groen">
            <p>Jouw totaalscore</p><strong>{eigenTeam.score} punten</strong>
          </div>
          <div className="ranglijst-stat ranglijst-stat-geel">
            <p>Verschil met nr. 1 ({gekozenOptie.naam.toLowerCase()})</p>
            <strong>{verschil > 0 ? "+" : ""}{verschil} {gekozenOptie.eenheid}</strong>
          </div>
        </div>}

        <section className="ranglijst-tabel-kaart">
          <div className="ranglijst-tabel-kop">
            <div>
              <h2>Teamranglijst</h2>
              <p>Totaalscore: 60% behaalde doelen (alle levels), 40% gemiddelde KPI-score.</p>
            </div>
            <label>
              <span className="ranglijst-visueel-verborgen">Sorteer op</span>
              <select value={sortering} onChange={(event) => setSortering(event.target.value)}>
                {OPTIES.map((optie) => <option key={optie.key} value={optie.key}>{optie.naam}</option>)}
              </select>
            </label>
          </div>
          <div className="ranglijst-tabel-scroll">
            <table>
              <thead>
                <tr>
                  <th>Positie</th><th>Team</th><th>Totaalscore</th><th>Doelen</th><th>KPI-score</th><th>Winst</th><th>Bezettingsgraad</th>
                  <th>Gasttevredenheid</th><th>Duurzaamheid</th><th>Trend</th>
                </tr>
              </thead>
              <tbody>
                {ranglijst.length === 0 && <tr><td colSpan={10}>Nog geen teams in de competitie.</td></tr>}
                {ranglijst.map((team, index) => (
                  <tr key={team.resortType ?? team.naam} className={!isSpelbegeleider && team.eigen ? "ranglijst-eigen-team" : ""}>
                    <td className={index === 0 ? "ranglijst-eerste" : ""}>
                      <strong>{index + 1}</strong>
                      {sortering === "score" && <PlekPijl vorigePlek={team.vorigePlek} plek={index + 1} />}
                    </td>
                    <td><strong>{team.naam}{!isSpelbegeleider && team.eigen ? " (jouw team)" : ""}</strong></td>
                    <td><strong>{team.score}</strong></td>
                    <td>{team.behaaldeDoelen}/{team.totaalDoelen}</td><td>{team.gemiddeldeKpi}</td>
                    <td>{euro.format(team.winst ?? 0)}</td>
                    <td>{team.bezetting}%</td><td>{team.gast} / 100</td><td>{team.duurzaam} / 100</td>
                    <td className={team.trend >= 0 ? "ranglijst-positief" : "ranglijst-negatief"}>
                      {team.trend >= 0 ? "▲ +" : "▼ "}{team.trend}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>

        <div className="ranglijst-onder-kaarten">
          <section className="ranglijst-onder-kaart">
            <h2>Topprestaties</h2>
            <div className="ranglijst-prestatie"><span>Hoogste bezettingsgraad</span><strong>{topBezetting?.naam ?? "—"}</strong><strong>{topBezetting ? `${topBezetting.bezetting}%` : "—"}</strong></div>
            <div className="ranglijst-prestatie"><span>Beste gasttevredenheid</span><strong>{topGast?.naam ?? "—"}</strong><strong>{topGast ? `${topGast.gast} / 100` : "—"}</strong></div>
            <div className="ranglijst-prestatie"><span>Beste duurzaamheid</span><strong>{topDuurzaam?.naam ?? "—"}</strong><strong>{topDuurzaam ? `${topDuurzaam.duurzaam} / 100` : "—"}</strong></div>
          </section>
          {eigenTeam && <section className="ranglijst-onder-kaart ranglijst-eigen-kaart">
            <h2>Jouw team</h2>
            <h3>{eigenTeam.naam}</h3>
            <div className="ranglijst-team-stats">
              <div><span>Positie</span><strong>{eigenPositie}e</strong></div>
              <div><span>Score</span><strong>{eigenTeam.score}</strong></div>
              <div><span>Vorige ronde</span><strong>{Math.round((eigenTeam.score - eigenTeam.trend) * 10) / 10}</strong></div>
            </div>
            <p className="ranglijst-team-bericht">
              Je team is deze ronde {Math.abs(eigenTeam.trend)} punten {eigenTeam.trend >= 0 ? "gestegen" : "gedaald"}.
            </p>
          </section>}
        </div>
      </div>
    </Layout>
  );
}
