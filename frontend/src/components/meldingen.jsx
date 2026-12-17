import { useEffect, useRef, useState } from "react";
import "./meldingen.css";

// Hoe lang een pop-up blijft staan (10 seconden), zodat je rustig kunt lezen en op Oké kunt klikken
const ZICHTBAAR_MS = 10000;

// Kijkt naar de spelstatus en maakt een melding als er iets verandert in het spel:
// een nieuwe ronde, nog 1 minuut of een ronde afgelopen.
export function useSpelMeldingen(spelstatus) {
  const [melding, setMelding] = useState(null);
  const vorige = useRef(null);
  const volgendId = useRef(1);

  useEffect(() => {
    if (!spelstatus || spelstatus.isSpelbegeleider) return;
    const { status, rondeNummer, totaalRondes, seconden } = spelstatus;
    const oud = vorige.current;
    vorige.current = { status, rondeNummer, seconden };
    // Eerste keer laden (of pagina ververst): nog niets melden
    if (!oud) return;

    let nieuw = null;
    // Van wachten naar ronde 1: geen pop-up, want dan tellen we af (zie aftellen.jsx)
    if (status === "Actief" && oud.status !== "Wachten" && (oud.status !== "Actief" || oud.rondeNummer !== rondeNummer)) {
      nieuw = { icoon: "🚀", titel: `Ronde ${rondeNummer}`, tekst: `van ${totaalRondes} is gestart. Succes!`, soort: "start" };
    } else if (status === "Actief" && oud.seconden > 60 && seconden <= 60 && seconden > 0) {
      nieuw = { icoon: "⏰", titel: "Nog 1 minuut!", tekst: "Vergeet je beslissingen niet op te slaan.", soort: "haast" };
    } else if (status === "Afgelopen" && oud.status === "Actief") {
      nieuw = { icoon: "✅", titel: `Ronde ${rondeNummer} klaar`, tekst: "Bekijk hoe jouw resort het deed.", soort: "klaar" };
    }
    // Einde van het spel: geen pop-up, want dan ga je meteen naar de eindstand met het podium.
    if (!nieuw) return;

    const id = volgendId.current++;
    setMelding({ ...nieuw, id });
    setTimeout(() => setMelding((huidig) => (huidig?.id === id ? null : huidig)), ZICHTBAAR_MS);
  }, [spelstatus]);

  const sluit = () => setMelding(null);
  return { melding, sluit };
}

// Grote pop-up in het midden van het scherm. Verdwijnt vanzelf, of klik ergens om te sluiten.
export function Meldingen({ melding, sluit }) {
  return (
    <div role="status" aria-live="assertive">
      {melding && (
        <div key={melding.id} className="melding-achtergrond" onClick={sluit}>
          <div className={`melding melding-${melding.soort}`}>
            <span className="melding-icoon" aria-hidden="true">{melding.icoon}</span>
            <strong>{melding.titel}</strong>
            <p>{melding.tekst}</p>
            <button type="button" onClick={sluit}>Oké</button>
          </div>
        </div>
      )}
    </div>
  );
}
