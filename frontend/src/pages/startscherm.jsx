import { useEffect, useState } from "react";
import { useNavigate } from "react-router";
import { getMe } from "../api/auth";
import { getTeams, kiesTeam } from "../api/teams";
import Icoon from "../components/icoon";
import { TEAMROLLEN } from "../components/teamrollen";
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
  const [gekozenRol, setGekozenRol] = useState("");
  // Spelers van vóór de teamrollen hebben al een team maar nog geen rol:
  // hun team ligt vast, ze kiezen alleen nog een rol
  const [vastTeam, setVastTeam] = useState("");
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

        // Een speler met team én rol hoeft hier niet te zijn
        if (ik.team && ik.teamRol) {
          navigate("/overzicht");
          return;
        }

        // Wel een team, nog geen rol: het team staat al gekozen
        if (ik.team) {
          setVastTeam(ik.team);
          setGekozen(ik.team);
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

  // Is een rol in het gekozen resort al door iemand anders gekozen?
  const rolBezet = (rol, lijst = teams) =>
    lijst.find((t) => t.resortType === gekozen)?.bezetteRollen?.includes(rol) ?? false;

  // Ander resort gekozen: de rolkeuze hoort bij het oude resort, dus leegmaken
  const kiesResort = (waarde) => {
    if (waarde !== gekozen) setGekozenRol("");
    setGekozen(waarde);
    setFout("");
  };

  // De speler bevestigt zijn keuze
  const handleBevestigen = async () => {
    setBezig(true);
    setFout("");
    try {
      await kiesTeam(gekozen, gekozenRol);
      navigate("/overzicht");
    } catch (err) {
      setFout(err.message);
      // Misschien is het team of de rol net door iemand anders gekozen:
      // haal de bezetting opnieuw op
      try {
        const nieuw = await getTeams();
        setTeams(nieuw);
        if (rolBezet(gekozenRol, nieuw)) setGekozenRol("");
      } catch {
        // niet erg, de melding staat er al
      }
    } finally {
      setBezig(false);
    }
  };

  const gekozenResort = RESORTS.find((r) => r.waarde === gekozen);
  const gekozenRolInfo = TEAMROLLEN.find((r) => r.waarde === gekozenRol);

  let knopTekst = "KIES EERST EEN RESORT";
  if (bezig) knopTekst = "BEZIG...";
  else if (gekozenResort && !gekozenRolInfo) knopTekst = "KIES NU JE ROL";
  else if (gekozenResort && gekozenRolInfo) {
    knopTekst = `KIES ${gekozenResort.label.toUpperCase()} ALS ${gekozenRolInfo.label.toUpperCase()} →`;
  }

  return (
    <div className="ss-page">
      <header className="ss-header">
        <span className="ss-brand">RESORT MANAGEMENT</span>
        <span className="ss-deco">✦ JOUW AVONTUUR BEGINT ✦</span>
        <h1>{vastTeam ? "Kies je rol" : "Kies je resort"}</h1>
        <p>
          {gebruiker ? `Welkom, ${gebruiker.username}! ` : ""}
          Een team bestaat uit 3 spelers met elk een eigen rol. Je kunt maar één keer kiezen.
        </p>
        {vastTeam && (
          <p>Je zit al in het {gekozenResort?.label}. Kies nog een rol die vrij is.</p>
        )}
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
              // Met een vast team kan alleen dat team gekozen zijn (ook als het vol is)
              const uit = vastTeam ? resort.waarde !== vastTeam : vol;

              let klassen = "ss-kaart";
              if (actief) klassen += " ss-kaart-actief";
              if (uit) klassen += " ss-kaart-vol";

              return (
                <button
                  key={resort.waarde}
                  type="button"
                  className={klassen}
                  onClick={() => kiesResort(resort.waarde)}
                  disabled={uit || bezig}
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

          {/* Pas na het kiezen van een resort: welke rol neem je in dat team? */}
          {gekozenResort && (
            <section className="ss-rollen-blok" aria-labelledby="ss-rollen-titel">
              <h2 id="ss-rollen-titel" className="ss-rollen-titel">
                Jouw rol in het {gekozenResort.label}
              </h2>
              <div className="ss-rollen">
                {TEAMROLLEN.map((rol) => {
                  const bezet = rolBezet(rol.waarde);
                  const actief = gekozenRol === rol.waarde;

                  let klassen = "ss-kaart ss-rol";
                  if (actief) klassen += " ss-kaart-actief";
                  if (bezet) klassen += " ss-kaart-vol";

                  return (
                    <button
                      key={rol.waarde}
                      type="button"
                      className={klassen}
                      onClick={() => setGekozenRol(rol.waarde)}
                      disabled={bezet || bezig}
                      aria-pressed={actief}
                    >
                      <span className="ss-icoon ss-icoon-klein">
                        <Icoon naam={rol.icoon} grootte={22} />
                      </span>
                      <span className="ss-kaart-titel">{rol.label}</span>
                      <span className="ss-kaart-uitleg">{rol.uitleg}</span>
                      <span className="ss-aantal">{bezet ? "Bezet" : "Vrij"}</span>
                    </button>
                  );
                })}
              </div>
            </section>
          )}

          {fout && (
            <p className="ss-melding ss-melding-fout" role="alert">
              {fout}
            </p>
          )}

          <button
            type="button"
            className="ss-bevestig"
            onClick={handleBevestigen}
            disabled={!gekozen || !gekozenRol || bezig}
          >
            {knopTekst}
          </button>
        </>
      )}
    </div>
  );
}
