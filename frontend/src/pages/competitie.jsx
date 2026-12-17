import { useEffect, useState } from "react";
import Layout from "../components/layout";
import { getMe } from "../api/auth";
import { getGekozenModus } from "../api/startprofielen";
import { getCompetitieOpties, getCompetities, maakCompetitie, getRondes, getTeams, startRonde, stopRonde, sluitCompetitieAf } from "../api/competities";
import "./competitie.css";
import { RondeTimer, useSpelstatus } from "../components/spelstatus";

const HOST_MENU = [
  { label: "Startprofiel", href: "/startprofiel", icoon: "profiel" },
  { label: "Competitie", href: "/competitie", icoon: "host" },
  { label: "Spelers", href: "/host", icoon: "host" },
  { label: "Beslissingen", href: "/beslissingen-overzicht", icoon: "beslissingen" },
  { label: "Ranglijst", href: "/ranglijst", icoon: "ranglijst" },
  { label: "Woordspel", href: "/woordspel", icoon: "woordspel" },
];
const TEAM_NAMEN = { beach: "Beach resort", winter: "Winter resort", cruise: "Cruise resort", city: "City resort" };

function rondeStatus(ronde, nu) {
  if (!ronde.gestartOpUtc) return "Nog niet gestart";
  const einde = Date.parse(ronde.gestartOpUtc) + ronde.duurMinuten * 60000;
  return nu >= einde ? "Afgelopen" : "Actief";
}

function foutTekst(err) {
  if (err.status === 401) return "Log eerst in als spelbegeleider.";
  if (err.status === 403) return "Alleen de spelbegeleider heeft toegang.";
  return typeof err.details === "string" ? err.details : err.details?.title || "De aanvraag is mislukt. Controleer de backend.";
}

export default function Competitie() {
  const [user, setUser] = useState(null);
  const [opties, setOpties] = useState(null);
  const [modus, setModus] = useState("");
  const [naam, setNaam] = useState("");
  const [teams, setTeams] = useState([]);
  const [duren, setDuren] = useState([]);
  const [competities, setCompetities] = useState([]);
  const [actief, setActief] = useState(null);
  const [actieveTeams, setActieveTeams] = useState([]);
  const [rondes, setRondes] = useState([]);
  const [bezig, setBezig] = useState(false);
  const [fout, setFout] = useState("");
  const [melding, setMelding] = useState("");
  const { spelstatus, fout: statusFout } = useSpelstatus(actief?.id ?? null, !!actief);
  const actueleRondes = spelstatus?.rondes ?? rondes;
  const nu = spelstatus?.nu ?? Date.now();

  // Controleer de rol en laad de actuele instellingen uit de backend.
  useEffect(() => {
    let gestopt = false;
    async function laad() {
      try {
        const account = await getMe();
        if (!account.roles.includes("Spelbegeleider")) {
          if (!gestopt) setFout("Alleen de spelbegeleider heeft toegang.");
          return;
        }
        const [instellingen, gekozenModus, lijst] = await Promise.all([
          getCompetitieOpties(), getGekozenModus(), getCompetities(),
        ]);
        if (gestopt) return;
        setUser(account);
        setOpties(instellingen);
        setModus(gekozenModus.modus);
        setCompetities(lijst);
        setTeams(instellingen.resortTypes.slice(0, 2));
        setDuren(Array(instellingen.aantalRondes).fill(5));
        // Bij terugkeer naar dit scherm de laatst aangemaakte competitie openen.
        if (lijst.length > 0) await openCompetitie(lijst[lijst.length - 1]);
      } catch (err) { if (!gestopt) setFout(foutTekst(err)); }
    }
    laad();
    return () => { gestopt = true; };
  }, []);

  function wijzigAantal(aantal) {
    setTeams(vorige => {
      const nieuw = vorige.slice(0, aantal);
      while (nieuw.length < aantal) {
        nieuw.push(opties.resortTypes.find(type => !nieuw.includes(type)));
      }
      return nieuw;
    });
  }

  async function openCompetitie(competitie) {
    const [teamLijst, rondeLijst] = await Promise.all([getTeams(competitie.id), getRondes(competitie.id)]);
    setActief(competitie);
    setActieveTeams(teamLijst);
    setRondes(rondeLijst);
  }

  async function selecteerCompetitie(id) {
    setBezig(true); setFout(""); setMelding("");
    try { await openCompetitie(competities.find(c => c.id === Number(id))); }
    catch (err) { setFout(foutTekst(err)); }
    finally { setBezig(false); }
  }

  async function opslaan(event) {
    event.preventDefault();
    setBezig(true); setFout(""); setMelding("");
    try {
      const competitie = await maakCompetitie({
        naam: naam.trim(), aantalTeams: teams.length,
        teams: teams.map(resortType => ({ naam: TEAM_NAMEN[resortType], resortType })),
        rondes: duren.map(duurMinuten => ({ duurMinuten })),
      });
      setCompetities(vorige => [...vorige, competitie]);
      setMelding("Competitie aangemaakt. Start ronde 1 pas wanneer alle spelers klaar zijn.");
      await openCompetitie(competitie);
    } catch (err) { setFout(foutTekst(err)); }
    finally { setBezig(false); }
  }

  async function starten(nummer) {
    setBezig(true); setFout(""); setMelding("");
    try {
      await startRonde(actief.id, nummer);
      setRondes(await getRondes(actief.id));
      setMelding(`Ronde ${nummer} is gestart.`);
    } catch (err) { setFout(foutTekst(err)); }
    finally { setBezig(false); }
  }

  // De lopende ronde direct stoppen. De volgende ronde start niet vanzelf:
  // de spelers zien eerst hun feedback, daarna start de begeleider zelf de volgende ronde.
  async function stoppen(nummer) {
    if (!actief) return;
    if (!window.confirm(`Ronde ${nummer} nu stoppen? De spelers zien daarna hun feedback. De volgende ronde start je zelf.`)) return;
    setBezig(true); setFout(""); setMelding("");
    try {
      await stopRonde(actief.id, nummer);
      setRondes(await getRondes(actief.id));
      setMelding(`Ronde ${nummer} is gestopt. Start de volgende ronde zodra de teams hun feedback hebben bekeken.`);
    } catch (err) { setFout(foutTekst(err)); }
    finally { setBezig(false); }
  }

  // De competitie afsluiten: hij blijft in de database, maar verdwijnt uit de lijst
  async function afsluiten() {
    if (!window.confirm(`Weet je zeker dat je "${actief.naam}" wilt afsluiten? Dit kan niet ongedaan worden gemaakt.`)) return;
    setBezig(true); setFout(""); setMelding("");
    try {
      await sluitCompetitieAf(actief.id);
      setCompetities(vorige => vorige.filter(c => c.id !== actief.id));
      setMelding(`"${actief.naam}" is afgesloten.`);
      setActief(null);
      setActieveTeams([]);
      setRondes([]);
    } catch (err) { setFout(foutTekst(err)); }
    finally { setBezig(false); }
  }

  if (!user || !opties) return (
      <Layout menuItems={[]} gebruiker={{ naam: "", rol: "" }} kruimel={["Competitie"]}>
        <div className="competitie-page"><h1>Competitie</h1><p role="status">{fout || "Gegevens laden..."}</p>{fout && <a href="/">Naar inloggen</a>}</div>
      </Layout>
  );

  const volgende = actueleRondes.findIndex(ronde => !ronde.gestartOpUtc);
  const magStarten = !!spelstatus && volgende >= 0 && (volgende === 0 || rondeStatus(actueleRondes[volgende - 1], nu) === "Afgelopen");

  // De ronde die nu loopt (hooguit één), om hem te kunnen stoppen
  const lopendeRonde = actueleRondes.find(ronde => rondeStatus(ronde, nu) === "Actief") ?? null;

  return (
      <Layout menuItems={HOST_MENU} gebruiker={{ naam: user.username, rol: "Spelbegeleider" }} kruimel={["Spelopzet", "Competitie"]}>
        <div className="competitie-page">
          <header className="cp-kop"><span>✦ SPELOPZET ✦</span><h1>Competitie instellen</h1><p>Stel de deelnemende teams en rondes in voordat het spel begint.</p></header>
          <form onSubmit={opslaan}>
            <fieldset className="cp-kaart" disabled={bezig}>
              <legend>Competitiegegevens</legend>
              <div className="cp-basis">
                <label>Naam competitie<input required maxLength={100} value={naam} onChange={e => setNaam(e.target.value)} placeholder="Naam van de competitie" /></label>
                <label>Aantal teams<select value={teams.length} onChange={e => wijzigAantal(Number(e.target.value))}>{[2, 3, 4].map(n => <option key={n}>{n}</option>)}</select></label>
              </div>
              <div className="cp-modus"><span>Actief startprofiel: <strong>{modus === "custom" ? "Custom" : "Standaard"}</strong></span><a href="/startprofiel">Wijzig startprofiel</a></div>
              <h2>Deelnemende teams</h2>
              <div className="cp-grid">{teams.map((type, i) => <label key={i}>Team {i + 1}<select value={type} onChange={e => setTeams(vorige => vorige.map((t, j) => j === i ? e.target.value : t))}>{opties.resortTypes.map(t => <option key={t} value={t} disabled={t !== type && teams.includes(t)}>{TEAM_NAMEN[t]}</option>)}</select></label>)}</div>
            </fieldset>
            <fieldset className="cp-kaart" disabled={bezig}>
              <legend>Ronde-instellingen</legend><p>Kies per ronde een speelduur.</p>
              <div className="cp-grid">{duren.map((duur, i) => <label key={i}>Ronde {i + 1}<select value={duur} onChange={e => setDuren(vorige => vorige.map((d, j) => i === j ? Number(e.target.value) : d))}>{opties.rondeDuren.map(d => <option key={d} value={d}>{d} minuten</option>)}</select></label>)}</div>
              <p>Totale speeltijd: <strong>{duren.reduce((a, b) => a + b, 0)} minuten</strong></p>
            </fieldset>
            <button className="cp-knop" disabled={bezig} type="submit">Competitie aanmaken</button>
          </form>
          {competities.length > 0 && <section className="cp-kaart cp-beheer">
            <h2>Competitie beheren</h2>
            <label>Kies een competitie<select value={actief?.id ?? ""} disabled={bezig} onChange={e => selecteerCompetitie(e.target.value)}><option value="" disabled>Selecteer competitie</option>{competities.map(c => <option key={c.id} value={c.id}>{c.naam} (#{c.id})</option>)}</select></label>
            {actief && <>
              <p>Teams: {actieveTeams.map(t => t.naam).join(", ")}</p>
              <p>Startprofiel: {actief.modus}</p>
              <RondeTimer spelstatus={spelstatus} />
              {statusFout && <p role="alert">Spelstatus niet beschikbaar. Opnieuw verbinden…</p>}
              <div className="cp-grid">{actueleRondes.map((r, i) => <div className="cp-ronde" key={r.id}><strong>Ronde {r.nummer}</strong><span>{r.duurMinuten} minuten</span><span>{rondeStatus(r, nu)}</span>{i === volgende && <button className="cp-knop" disabled={bezig || !magStarten} onClick={() => starten(r.nummer)}>Start ronde {r.nummer}</button>}</div>)}</div>
              <div className="cp-afsluiten">
                {lopendeRonde && (
                    <button className="cp-knop cp-knop-versnel" type="button" disabled={bezig} onClick={() => stoppen(lopendeRonde.nummer)}>
                      Stop ronde {lopendeRonde.nummer}
                    </button>
                )}
                <button className="cp-knop" type="button" disabled={bezig} onClick={afsluiten}>Competitie afsluiten</button>
              </div>
            </>}
          </section>}
          {melding && <p className="cp-melding" role="status">{melding}</p>}
          {fout && <p className="cp-fout" role="alert">{fout}</p>}
        </div>
      </Layout>
  );
}