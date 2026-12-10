import Icoon from "./icoon";
import { RESORT_NAMEN } from "./resorts";

// De resortkaart bovenaan de beslissingenpagina's, in dezelfde stijl als op het overzicht.
// "overzicht" is het antwoord van GET /api/overzicht.
// Gebruikt de ov-klassen uit overzicht.css.

const RESORT_ICONEN = { beach: "zon", winter: "sneeuw", cruise: "anker", city: "stad" };

const euro = new Intl.NumberFormat("nl-NL", {
  style: "currency",
  currency: "EUR",
  maximumFractionDigits: 0,
});

export default function TeamStats({ overzicht }) {
  const { team, kpis } = overzicht;
  const naam = RESORT_NAMEN[team.resortType] ?? team.resortType;

  // Zoek de waarde van één KPI, bijv. "bezettingsgraad"
  const kpi = (key) => Math.round(kpis.find((k) => k.key === key)?.waarde ?? 0);

  return (
    <section className="ov-resort">
      <div className="ov-resort-foto" />

      <div className="ov-resort-info">
        <span className="ov-type">
          <Icoon naam={RESORT_ICONEN[team.resortType] ?? "zon"} grootte={12} />
          {naam}
        </span>
        <h2>{naam} {team.locatie}</h2>
        <span className="ov-team">{team.speler}</span>
        <div className="ov-resort-meta">
          <span>
            <Icoon naam="bed" grootte={13} />
            Bezetting {kpi("bezettingsgraad")}%
          </span>
          <span>
            <Icoon naam="ster" grootte={13} />
            Gasten {kpi("gasttevredenheid")}/100
          </span>
          <span>
            <Icoon naam="blad" grootte={13} />
            Duurzaamheid {kpi("duurzaamheidsscore")}/100
          </span>
        </div>
      </div>

      <div className="ov-resort-stats">
        <div className="ov-stat">
          <span className="ov-stat-label">BUDGET</span>
          <span className="ov-stat-waarde">{euro.format(team.budget)}</span>
        </div>
        <div className="ov-stat">
          <span className="ov-stat-label">KAMERS</span>
          <span className="ov-stat-waarde">{team.aantalKamers}</span>
        </div>
        <div className="ov-stat">
          <span className="ov-stat-label">MEDEWERKERS</span>
          <span className="ov-stat-waarde">{team.aantalMedewerkers}</span>
        </div>
      </div>
    </section>
  );
}
