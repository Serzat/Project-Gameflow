import { createContext, useCallback, useContext, useEffect, useRef, useState } from "react";
import { useLocation, useNavigate, Link } from "react-router";
import { getSpelstatus } from "../api/spelstatus";
import { getMe, logout } from "../api/auth";
import Icoon from "./icoon";
import "./spelstatus.css";
import StrandSprint from "./strandsprint";
import Introductie from "./introductie";
import Aftellen from "./aftellen";
import { useSpelMeldingen, Meldingen } from "./meldingen";

const SpelstatusContext = createContext(null);
export const useSpelstatusContext = () => useContext(SpelstatusContext);

// De tijd van de server is leidend. Tussen verzoeken telt de browser af.
export function useSpelstatus(competitieId = null, ingeschakeld = true) {
  const [meting, setMeting] = useState(null);
  const [fout, setFout] = useState(null);
  const [tik, setTik] = useState(() => performance.now());

  useEffect(() => {
    if (!ingeschakeld) return;
    let gestopt = false;
    let timeout;
    const controller = new AbortController();
    async function laden() {
      try {
        const data = await getSpelstatus(competitieId, controller.signal);
        if (gestopt) return;
        const ontvangen = performance.now();
        setMeting({ data, ontvangen, competitieId });
        setTik(ontvangen);
        setFout(null);
      } catch (err) {
        if (gestopt) return;
        setFout(err);
      } finally {
        if (!gestopt) timeout = setTimeout(laden, 1000);
      }
    }
    laden();
    const timer = setInterval(() => setTik(performance.now()), 250);
    return () => {
      gestopt = true;
      clearTimeout(timeout);
      clearInterval(timer);
      controller.abort();
    };
  }, [competitieId, ingeschakeld]);

  if (!ingeschakeld || !meting || meting.competitieId !== competitieId || fout) {
    return { spelstatus: null, fout: ingeschakeld ? fout : null };
  }
  const { data, ontvangen } = meting;
  const nu = Date.parse(data.serverTijdUtc) + Math.max(0, tik - ontvangen);
  const seconden = data.eindtijdUtc
    ? Math.max(0, Math.ceil((Date.parse(data.eindtijdUtc) - nu) / 1000)) : 0;
  let status = data.status;
  if (status === "Actief" && seconden === 0) {
    // NIEUW: wacht op de backend totdat alle KPI-resultaten zijn opgeslagen.
    status = "Actief";
  }
  return { spelstatus: { ...data, status, seconden, nu }, fout: null };
}

export function formatTijd(seconden) {
  return `${String(Math.floor(seconden / 60)).padStart(2, "0")}:${String(seconden % 60).padStart(2, "0")}`;
}

export function RondeTimer({ spelstatus }) {
  if (!spelstatus) return null;
  if (spelstatus.status === "Wachten") {
    return <div className="spel-timer"><strong>Wachten op ronde 1</strong></div>;
  }
  if (spelstatus.status === "Actief") {
    return <div className={`spel-timer${spelstatus.seconden <= 30 ? " spel-timer-laatste" : ""}`}>
      <span>Ronde {spelstatus.rondeNummer}/{spelstatus.totaalRondes} · Resterende tijd</span>
      <strong role="timer">{formatTijd(spelstatus.seconden)}</strong>
    </div>;
  }
  if (spelstatus.status === "Afgelopen") {
    return <div className="spel-timer"><span>Ronde {spelstatus.rondeNummer} afgelopen</span><strong>Wachten op ronde {spelstatus.rondeNummer + 1}</strong></div>;
  }
  if (spelstatus.status === "Voltooid") {
    return <div className="spel-timer"><strong>Competitie afgelopen</strong><Link to="/eindstand">Bekijk de eindstand</Link></div>;
  }
  return null;
}

// Knoppen onderaan het wachtscherm: ranglijst, woordspel en uitloggen
function WachtKnoppen() {
  const navigate = useNavigate();

  // Eerst de backend het inlog-cookie laten verwijderen, daarna naar het inlogscherm
  async function uitloggen() {
    try {
      await logout();
    } catch {
      // Al uitgelogd? Dan gewoon door naar het inlogscherm.
    }
    navigate("/", { replace: true });
  }

  return (
    <nav className="spel-wacht-knoppen" aria-label="Wat kun je doen tijdens het wachten?">
      <Link to="/ranglijst" className="spel-wacht-knop">
        <span className="spel-wacht-knop-icoon"><Icoon naam="ranglijst" /></span>
        <strong>Bekijk de ranglijst</strong>
        <small>Wie staat er bovenaan?</small>
      </Link>
      <Link to="/woordspel" className="spel-wacht-knop">
        <span className="spel-wacht-knop-icoon"><Icoon naam="woordspel" /></span>
        <strong>Speel het woordspel</strong>
        <small>Raad het woord voordat het spel begint</small>
      </Link>
      <button type="button" onClick={uitloggen} className="spel-wacht-knop spel-wacht-knop-rustig">
        <span className="spel-wacht-knop-icoon"><Icoon naam="logout" /></span>
        <strong>Uitloggen</strong>
        <small>Inloggen met een ander account</small>
      </button>
    </nav>
  );
}

const SPELER_PAGINAS = ["/overzicht", "/beslissingen", "/extra-beslissingen", "/feedback", "/ranglijst", "/eindstand"];
// Deze pagina's blijven altijd bereikbaar, ook als het spel je naar een ander scherm zou sturen
const ALTIJD_OPEN = ["/ranglijst", "/eindstand"];
const ACTIEVE_PAGINAS = ["/overzicht", "/beslissingen", "/extra-beslissingen", "/ranglijst"];

function SpelersScherm({ children, pad, search }) {
  const navigate = useNavigate();
  const { spelstatus, fout } = useSpelstatus();
  const { melding, sluit } = useSpelMeldingen(spelstatus);
  const zoek = new URLSearchParams(search);
  let bestemming = null;
  // De ranglijst en de eindstand blijven op elk moment toegankelijk voor ingelogde gebruikers.
  if (spelstatus && !spelstatus.isSpelbegeleider && !ALTIJD_OPEN.includes(pad)) {
    if (spelstatus.status === "Actief" && !ACTIEVE_PAGINAS.includes(pad)) bestemming = "/overzicht";
    // Laatste ronde klaar: iedereen gaat meteen naar de eindstand met het podium.
    // Vanaf de eindstand mag je nog wel zelf naar de feedback van de laatste ronde.
    if (spelstatus.status === "Voltooid" && pad !== "/feedback") bestemming = "/eindstand";
    // NIEUW: na verwerking automatisch naar de feedback van de juiste ronde.
    if (spelstatus.status === "Afgelopen") {
      if (pad !== "/feedback" || zoek.get("competitie") !== String(spelstatus.competitieId) ||
          zoek.get("team") !== String(spelstatus.teamId) || zoek.get("ronde") !== String(spelstatus.rondeNummer)) {
        bestemming = `/feedback?competitie=${spelstatus.competitieId}&team=${spelstatus.teamId}&ronde=${spelstatus.rondeNummer}`;
      }
    }
  }
  useEffect(() => {
    if (bestemming) navigate(bestemming, { replace: true });
  }, [bestemming, navigate]);

  // Op het moment dat het spel klaar is, gaat iedereen naar de eindstand, ook wie op de ranglijst stond.
  const vorigeStatus = useRef(null);
  useEffect(() => {
    if (!spelstatus || spelstatus.isSpelbegeleider) return;
    const wasBezig = vorigeStatus.current && vorigeStatus.current !== "Voltooid";
    vorigeStatus.current = spelstatus.status;
    if (wasBezig && spelstatus.status === "Voltooid" && pad !== "/eindstand") navigate("/eindstand");
  }, [spelstatus, pad, navigate]);

  // Van wachten naar de eerste ronde: groot aftellen (3, 2, 1, GO!)
  const [aftellen, setAftellen] = useState(false);
  const statusVoorAftellen = useRef(null);
  useEffect(() => {
    if (!spelstatus || spelstatus.isSpelbegeleider) return;
    const oud = statusVoorAftellen.current;
    statusVoorAftellen.current = spelstatus.status;
    if (oud === "Wachten" && spelstatus.status === "Actief") setAftellen(true);
  }, [spelstatus]);
  // useCallback: dezelfde functie bij elke render, anders begint het aftellen steeds opnieuw
  const stopAftellen = useCallback(() => setAftellen(false), []);

  if (bestemming) return <div className="spel-wacht"><p>Volgend scherm wordt geladen…</p></div>;
  if (fout) return <div className="spel-wacht"><h1>Spelstatus niet beschikbaar</h1><p>{fout.status === 401 ? "Log eerst in." : "Verbinding met de backend wordt opnieuw geprobeerd."}</p><Link to="/">Naar inloggen</Link></div>;
  if (!spelstatus) return <div className="spel-wacht"><p>Spelstatus ophalen…</p></div>;
  // Pagina met de spelstatus erbij, plus de pop-up meldingen
  const metStatus = (
    <SpelstatusContext.Provider value={spelstatus}>
      {children}
      <Meldingen melding={melding} sluit={sluit} />
      {aftellen && <Aftellen ronde={spelstatus.rondeNummer} klaar={stopAftellen} />}
    </SpelstatusContext.Provider>
  );
  if (ALTIJD_OPEN.includes(pad)) return metStatus;
  if (spelstatus.isSpelbegeleider) return children;
  if (spelstatus.status === "Geen competitie" || spelstatus.status === "Wachten") {
    return <div className="spel-wacht"><span className="spel-wacht-live"><i aria-hidden="true" />Wachten op de start</span><h1>Wachten op de spelbegeleider</h1><p>{spelstatus.competitieNaam || "Er is nog geen competitie voor jouw team."}</p><p>{spelstatus.status === "Wachten" ? "De eerste ronde is nog niet gestart." : "Zodra jouw team kan deelnemen, wordt het spel beschikbaar."}</p><Introductie competitieId={spelstatus.competitieId} totaalRondes={spelstatus.totaalRondes} /><StrandSprint /><WachtKnoppen /></div>;
  }
  return metStatus;
}

// Controleer de rol voordat het startprofiel wordt getoond.
function StartprofielBewaking({ children }) {
  const [toegang, setToegang] = useState(null);
  useEffect(() => {
    let gestopt = false;
    getMe().then(account => {
      if (!gestopt) setToegang(account.roles.includes("Spelbegeleider"));
    }).catch(() => {
      if (!gestopt) setToegang(false);
    });
    return () => { gestopt = true; };
  }, []);
  if (toegang === null) return <div className="spel-wacht"><p>Toegang controleren…</p></div>;
  if (!toegang) return <div className="spel-wacht"><h1>Alleen de spelbegeleider heeft toegang.</h1><Link to="/">Naar inloggen</Link></div>;
  return children;
}

export function Spelbewaking({ children }) {
  const { pathname, search } = useLocation();
  if (pathname === "/startprofiel") return <StartprofielBewaking>{children}</StartprofielBewaking>;
  return SPELER_PAGINAS.includes(pathname) ? <SpelersScherm pad={pathname} search={search}>{children}</SpelersScherm> : children;
}
