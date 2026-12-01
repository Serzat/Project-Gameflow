import { createContext, useContext, useEffect, useState } from "react";
import { getSpelstatus } from "../api/spelstatus";
import "./spelstatus.css";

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
    status = data.rondeNummer === data.totaalRondes ? "Voltooid" : "Afgelopen";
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
    return <div className="spel-timer"><strong>Competitie afgelopen</strong></div>;
  }
  return null;
}

const SPELER_PAGINAS = ["/overzicht", "/beslissingen", "/extra-beslissingen", "/feedback", "/ranglijst", "/host"];
const ACTIEVE_PAGINAS = ["/overzicht", "/beslissingen", "/extra-beslissingen", "/ranglijst"];

function SpelersScherm({ children, pad }) {
  const { spelstatus, fout } = useSpelstatus();
  const zoek = new URLSearchParams(window.location.search);
  let bestemming = null;
  // De ranglijst blijft op elk moment toegankelijk voor ingelogde gebruikers.
  if (spelstatus && !spelstatus.isSpelbegeleider && pad !== "/ranglijst") {
    if (spelstatus.status === "Actief" && !ACTIEVE_PAGINAS.includes(pad)) bestemming = "/overzicht";
    if (["Afgelopen", "Voltooid"].includes(spelstatus.status)) {
      if (pad !== "/feedback" || zoek.get("competitie") !== String(spelstatus.competitieId) ||
          zoek.get("team") !== String(spelstatus.teamId) || zoek.get("ronde") !== String(spelstatus.rondeNummer)) {
        bestemming = `/feedback?competitie=${spelstatus.competitieId}&team=${spelstatus.teamId}&ronde=${spelstatus.rondeNummer}`;
      }
    }
  }
  useEffect(() => {
    if (bestemming) window.location.replace(bestemming);
  }, [bestemming]);

  if (bestemming) return <div className="spel-wacht"><p>Volgend scherm wordt geladen…</p></div>;
  if (fout) return <div className="spel-wacht"><h1>Spelstatus niet beschikbaar</h1><p>{fout.status === 401 ? "Log eerst in." : "Verbinding met de backend wordt opnieuw geprobeerd."}</p><a href="/">Naar inloggen</a></div>;
  if (!spelstatus) return <div className="spel-wacht"><p>Spelstatus ophalen…</p></div>;
  if (pad === "/ranglijst") {
    return <SpelstatusContext.Provider value={spelstatus}>{children}</SpelstatusContext.Provider>;
  }
  if (spelstatus.isSpelbegeleider) return children;
  if (spelstatus.status === "Geen competitie" || spelstatus.status === "Wachten") {
    return <div className="spel-wacht"><h1>Wachten op de spelbegeleider</h1><p>{spelstatus.competitieNaam || "Er is nog geen competitie voor jouw team."}</p><p>{spelstatus.status === "Wachten" ? "De eerste ronde is nog niet gestart." : "Zodra jouw team kan deelnemen, wordt het spel beschikbaar."}</p><a href="/ranglijst">Bekijk de ranglijst</a><a href="/">Naar inloggen</a></div>;
  }
  return <SpelstatusContext.Provider value={spelstatus}>{children}</SpelstatusContext.Provider>;
}

export function Spelbewaking({ children }) {
  const pad = window.location.pathname;
  return SPELER_PAGINAS.includes(pad) ? <SpelersScherm pad={pad}>{children}</SpelersScherm> : children;
}
