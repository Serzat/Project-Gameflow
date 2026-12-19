import { useEffect, useState } from "react";
import Layout from "../components/layout";
import Icoon from "../components/icoon";
import { getOverzicht } from "../api/overzicht";
import "./overzicht.css";
import { useSpelstatusContext } from "../components/spelstatus";

// Menu voor teams (spelers)
const TEAM_MENU = [
  { label: "Overzicht", href: "/overzicht", icoon: "overzicht" },
  { label: "Beslissingen", href: "/beslissingen", icoon: "beslissingen" },
  { label: "Ranglijst", href: "/ranglijst", icoon: "ranglijst" },
  { label: "Feedback", href: "/feedback", icoon: "feedback" },
  { label: "Woordspel", href: "/woordspel", icoon: "woordspel" },
];

// VASTE GEGEVENS VOOR DE WEERGAVE
// De cijfers zelf komen uit de backend (GET /api/overzicht).

const RESORT_TYPES = {
  beach: { label: "Beach resort", icoon: "zon" },
  winter: { label: "Winter resort", icoon: "sneeuw" },
  cruise: { label: "Cruise resort", icoon: "anker" },
  city: { label: "City resort", icoon: "stad" },
};

const euro = new Intl.NumberFormat("nl-NL", {
  style: "currency",
  currency: "EUR",
  maximumFractionDigits: 0,
});

const getal = new Intl.NumberFormat("nl-NL", { maximumFractionDigits: 1 });

// Hoe elke KPI eruitziet. De naam (bijv. "bezettingsgraad") is de key uit de backend.
// formaat: hoe de waarde wordt getoond
// balk:    hoe vol het balkje is (0 t/m 100)
// uitleg:  korte uitleg voor de speler, zichtbaar via het i-icoontje
const KPI_META = {
  bezettingsgraad: {
    label: "Bezettingsgraad", kleur: "#327b81", icoon: "bed",
    uitleg: "Hoeveel procent van je kamers bezet is. Prijs, marketing en tevreden gasten beïnvloeden de vraag. Extra kamers bieden ruimte maar trekken zelf geen gasten aan. Je personeel bepaalt het maximum: in Standaard bedient één medewerker maximaal 2 kamers, in Custom 3.",
    formaat: (w) => `${getal.format(w)}%`,
    balk: (w) => w,
  },
  kamerprijs: {
    label: "Gem. kamerprijs", kleur: "#5c8f6b", icoon: "tag",
    uitleg: "Wat een gast per nacht betaalt. Boven de marktprijs komen er minder gasten en worden ze minder tevreden; eronder trek je meer gasten maar verdien je minder per nacht.",
    formaat: (w) => euro.format(w),
    balk: (w) => (w / 300) * 100,
  },
  winst: {
    label: "Winst & cashflow", kleur: "#e58a24", icoon: "trend",
    uitleg: "Omzet min kosten van deze ronde. Omzet = bezette kamernachten × kamerprijs (plus extra omzet van investeringen). Kosten zijn o.a. personeel (€ 400 p.p.), kamers (€ 100 per kamer), € 10 per nacht, energie, marketing en je andere keuzes.",
    formaat: (w) => euro.format(w),
    balk: (w, team) => (team.budget > 0 ? (w / team.budget) * 100 : 0),
  },
  gasttevredenheid: {
    label: "Gasttevredenheid", kleur: "#d4654f", icoon: "ster", eenheid: "/100",
    uitleg: "Hoe blij je gasten zijn (0–100). Stijgt door onderhoud, nieuwe investeringen, genoeg personeel en een prijs onder de markt. Daalt als je resort overvol is (boven 95%). Blije gasten zorgen weer voor meer boekingen.",
    formaat: (w) => getal.format(w),
    balk: (w) => w,
  },
  personeelstevredenheid: {
    label: "Personeelstevredenheid", kleur: "#8a6fb0", icoon: "host", eenheid: "/100",
    uitleg: "Hoe blij je medewerkers zijn (0–100). Training en een lage werkdruk (weinig geboekte kamernachten per medewerker) helpen. Elke ontslagen medewerker kost 5 punten.",
    formaat: (w) => getal.format(w),
    balk: (w) => w,
  },
  duurzaamheidsscore: {
    label: "Duurzaamheidsscore", kleur: "#6b9a5b", icoon: "blad", eenheid: "/100",
    uitleg: "Hoe groen je resort is (0–100). Stijgt eenmalig bij elke nieuwe duurzaamheidsmaatregel en elke ronde met een groen energiecontract.",
    formaat: (w) => getal.format(w),
    balk: (w) => w,
  },
  marktaandeel: {
    label: "Marktaandeel", kleur: "#3f7fa6", icoon: "taart",
    uitleg: "Jouw deel van de markt. In Standaard geven 15 extra geboekte kamernachten één procentpunt meer marktaandeel. Lege kamers tellen niet mee.",
    formaat: (w) => `${getal.format(w)}%`,
    // Marktaandeel start rond 2-4%, dus een volle balk is 10% (anders blijft hij bijna leeg)
    balk: (w) => w * 10,
  },
  bezetteKamers: {
    label: "Bezette kamers", kleur: "#264f4b", icoon: "sleutel",
    uitleg: "Het gemiddelde aantal bezette kamers per nacht in de afgelopen ronde van 30 nachten.",
    formaat: (w) => getal.format(w),
    eenheid: (team) => `/${team.aantalKamers}`,
    balk: (w, team) => (team.aantalKamers > 0 ? (w / team.aantalKamers) * 100 : 0),
  },
};

// Korte namen voor de KPI's in de effecten van events
const EFFECT_LABELS = {
  budget: "Budget",
  aantalKamers: "Kamers",
  aantalMedewerkers: "Medewerkers",
  bezettingsgraad: "Bezettingsgraad",
  kamerprijs: "Kamerprijs",
  winst: "Winst",
  gasttevredenheid: "Gasttevredenheid",
  personeelstevredenheid: "Personeelstevredenheid",
  duurzaamheidsscore: "Duurzaamheid",
  marktaandeel: "Marktaandeel",
};

const CATEGORIEEN = {
  weer: { label: "Weer", icoon: "wolk" },
  markt: { label: "Markt", icoon: "trend" },
  gasten: { label: "Gasten", icoon: "ster" },
  resort: { label: "Resort", icoon: "waarschuwing" },
};

// HULPFUNCTIES

// Houdt een getal tussen 0 en 100 (voor de balkjes)
const tussen0en100 = (n) => Math.max(0, Math.min(100, n));

// Getal met + of − ervoor, bijv. +5 of −2,5
function metTeken(n) {
  const tekst = getal.format(Math.abs(n));
  return n >= 0 ? `+${tekst}` : `−${tekst}`;
}

// Zet een KPI uit de backend ({ key, waarde, vorige }) om naar wat de kaart nodig heeft
function maakKpi(kpi, team) {
  const meta = KPI_META[kpi.key];
  if (!meta) return null;

  // In ronde 1 is er nog geen vorige waarde, dan tonen we geen trend
  const verschil = kpi.vorige === null ? null : kpi.waarde - kpi.vorige;

  return {
    key: kpi.key,
    label: meta.label,
    kleur: meta.kleur,
    icoon: meta.icoon,
    uitleg: meta.uitleg,
    waarde: meta.formaat(kpi.waarde),
    eenheid: typeof meta.eenheid === "function" ? meta.eenheid(team) : meta.eenheid,
    balk: tussen0en100(meta.balk(kpi.waarde, team)),
    verschil,
  };
}

// ONDERDELEN

// Een KPI-kaart met twee kanten: voor de cijfers, achter de uitleg (klik op het i-icoontje).
// De kant die je niet ziet is 'inert': niet aan te klikken en niet bereikbaar met Tab.
function KpiKaart({ kpi }) {
  const [omgedraaid, setOmgedraaid] = useState(false);

  const knop = (kant) => (
    <button
      type="button"
      className="ov-kpi-info"
      onClick={() => setOmgedraaid(kant === "voor")}
      aria-label={kant === "voor" ? `Uitleg over ${kpi.label}` : "Terug naar de cijfers"}
    >
      {kant === "voor" ? "i" : "×"}
    </button>
  );

  return (
    <div className={omgedraaid ? "ov-kpi-flip omgedraaid" : "ov-kpi-flip"} style={{ "--kpi-kleur": kpi.kleur }}>
      <div className="ov-kpi-binnen">
        <div className="ov-kpi" inert={omgedraaid}>
          <div className="ov-kpi-kop">
            <span className="ov-kpi-icoon">
              <Icoon naam={kpi.icoon} grootte={16} />
            </span>
            <span className="ov-kpi-label">{kpi.label}</span>
            {kpi.uitleg && knop("voor")}
          </div>
          <div className="ov-kpi-midden">
            <span className="ov-kpi-waarde">
              {kpi.waarde}
              {kpi.eenheid && <small>{kpi.eenheid}</small>}
            </span>

            {kpi.verschil !== null && kpi.verschil !== 0 && (
              <span className={kpi.verschil > 0 ? "ov-trend ov-trend-goed" : "ov-trend ov-trend-slecht"}>
                <Icoon naam={kpi.verschil > 0 ? "omhoog" : "omlaag"} grootte={12} />
                {metTeken(kpi.verschil)}
              </span>
            )}
          </div>

          {kpi.verschil === null && <span className="ov-kpi-subtekst">Startwaarde</span>}

          <div className="ov-kpi-balk">
            <div className="ov-kpi-vulling" style={{ width: `${kpi.balk}%` }} />
          </div>
        </div>

        {kpi.uitleg && (
          <div className="ov-kpi ov-kpi-achter" inert={!omgedraaid}>
            <div className="ov-kpi-kop">
              <span className="ov-kpi-icoon">
                <Icoon naam={kpi.icoon} grootte={16} />
              </span>
              <span className="ov-kpi-label">{kpi.label}</span>
              {knop("achter")}
            </div>
            <p className="ov-kpi-uitleg">{kpi.uitleg}</p>
          </div>
        )}
      </div>
    </div>
  );
}

function EventEffecten({ event }) {
  if (event.geenInvloed) {
    return (
      <div className="ov-effecten">
        <span className="ov-effect ov-effect-neutraal">Geen invloed op jouw resort</span>
      </div>
    );
  }

  return (
    <div className="ov-effecten">
      {event.effecten.map((effect) => (
        <span
          key={effect.kpi}
          className={effect.waarde >= 0 ? "ov-effect ov-effect-goed" : "ov-effect ov-effect-slecht"}
        >
          {EFFECT_LABELS[effect.kpi] ?? effect.kpi} {metTeken(effect.waarde)}
        </span>
      ))}
    </div>
  );
}

function Nieuwsfeed({ events }) {
  const [filter, setFilter] = useState("alle");

  const zichtbareEvents =
    filter === "alle"
      ? events
      : events.filter((event) => event.categorie === filter);

  const filters = [
    { key: "alle", label: "Alle" },
    ...Object.entries(CATEGORIEEN).map(([key, cat]) => ({ key, label: cat.label })),
  ];

  return (
    <section className="ov-feed">
      <div className="ov-feed-kop">
        <div className="ov-feed-titel">
          <span className="ov-feed-titel-icoon">
            <Icoon naam="nieuws" grootte={18} />
          </span>
          <div>
            <h2>Nieuws & events</h2>
            <p>Gebeurtenissen die invloed hebben op jouw resort.</p>
          </div>
        </div>

        <div className="ov-filters">
          {filters.map((f) => (
            <button
              key={f.key}
              type="button"
              className={filter === f.key ? "ov-filter ov-filter-actief" : "ov-filter"}
              onClick={() => setFilter(f.key)}
              aria-pressed={filter === f.key}
            >
              {f.label}
            </button>
          ))}
        </div>
      </div>

      <ul className="ov-feed-lijst">
        {zichtbareEvents.map((event) => {
          const categorie = CATEGORIEEN[event.categorie] ?? { label: event.categorie, icoon: "nieuws" };
          return (
            <li key={event.id} className="ov-event">
              <span className={`ov-event-icoon ov-cat-${event.categorie}`}>
                <Icoon naam={categorie.icoon} grootte={18} />
              </span>

              <div className="ov-event-tekst">
                <div className="ov-event-boven">
                  <h3>{event.titel}</h3>
                  {event.nieuw && <span className="ov-nieuw">NIEUW</span>}
                </div>
                <p>{event.omschrijving}</p>
                <div className="ov-event-meta">
                  <span>{categorie.label}</span>
                  <span>•</span>
                  <span>Ronde {event.ronde}</span>
                  <span>•</span>
                  <span>{event.soort === "globaal" ? "Voor alle resorts" : "Alleen jouw resort"}</span>
                </div>
              </div>

              <EventEffecten event={event} />
            </li>
          );
        })}

        {events.length === 0 && (
          <li className="ov-feed-leeg">
            Er is nog niets gebeurd. Nieuws verschijnt hier zodra er een event plaatsvindt.
          </li>
        )}
        {events.length > 0 && zichtbareEvents.length === 0 && (
          <li className="ov-feed-leeg">Geen events in deze categorie.</li>
        )}
      </ul>
    </section>
  );
}

// Waarde van een doel netjes tonen (euro's, procenten of een getal)
function formatDoelwaarde(kpi, waarde) {
  if (kpi === "winst" || kpi === "budget" || kpi === "kamerprijs") return euro.format(waarde);
  if (kpi === "bezettingsgraad" || kpi === "marktaandeel") return `${getal.format(waarde)}%`;
  return getal.format(waarde);
}

function Doelen({ doelen }) {
  const volgendLevel = doelen.level + 1;

  let subtekst;
  if (doelen.aantalTotaal === 0) {
    subtekst = "Er zijn nog geen doelen ingesteld.";
  } else if (doelen.allesBehaald) {
    subtekst = `Alle doelen gehaald! Jouw resort is level ${doelen.level}.`;
  } else {
    subtekst = `${doelen.aantalBehaald}/${doelen.aantalTotaal} behaald · Haal alle doelen om naar level ${volgendLevel} te gaan`;
  }

  return (
    <section className="ov-doelen">
      <div className="ov-feed-kop">
        <div className="ov-feed-titel">
          <span className="ov-feed-titel-icoon">
            <Icoon naam="ster" grootte={18} />
          </span>
          <div>
            <h2>Doelen</h2>
            <p>{subtekst}</p>
          </div>
        </div>
        <span className="ov-level">LEVEL {doelen.level}</span>
      </div>

      <ul className="ov-doelen-lijst">
        {doelen.doelen.map((doel) => {
          // Voortgang richting de doelwaarde (0 t/m 100)
          const voortgang = doel.behaald
            ? 100
            : doel.doelwaarde > 0
              ? tussen0en100((doel.huidig / doel.doelwaarde) * 100)
              : 0;

          return (
            <li key={doel.id} className={doel.behaald ? "ov-doel ov-doel-behaald" : "ov-doel"}>
              <span className="ov-doel-nummer">{doel.nummer}</span>

              <div className="ov-doel-tekst">
                <h3>{doel.titel}</h3>
                <div className="ov-doel-balk">
                  <div className="ov-doel-vulling" style={{ width: `${voortgang}%` }} />
                </div>
                <span className="ov-doel-stand">
                  {doel.behaald
                    ? `Gehaald in ronde ${doel.behaaldInRonde}`
                    : `Nu ${formatDoelwaarde(doel.kpi, doel.huidig)} van ${formatDoelwaarde(doel.kpi, doel.doelwaarde)}`}
                </span>
              </div>

              <span
                className="ov-doel-vinkje"
                aria-label={doel.behaald ? "Behaald" : "Nog niet behaald"}
              >
                {doel.behaald && "✓"}
              </span>
            </li>
          );
        })}
      </ul>
    </section>
  );
}

// PAGINA

function Overzicht() {
  const spelstatus = useSpelstatusContext();
  const [overzicht, setOverzicht] = useState(null);
  const [status, setStatus] = useState("laden"); // "laden" | "fout" | "klaar"
  const [foutmelding, setFoutmelding] = useState("");

  // Overzicht ophalen zodra de pagina opent
  useEffect(() => {
    const controller = new AbortController();

    getOverzicht(controller.signal)
      .then((data) => {
        setOverzicht(data);
        setStatus("klaar");
      })
      .catch((err) => {
        if (err.name === "AbortError") return;
        setFoutmelding(err.message);
        setStatus("fout");
      });

    return () => controller.abort();
  }, [spelstatus?.competitieId, spelstatus?.rondeNummer, spelstatus?.status]);

  // Tijdens het laden of bij een fout: alleen een melding tonen
  if (status !== "klaar") {
    return (
      <Layout menuItems={TEAM_MENU} gebruiker={{ naam: "", rol: "" }} kruimel={["Overzicht"]}>
        <section className="ov-kop">
          <div>
            <h1>Overzicht</h1>
            {status === "laden" && <p className="ov-melding">Overzicht wordt geladen…</p>}
            {status === "fout" && (
              <p className="ov-melding ov-melding-fout">
                {foutmelding}
                {foutmelding.startsWith("Log in") && <a href="/">Naar inloggen</a>}
              </p>
            )}
          </div>
        </section>
      </Layout>
    );
  }

  const { team, kpis, events, doelen } = overzicht;
  const ronde = spelstatus
    ? { huidig: spelstatus.rondeNummer, totaal: spelstatus.totaalRondes }
    : overzicht.ronde;
  const resortType = RESORT_TYPES[team.resortType] ?? { label: team.resortType, icoon: "zon" };
  const energie = overzicht.energie;
  const vraag = overzicht.vraag;
  const capaciteit = { ...team, aantalKamers: energie?.kamersInGebruik ?? team.aantalKamers };
  const kpiKaarten = kpis.map((kpi) => maakKpi(kpi, capaciteit)).filter(Boolean);

  return (
    <Layout
      menuItems={TEAM_MENU}
      gebruiker={{ naam: team.speler, rol: resortType.label }}
      kruimel={[`Ronde ${ronde.huidig}`, "Overzicht"]}
    >
      {/* KOP */}
      <section className="ov-kop">
        <div>
          <h1>Overzicht</h1>
          <p>
            Hier zie je de huidige situatie van jouw resort. Maak je
            beslissingen op basis van deze informatie.
          </p>
        </div>

        <div className="ov-kop-acties">
          <div className="ov-ronde">
            <div className="ov-ronde-boven">
              <span className="ov-ronde-label">RONDE</span>
              <strong>
                {ronde.huidig}
                <small>/{ronde.totaal}</small>
              </strong>
            </div>
            <div className="ov-ronde-stappen">
              {Array.from({ length: ronde.totaal }).map((_, index) => (
                <span
                  key={index}
                  className={index < ronde.huidig ? "ov-stap ov-stap-klaar" : "ov-stap"}
                />
              ))}
            </div>
          </div>

          <a href="/beslissingen" className="ov-knop-primair">
            NAAR BESLISSINGEN
            <Icoon naam="pijlRechts" grootte={16} />
          </a>
        </div>
      </section>

      {/* RESORTKAART */}
      <section className="ov-resort">
        <div className="ov-resort-foto" />

        <div className="ov-resort-info">
          <span className="ov-type">
            <Icoon naam={resortType.icoon} grootte={12} />
            {resortType.label}
          </span>
          <h2>{resortType.label} {team.locatie}</h2>
          <span className="ov-team">{team.speler}</span>
          <div className="ov-resort-meta">
            <span>
              <Icoon naam="pin" grootte={13} />
              {team.locatie}
            </span>
            <span>Level {doelen.level}</span>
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

      {/* CIJFERS */}
      <section className="ov-kpi-grid">
        {kpiKaarten.map((kpi) => (
          <KpiKaart key={kpi.key} kpi={kpi} />
        ))}
      </section>

      {vraag && <section className="ov-energie" aria-label="Kamervraag">
        <div>
          <strong>Kamervraag · ronde {vraag.ronde}</strong>
          <p>{vraag.gevraagd} kamernachten gevraagd · {vraag.geboekt} geboekt</p>
          <p>Gemiddeld {getal.format(vraag.geboekt / 30)} kamers per nacht bezet.</p>
        </div>
        <div>
          <strong>{vraag.gevraagd - vraag.geboekt} kamernachten misgelopen</strong>
          <p>Kamers bieden {vraag.kamergrens} nachten. Personeel kan er {vraag.personeelsgrens} bedienen.</p>
          <p>{vraag.gevraagd <= vraag.geboekt ? "Alle vraag is opgevangen." :
            vraag.kamergrens === vraag.personeelsgrens ? "Kamers en personeel zaten beide aan hun grens." :
            vraag.kamergrens < vraag.personeelsgrens ? "Er waren te weinig kamers." : "Er was te weinig personeel."}</p>
        </div>
        <div>
          <strong>Werkdruk · {getal.format(100 * vraag.geboekt / vraag.personeelsgrens)}%</strong>
          <p>Elke medewerker kan 60 kamernachten per ronde bedienen. Boven 90% werkdruk dalen service en personeelstevredenheid.</p>
        </div>
      </section>}
      {team.richtprijs != null && <section className="ov-energie" aria-label="Energie en capaciteit">
        <div>
          <strong>Personeel · {team.aantalMedewerkers} in dienst</strong>
          <p>€ 400 per medewerker · {euro.format(team.aantalMedewerkers * 400)} loon per ronde</p>
          <p>Met {team.aantalKamers} kamers is maximaal {Math.min(100, Math.floor(200 * team.aantalMedewerkers / team.aantalKamers))}% bezetting mogelijk.</p>
        </div>
        <div>
          <strong>{energie ? `Energie · ronde ${energie.ronde}` : "Energie · start"}</strong>
          <p>{energie ? `${energie.contract} · ${energie.scoreEffect > 0 ? "+" : ""}${energie.scoreEffect} duurzaamheid door het contract` : "Groen geeft +3 duurzaamheid, grijs −1 per ronde."}</p>
          <p>Alleen nieuwe maatregelen verlagen de rekening. De besparing blijft elke ronde gelden.</p>
        </div>
        <div>
          <strong>{energie ? `Energiekosten ${euro.format(energie.kosten)}` : "Basiskosten € 150 per ronde"}</strong>
          <p>{energie ? `€ 150 basis − ${euro.format(energie.besparing)} besparing + ${euro.format(energie.toeslag)} toeslag` : "Groen kost € 75 extra per ronde. Grijs heeft geen toeslag."}</p>
          {energie && <p>Deze kosten zijn al verwerkt in de winst.</p>}
        </div>
        {energie?.nieuweKamers > 0 && <div>
          <strong>Uitbreiding naar {team.aantalKamers} kamers</strong>
          <p>De bezetting van ronde {energie.ronde} is berekend met {energie.kamersInGebruik} kamers. Vanaf ronde {energie.ronde + 1} zijn er {energie.nieuweKamers} extra.</p>
        </div>}
      </section>}

      {/* NIEUWSFEED (links) EN DOELEN (rechts) */}
      <div className="ov-onder">
        <Nieuwsfeed events={events} />
        <Doelen doelen={doelen} />
      </div>
    </Layout>
  );
}

export default Overzicht;
