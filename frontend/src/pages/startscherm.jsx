import { useEffect, useState } from "react";
import Layout from "../components/layout";
import Icoon from "../components/icoon";
import { getStartscherm, neemDeel } from "../api/startscherm";
import "./startscherm.css";

// Voordat je in een team zit, is "Start" de enige pagina (zoals in het Figma-ontwerp).
const START_MENU = [{ label: "Start", href: "/startscherm", icoon: "home" }];

// Elk team krijgt een eigen kleur voor het vakje met de beginletter
const TEAM_KLEUREN = ["blauw", "groen", "paars", "oranje"];

// Alleen voor het testen van de frontend (bijv. als de backend niet draait).
// Zelfde vorm als het antwoord van GET /api/startscherm.
const VOORBEELD = {
  competitie: { naam: "Resort Challenge", aantalTeams: 4, status: "Wachten op spelers" },
  maxSpelers: 3,
  teams: [
    { id: "beach", naam: "Team 1", spelers: 2, vol: false },
    { id: "winter", naam: "Team Horizon", spelers: 1, vol: false },
    { id: "cruise", naam: "Team Nova", spelers: 3, vol: true },
    { id: "city", naam: "Team Coast", spelers: 2, vol: false },
  ],
  mijnTeam: null,
};

// Beginletter van een team: "Team Horizon" wordt "H", "Beach Resort" wordt "B"
function beginletter(naam) {
  const woorden = naam.split(" ");
  const woord = woorden[0] === "Team" && woorden.length > 1 ? woorden[1] : woorden[0];
  return woord.charAt(0).toUpperCase();
}

// Kleur van de status: groen knipperen = wachten op spelers, grijs = nog geen competitie
function statusKleur(status) {
  if (status === "Wachten op spelers") return "wachten";
  if (status === "Nog geen competitie") return "uit";
  return "klaar";
}

// Eén blokje in de competitie-informatie
function Gegeven({ icoon, label, children }) {
  return (
    <div className="start-gegeven">
      <div className="start-gegeven-icoon"><Icoon naam={icoon} grootte={18} /></div>
      <div>
        <span className="start-label">{label}</span>
        <strong>{children}</strong>
      </div>
    </div>
  );
}

export default function Startscherm() {
  const [gegevens, setGegevens] = useState(VOORBEELD);
  const [voorbeelddata, setVoorbeelddata] = useState(true);
  const [gekozenId, setGekozenId] = useState(null);
  const [melding, setMelding] = useState("");
  const [bezig, setBezig] = useState(false);

  // Teams ophalen bij de backend.
  // Lukt dat niet (bijv. backend niet gestart), dan blijven de voorbeeldgegevens staan.
  useEffect(() => {
    const controller = new AbortController();

    getStartscherm(controller.signal)
      .then((antwoord) => {
        // Zit je al in een team? Dan hoef je niet meer te kiezen
        if (antwoord.mijnTeam) {
          window.location.href = "/overzicht";
          return;
        }
        setGegevens(antwoord);
        setVoorbeelddata(false);
      })
      .catch((err) => {
        if (err.name === "AbortError") return;
        setVoorbeelddata(true);
        setMelding(`Voorbeeldgegevens — ${err.message}`);
      });

    return () => controller.abort();
  }, []);

  const { competitie, teams, maxSpelers } = gegevens;
  const gekozenTeam = teams.find((team) => team.id === gekozenId);
  const vrijePlekken = teams.reduce((totaal, team) => totaal + Math.max(0, maxSpelers - team.spelers), 0);

  async function deelnemen() {
    if (voorbeelddata) {
      setMelding(`Demo: je zou nu deelnemen aan ${gekozenTeam.naam}. Start de backend om echt deel te nemen.`);
      return;
    }

    setBezig(true);
    setMelding("");
    try {
      await neemDeel(gekozenTeam.id);
      // Gelukt: door naar de spelomgeving
      window.location.href = "/overzicht";
    } catch (err) {
      setMelding(err.message);
      setGekozenId(null);
      // Teams opnieuw ophalen, misschien is er net een team vol geraakt
      getStartscherm().then(setGegevens).catch(() => {});
      setBezig(false);
    }
  }

  return (
    <Layout menuItems={START_MENU} gebruiker={{ naam: "Speler", rol: "Nog geen team" }} kruimel={["Start"]}>
      <div className="startscherm-page">
        {/* Titel */}
        <div className="start-kop start-animatie">
          <span className="start-tag">Competitie • Aanmelden</span>
          <h1>Start spel</h1>
          <p className="start-subtitel">Kies een team om aan de competitie deel te nemen.</p>
          {voorbeelddata && <p className="start-test-label">Demo: dit zijn voorbeeldgegevens.</p>}
        </div>

        {/* Competitie-informatie */}
        <section className="start-competitie start-animatie">
          <div className="start-competitie-kop">
            <h3>Competitie informatie</h3>
            <span className="start-max"><Icoon naam="host" grootte={14} /> Max. {maxSpelers} spelers per team</span>
          </div>
          <div className="start-competitie-rij">
            <Gegeven icoon="ranglijst" label="Competitie">{competitie.naam || "Nog niet aangemaakt"}</Gegeven>
            <Gegeven icoon="host" label="Aantal teams">{competitie.aantalTeams}</Gegeven>
            <Gegeven icoon="klok" label="Status">
              <span className={`start-status ${statusKleur(competitie.status)}`}><span className="start-puls" />{competitie.status}</span>
            </Gegeven>
          </div>
        </section>

        {/* Beschikbare teams */}
        <div className="start-teams-kop start-animatie">
          <div>
            <h2>Beschikbare teams</h2>
            <p className="start-klein">Kies een team met minder dan {maxSpelers} spelers.</p>
          </div>
          <span className="start-plekken">{vrijePlekken} vrije {vrijePlekken === 1 ? "plek" : "plekken"}</span>
        </div>

        <div className="start-teams start-animatie">
          {teams.map((team, index) => {
            const vol = team.vol || team.spelers >= maxSpelers;
            const gekozen = team.id === gekozenId;
            const kleur = TEAM_KLEUREN[index % TEAM_KLEUREN.length];

            return (
              <button
                key={team.id}
                type="button"
                className={`start-team ${vol ? "vol" : ""} ${gekozen ? "gekozen" : ""}`}
                disabled={vol || bezig}
                aria-pressed={gekozen}
                onClick={() => { setGekozenId(team.id); setMelding(""); }}
              >
                <span className={`start-avatar ${kleur}`}>{beginletter(team.naam)}</span>

                <span className="start-team-midden">
                  <strong>{team.naam}</strong>
                  {/* Eén bolletje per plek: gevuld = bezet */}
                  <span className="start-plaatsen" aria-label={`${team.spelers} van ${maxSpelers} spelers`}>
                    {Array.from({ length: maxSpelers }, (_, plek) => (
                      <span key={plek} className={plek < team.spelers ? "bezet" : ""} />
                    ))}
                    <small>{team.spelers} / {maxSpelers} spelers</small>
                  </span>
                </span>

                <span className="start-team-rechts">
                  {vol ? (
                    <span className="start-badge vol">Vol</span>
                  ) : gekozen ? (
                    <span className="start-badge gekozen">✓<span className="start-badge-tekst"> Geselecteerd</span></span>
                  ) : (
                    <span className="start-kies">Kiezen</span>
                  )}
                </span>
              </button>
            );
          })}
        </div>

        {/* Onderste balk */}
        <div className={`start-onder start-animatie ${gekozenTeam ? "klaar" : ""}`}>
          <div className="start-uitleg">
            <span className="start-uitleg-icoon">{gekozenTeam ? "✓" : "i"}</span>
            {gekozenTeam
              ? <span><strong>{gekozenTeam.naam}</strong> is geselecteerd. Na deelname krijg je toegang tot de spelomgeving.</span>
              : <span>Kies hierboven een team om deel te nemen.</span>}
          </div>
          <button type="button" className="start-deelnemen" disabled={!gekozenTeam || bezig} onClick={deelnemen}>
            {bezig ? "Bezig…" : gekozenTeam ? `Deelnemen aan ${gekozenTeam.naam}` : "Deelnemen"}
            <Icoon naam="pijlRechts" grootte={18} />
          </button>
        </div>

        {melding && <div className="start-melding" role="status">{melding}</div>}
      </div>
    </Layout>
  );
}
