import "./resortsfeer.css";

// Bewegende achtergrond in de sfeer van je eigen resort (alleen voor de sier, dus aria-hidden).
// Winter: vallende sneeuw. Beach: zon en golven. Cruise: zee met een schommelend schip. City: skyline met lichtjes.
// De plek en snelheid van elk stukje volgen uit het nummer, zodat het er elke keer hetzelfde uitziet.
export default function ResortSfeer({ resort }) {
  if (resort === "winter") {
    return (
      <div className="sfeer sfeer-winter" aria-hidden="true">
        {Array.from({ length: 28 }, (_, i) => (
          <span
            key={i}
            className="sfeer-sneeuw"
            style={{
              left: `${(i * 37) % 100}%`,
              animationDuration: `${8 + (i % 5) * 2}s`,
              animationDelay: `${-(i * 1.3) % 12}s`,
              width: `${4 + (i % 3) * 3}px`,
              height: `${4 + (i % 3) * 3}px`,
            }}
          />
        ))}
      </div>
    );
  }

  if (resort === "beach") {
    return (
      <div className="sfeer sfeer-beach" aria-hidden="true">
        <span className="sfeer-zon" />
        <span className="sfeer-golf sfeer-golf-achter" />
        <span className="sfeer-golf sfeer-golf-voor" />
      </div>
    );
  }

  if (resort === "cruise") {
    return (
      <div className="sfeer sfeer-cruise" aria-hidden="true">
        <span className="sfeer-schip">🛳️</span>
        <span className="sfeer-golf sfeer-golf-achter" />
        <span className="sfeer-golf sfeer-golf-voor" />
      </div>
    );
  }

  if (resort === "city") {
    return (
      <div className="sfeer sfeer-city" aria-hidden="true">
        <div className="sfeer-skyline">
          {[60, 110, 80, 150, 95, 130, 70, 120, 90, 140, 75, 105].map((hoogte, i) => (
            <span key={i} className="sfeer-gebouw" style={{ height: `${hoogte}px` }}>
              {Array.from({ length: Math.floor(hoogte / 30) }, (_, j) => (
                <i key={j} style={{ animationDelay: `${(i * 0.7 + j * 1.1) % 5}s` }} />
              ))}
            </span>
          ))}
        </div>
      </div>
    );
  }

  return null;
}
