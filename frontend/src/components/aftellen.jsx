import { useEffect, useState } from "react";
import "./aftellen.css";

// Groot aftellen in het midden van het scherm: 3, 2, 1, GO!
// "klaar" wordt aangeroepen als het aftellen voorbij is.
export default function Aftellen({ ronde, klaar }) {
  const [getal, setGetal] = useState(3);

  useEffect(() => {
    // Na "GO!" nog even laten staan en dan sluiten
    if (getal === 0) {
      const timer = setTimeout(klaar, 1000);
      return () => clearTimeout(timer);
    }
    const timer = setTimeout(() => setGetal(getal - 1), 900);
    return () => clearTimeout(timer);
  }, [getal, klaar]);

  return (
    <div className="aftellen" role="status" aria-live="assertive">
      {/* key: bij elk nieuw getal speelt de animatie opnieuw */}
      <strong key={getal} className={getal === 0 ? "aftellen-go" : ""}>
        {getal > 0 ? getal : "GO!"}
      </strong>
      <span>{getal > 0 ? `Ronde ${ronde} begint` : "Succes! 🚀"}</span>
    </div>
  );
}
