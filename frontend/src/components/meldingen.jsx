import { useEffect, useRef, useState } from "react";
import "./meldingen.css";

const ZICHTBAAR_MS = 4500;

// Kijkt naar de spelstatus en maakt een melding als er iets verandert in het spel:
// een nieuwe ronde, nog 1 minuut, een ronde afgelopen of het hele spel afgelopen.
export function useSpelMeldingen(spelstatus) {
  const [meldingen, setMeldingen] = useState([]);
  const vorige = useRef(null);
  const volgendId = useRef(1);

  useEffect(() => {
    if (!spelstatus || spelstatus.isSpelbegeleider) return;
    const { status, rondeNummer, totaalRondes, seconden } = spelstatus;
    const oud = vorige.current;
    vorige.current = { status, rondeNummer, seconden };
    // Eerste keer laden (of pagina ververst): nog niets melden
    if (!oud) return;

    let tekst = null;
    if (status === "Actief" && (oud.status !== "Actief" || oud.rondeNummer !== rondeNummer)) {
      tekst = `🚀 Ronde ${rondeNummer} van ${totaalRondes} is gestart!`;
    } else if (status === "Actief" && oud.seconden > 60 && seconden <= 60 && seconden > 0) {
      tekst = "⏰ Nog 1 minuut! Vergeet je beslissingen niet op te slaan.";
    } else if (status === "Afgelopen" && oud.status === "Actief") {
      tekst = `✅ Ronde ${rondeNummer} is afgelopen. Bekijk je feedback!`;
    } else if (status === "Voltooid" && oud.status !== "Voltooid") {
      tekst = "🏆 Het spel is afgelopen! Bekijk de eindstand.";
    }
    if (!tekst) return;

    const id = volgendId.current++;
    setMeldingen((lijst) => [...lijst, { id, tekst }]);
    setTimeout(() => setMeldingen((lijst) => lijst.filter((m) => m.id !== id)), ZICHTBAAR_MS);
  }, [spelstatus]);

  const sluit = (id) => setMeldingen((lijst) => lijst.filter((m) => m.id !== id));
  return { meldingen, sluit };
}

// Toont de meldingen rechtsboven in beeld. Ze verdwijnen vanzelf na een paar seconden.
export function Meldingen({ meldingen, sluit }) {
  return (
    <div className="meldingen" role="status" aria-live="polite">
      {meldingen.map((melding) => (
        <div key={melding.id} className="melding">
          <span>{melding.tekst}</span>
          <button type="button" onClick={() => sluit(melding.id)} aria-label="Melding sluiten">×</button>
        </div>
      ))}
    </div>
  );
}
