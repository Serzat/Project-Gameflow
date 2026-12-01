import { useState } from "react";
import Layout from "../components/layout";
import Icoon from "../components/icoon";
import "./startscherm.css";

// Voordat je in een team zit, is "Start" de enige pagina (zoals in het Figma-ontwerp).
const START_MENU = [{ label: "Start", href: "/startscherm", icoon: "home" }];

const MAX_SPELERS = 3;

// Elk team krijgt een eigen kleur voor het rondje met de beginletter
const TEAM_KLEUREN = ["blauw", "groen", "paars", "oranje"];

// Alleen voor het testen van de frontend. Dit zijn geen echte spelgegevens.
// Later komen deze gegevens uit de backend.
const VOORBEELD = {
  competitie: { naam: "Resort Challenge", aantalTeams: 4, status: "Wachten op spelers" },
  teams: [
    { id: 1, naam: "Team 1", spelers: 2 },
    { id: 2, naam: "Team Horizon", spelers: 1 },
    { id: 3, naam: "Team Nova", spelers: 3 },
    { id: 4, naam: "Team Coast", spelers: 2 },
  ],
};

// Beginletter van een team, "Team Horizon" wordt "H"
function beginletter(naam) {
  const woorden = naam.split(" ");
  const laatste = woorden[woorden.length - 1];
  return laatste.charAt(0).toUpperCase();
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
  const [gegevens] = useState(VOORBEELD);
  const [gekozenId, setGekozenId] = useState(null);
  const [melding, setMelding] = useState("");

  const { competitie, teams } = gegevens;
  const gekozenTeam = teams.find((team) => team.id === gekozenId);
  const vrijePlekken = teams.reduce((totaal, team) => totaal + Math.max(0, MAX_SPELERS - team.spelers), 0);

  function deelnemen() {
    // TODO: koppelen aan de backend zodra het deelname-endpoint klaar is
    setMelding(`Demo: je zou nu deelnemen aan ${gekozenTeam.naam}. De backend is nog niet gekoppeld.`);
  }

  return (
    <Layout menuItems={START_MENU} gebruiker={{ naam: "Speler", rol: "Nog geen team" }} kruimel={["Start"]}>
      <div className="startscherm-page">
        {/* Titel */}
        <div className="start-kop start-animatie">
          <span className="start-tag">Competitie • Aanmelden</span>
          <h1>Start spel</h1>
          <p className="start-subtitel">Kies een team om aan de competitie deel te nemen.</p>
          <p className="start-test-label">Demo: dit zijn voorbeeldgegevens.</p>
        </div>

        {/* Competitie-informatie */}
        <section className="start-competitie start-animatie">
          <div className="start-competitie-kop">
            <h3>Competitie informatie</h3>
            <span className="start-max"><Icoon naam="host" grootte={14} /> Max. {MAX_SPELERS} spelers per team</span>
          </div>
          <div className="start-competitie-rij">
            <Gegeven icoon="ranglijst" label="Competitie">{competitie.naam}</Gegeven>
            <Gegeven icoon="host" label="Aantal teams">{competitie.aantalTeams}</Gegeven>
            <Gegeven icoon="klok" label="Status">
              <span className="start-status"><span className="start-puls" />{competitie.status}</span>
            </Gegeven>
          </div>
        </section>

        {/* Beschikbare teams */}
        <div className="start-teams-kop start-animatie">
          <div>
            <h2>Beschikbare teams</h2>
            <p className="start-klein">Kies een team met minder dan {MAX_SPELERS} spelers.</p>
          </div>
          <span className="start-plekken">{vrijePlekken} vrije {vrijePlekken === 1 ? "plek" : "plekken"}</span>
        </div>

        <div className="start-teams start-animatie">
          {teams.map((team, index) => {
            const vol = team.spelers >= MAX_SPELERS;
            const gekozen = team.id === gekozenId;
            const kleur = TEAM_KLEUREN[index % TEAM_KLEUREN.length];

            return (
              <button
                key={team.id}
                type="button"
                className={`start-team ${vol ? "vol" : ""} ${gekozen ? "gekozen" : ""}`}
                disabled={vol}
                aria-pressed={gekozen}
                onClick={() => { setGekozenId(team.id); setMelding(""); }}
              >
                <span className={`start-avatar ${kleur}`}>{beginletter(team.naam)}</span>

                <span className="start-team-midden">
                  <strong>{team.naam}</strong>
                  {/* Eén bolletje per plek: gevuld = bezet */}
                  <span className="start-plaatsen" aria-label={`${team.spelers} van ${MAX_SPELERS} spelers`}>
                    {Array.from({ length: MAX_SPELERS }, (_, plek) => (
                      <span key={plek} className={plek < team.spelers ? "bezet" : ""} />
                    ))}
                    <small>{team.spelers} / {MAX_SPELERS} spelers</small>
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
          <button type="button" className="start-deelnemen" disabled={!gekozenTeam} onClick={deelnemen}>
            {gekozenTeam ? `Deelnemen aan ${gekozenTeam.naam}` : "Deelnemen"}
            <Icoon naam="pijlRechts" grootte={18} />
          </button>
        </div>

        {melding && <div className="start-melding" role="status">{melding}</div>}
      </div>
    </Layout>
  );
}
