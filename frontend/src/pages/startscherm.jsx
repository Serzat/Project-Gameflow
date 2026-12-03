import { useEffect, useState } from "react";
import { useNavigate } from "react-router";
import { getMe } from "../api/auth";
import { getTeams, kiesTeam } from "../api/teams";
import Icoon from "../components/icoon";
import "./startscherm.css";

// De vier resorts waaruit een speler kan kiezen
const RESORTS = [
  { waarde: "beach", label: "Beach resort", icoon: "zon", uitleg: "Zon, zee en strand." },
  { waarde: "winter", label: "Winter resort", icoon: "sneeuw", uitleg: "Sneeuw, skiën en après-ski." },
  { waarde: "cruise", label: "Cruise resort", icoon: "anker", uitleg: "Een drijvend hotel op zee." },
  { waarde: "city", label: "City resort", icoon: "stad", uitleg: "Midden in een drukke stad." },
];

export default function Startscherm() {
  const navigate = useNavigate();

  const [gebruiker, setGebruiker] = useState(null);
  const [teams, setTeams] = useState([]);
  const [status, setStatus] = useState("loading"); // loading, error, success
  const [gekozen, setGekozen] = useState("");
  const [bezig, setBezig] = useState(false);
  const [fout, setFout] = useState("");

  // Bij het openen: wie is er ingelogd, en hoe vol zijn de teams?
  useEffect(() => {
    const controller = new AbortController();

    async function laden() {
      try {
        const ik = await getMe();

        // De spelbegeleider kiest geen team
        if (ik.roles.includes("Spelbegeleider")) {
          navigate("/startprofiel");
          return;
        }

        // Een speler met team hoeft hier niet te zijn
        if (ik.team) {
          navigate("/overzicht");
          return;
        }

        setGebruiker(ik);
        setTeams(await getTeams(controller.signal));
        setStatus("success");
      } catch (err) {
        if (err.name === "AbortError") return;

        // Niet ingelogd? Terug naar de loginpagina
        if (err.status === 401) {
          navigate("/");
          return;
        }
        setStatus("error");
      }
    }

    laden();
    return () => controller.abort();
  }, [navigate]);

  // Zoek de bezetting van één resorttype
  const bezettingVan = (type) => teams.find((t) => t.resortType === type);

  // De speler bevestigt zijn keuze
  const handleBevestigen = async () => {
    setBezig(true);
    setFout("");
    try {
      await kiesTeam(gekozen);
      navigate("/overzicht");
    } catch (err) {
      setFout(err.message);
      // Misschien is het team net vol geraakt: haal de bezetting opnieuw op
      try {
        setTeams(await getTeams());
      } catch {
        // niet erg, de melding staat er al
      }
    } finally {
      setBezig(false);
    }
  };

  return (
    <div className="ss-page">
      <header className="ss-header">
        <span className="ss-brand">RESORT MANAGEMENT</span>
        <span className="ss-deco">✦ JOUW AVONTUUR BEGINT ✦</span>
        <h1>Kies je resort</h1>
        <p>
          {gebruiker ? `Welkom, ${gebruiker.username}! ` : ""}
          Een team bestaat uit 3 spelers. Je kunt maar één keer kiezen.
        </p>
      </header>

      {status === "loading" && <p className="ss-melding">De teams worden geladen...</p>}

      {status === "error" && (
        <p className="ss-melding ss-melding-fout" role="alert">
          De teams konden niet worden geladen. Draait de backend?
        </p>
      )}

      {status === "success" && (
        <>
          <div className="ss-kaarten">
            {RESORTS.map((resort) => {
              const bezetting = bezettingVan(resort.waarde);
              const aantal = bezetting?.aantalSpelers ?? 0;
              const maximum = bezetting?.maximum ?? 3;
              const vol = bezetting?.vol ?? false;
              const actief = gekozen === resort.waarde;

              let klassen = "ss-kaart";
              if (actief) klassen += " ss-kaart-actief";
              if (vol) klassen += " ss-kaart-vol";

              return (
                <button
                  key={resort.waarde}
                  type="button"
                  className={klassen}
                  onClick={() => setGekozen(resort.waarde)}
                  disabled={vol || bezig}
                  aria-pressed={actief}
                >
                  <span className="ss-icoon">
                    <Icoon naam={resort.icoon} grootte={32} />
                  </span>
                  <span className="ss-kaart-titel">{resort.label}</span>
                  <span className="ss-kaart-uitleg">{resort.uitleg}</span>

                  {/* Eén bolletje per plek in het team */}
                  <span className="ss-plekken" aria-hidden="true">
                    {Array.from({ length: maximum }, (_, i) => (
                      <span key={i} className={i < aantal ? "ss-plek ss-plek-bezet" : "ss-plek"} />
                    ))}
                  </span>
                  <span className="ss-aantal">
                    {vol ? "Vol" : `${aantal}/${maximum} spelers`}
                  </span>
                </button>
              );
            })}
          </div>

          {fout && (
            <p className="ss-melding ss-melding-fout" role="alert">
              {fout}
            </p>
          )}

          <button
            type="button"
            className="ss-bevestig"
            onClick={handleBevestigen}
            disabled={!gekozen || bezig}
          >
            {bezig
              ? "BEZIG..."
              : gekozen
                ? `KIES ${RESORTS.find((r) => r.waarde === gekozen).label.toUpperCase()} →`
                : "KIES EERST EEN RESORT"}
          </button>
        </>
      )}
    </div>
  );
}