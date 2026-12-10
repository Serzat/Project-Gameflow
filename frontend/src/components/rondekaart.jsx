export default function RondeKaart({ ronde }) {
  const huidig = ronde?.huidig ?? 1;
  const totaal = ronde?.totaal ?? 8;

  return (
    <div className="ov-ronde">
      <div className="ov-ronde-boven">
        <span className="ov-ronde-label">RONDE</span>
        <strong>
          {huidig}
          <small>/{totaal}</small>
        </strong>
      </div>
      <div className="ov-ronde-stappen">
        {Array.from({ length: totaal }).map((_, index) => (
          <span key={index} className={index < huidig ? "ov-stap ov-stap-klaar" : "ov-stap"} />
        ))}
      </div>
    </div>
  );
}
