import { useEffect, useState } from "react";
import { useNavigate } from "react-router";
import Layout from "../components/layout";
import Icoon from "../components/icoon";
import { teamRolLabel } from "../components/teamrollen";
import { getSpelers, verwijderUitTeam } from "../api/spelers";
import "./host.css";

// Menu van de spelbegeleider
const BEGELEIDER_MENU = [
  { label: "Startprofiel", href: "/startprofiel", icoon: "profiel" },
  { label: "Competitie", href: "/competitie", icoon: "host" },
  { label: "Spelers", href: "/host", icoon: "host" },
  { label: "Beslissingen", href: "/beslissingen-overzicht", icoon: "beslissingen" },
  { label: "Ranglijst", href: "/ranglijst", icoon: "ranglijst" },
  { label: "Woordspel", href: "/woordspel", icoon: "woordspel" },
];

// De vier teams
const TEAMS = [
  { waarde: "beach", label: "Beach resort", icoon: "zon" },
  { waarde: "winter", label: "Winter resort", icoon: "sneeuw" },
  { waarde: "cruise", label: "Cruise resort", icoon: "anker" },
  { waarde: "city", label: "City resort", icoon: "stad" },
];

const SPELERS_PER_TEAM = 3;

export default function Host() {
  const navigate = useNavigate();

  const [spelers, setSpelers] = useState([]);
  const [status, setStatus] = useState("loading"); // loading, error, success
  const [foutTekst, setFoutTekst] = useState("");
  const [bezigMet, setBezigMet] = useState(null); // id van de speler die wordt verwijderd
  const [melding, setMelding] = useState(null);

  // Bij het openen: alle spelers ophalen
  useEffect(() => {
    const controller = new AbortController();

    getSpelers(controller.signal)
      .then((data) => {
        setSpelers(data);
        setStatus("success");
      })
      .catch((err) => {
        if (err.name === "AbortError") return;

        // Niet ingelogd? Terug naar de loginpagina
        if (err.status === 401) {
          navigate("/");
          return;
        }
        setFoutTekst(
          err.status === 403
            ? "Alleen de spelbegeleider kan deze pagina bekijken."
            : "De spelers konden niet worden geladen. Draait de backend?"
        );
        setStatus("error");
      });

    return () => controller.abort();
  }, [navigate]);

  // Spelers van één team (team "" = nog geen team)
  const spelersVan = (team) => spelers.filter((s) => s.team === team);

  // Speler uit zijn team halen
  const handleVerwijderen = async (speler) => {
    if (!window.confirm(`${speler.username} uit het team halen?`)) return;

    setBezigMet(speler.id);
    setMelding(null);
    try {
      const bijgewerkt = await verwijderUitTeam(speler.id);
      // Vervang de speler in de lijst door de bijgewerkte versie (zonder team)
      setSpelers((lijst) => lijst.map((s) => (s.id === bijgewerkt.id ? bijgewerkt : s)));
      setMelding({ tekst: `${speler.username} zit niet meer in een team.`, fout: false });
    } catch (err) {
      setMelding({ tekst: err.message, fout: true });
    } finally {
      setBezigMet(null);
    }
  };

  const zonderTeam = spelersVan("");

  return (
    <Layout
      menuItems={BEGELEIDER_MENU}
      gebruiker={{ naam: "Spelbegeleider", rol: "Beheerder" }}
      kruimel={["Spelopzet", "Spelers"]}
    >
      <section className="host-kop">
        <h1>Teams en spelers</h1>
        <p>Bekijk wie in welk team zit. Haal een speler uit zijn team als dat nodig is.</p>
      </section>

      {status === "loading" && <p className="host-melding">De spelers worden geladen...</p>}

      {status === "error" && (
        <p className="host-melding host-melding-fout" role="alert">
          {foutTekst}
        </p>
      )}

      {status === "success" && (
        <>
          {melding && (
            <p
              className={melding.fout ? "host-melding host-melding-fout" : "host-melding host-melding-ok"}
              role="status"
            >
              {melding.tekst}
            </p>
          )}

          <div className="host-teams">
            {TEAMS.map((team) => {
              const leden = spelersVan(team.waarde);

              return (
                <article key={team.waarde} className="host-team">
                  <header className="host-team-kop">
                    <span className="host-team-icoon">
                      <Icoon naam={team.icoon} grootte={20} />
                    </span>
                    <h2>{team.label}</h2>
                    <span className={leden.length >= SPELERS_PER_TEAM ? "host-teller host-teller-vol" : "host-teller"}>
                      {leden.length}/{SPELERS_PER_TEAM}
                    </span>
                  </header>

                  {leden.length === 0 ? (
                    <p className="host-leeg">Nog geen spelers.</p>
                  ) : (
                    <ul className="host-lijst">
                      {leden.map((speler) => (
                        <li key={speler.id} className="host-speler">
                          <div className="host-speler-tekst">
                            <span className="host-speler-naam">
                              {speler.username}
                              {speler.teamRol ? ` · ${teamRolLabel(speler.teamRol)}` : " · nog geen rol"}
                            </span>
                            <span className="host-speler-email">{speler.email}</span>
                          </div>
                          <button
                            type="button"
                            className="host-verwijder"
                            onClick={() => handleVerwijderen(speler)}
                            disabled={bezigMet !== null}
                          >
                            {bezigMet === speler.id ? "Bezig..." : "Verwijderen"}
                          </button>
                        </li>
                      ))}
                    </ul>
                  )}
                </article>
              );
            })}
          </div>

          {/* Spelers die nog geen team hebben gekozen */}
          <section className="host-zonder">
            <h2>Nog zonder team ({zonderTeam.length})</h2>
            {zonderTeam.length === 0 ? (
              <p className="host-leeg">Iedereen zit in een team.</p>
            ) : (
              <ul className="host-zonder-lijst">
                {zonderTeam.map((speler) => (
                  <li key={speler.id}>
                    <strong>{speler.username}</strong> · {speler.email}
                  </li>
                ))}
              </ul>
            )}
          </section>
        </>
      )}
    </Layout>
  );
}