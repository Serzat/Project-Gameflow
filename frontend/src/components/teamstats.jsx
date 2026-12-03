import { RESORT_NAMEN } from "./resorts";

// De drie kaarten met teamgegevens bovenaan de beslissingenpagina's.
// "overzicht" is het antwoord van GET /api/overzicht.

export default function TeamStats({ overzicht }) {
  const { team, kpis } = overzicht;

  // Zoek de waarde van één KPI, bijv. "bezettingsgraad"
  const kpi = (key) => Math.round(kpis.find((k) => k.key === key)?.waarde ?? 0);

  return (
    <div className="stats-container">
      <h2>{RESORT_NAMEN[team.resortType] ?? team.resortType}</h2>
      <div className="card-container-stats">
        <div className="stats-cards" data-card="1">
          <p><span>Speler:</span> <span>{team.speler}</span></p>
          <p><span>Resort:</span> <span>{RESORT_NAMEN[team.resortType] ?? team.resortType}</span></p>
          <p><span>Locatie:</span> <span>{team.locatie}</span></p>
        </div>
        <div className="stats-cards" data-card="2">
          <p><span>Huidig budget:</span> <span>€ {team.budget.toLocaleString("nl-NL")}</span></p>
          <p><span>Aantal kamers:</span> <span>{team.aantalKamers}</span></p>
          <p><span>Aantal medewerkers:</span> <span>{team.aantalMedewerkers}</span></p>
        </div>
        <div className="stats-cards" data-card="3">
          <p><span>Bezettingsgraad:</span> {kpi("bezettingsgraad")}%</p>
          <p><span>Gasttevredenheid:</span> {kpi("gasttevredenheid")}/100</p>
          <p><span>Duurzaamheidsscore:</span> {kpi("duurzaamheidsscore")}/100</p>
        </div>
      </div>
    </div>
  );
}