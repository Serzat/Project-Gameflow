import { useEffect, useState } from "react";
import Layout from "../components/layout";
import Icoon from "../components/icoon";
import { RESORT_NAMEN } from "../components/resorts";
import { getBeslissingenOverzicht } from "../api/beslissingen";
import "./beslissingen_overzicht.css";

// Menu van de spelbegeleider
const BEGELEIDER_MENU = [
  { label: "Startprofiel", href: "/startprofiel", icoon: "profiel" },
  { label: "Competitie", href: "/competitie", icoon: "host" },
  { label: "Spelers", href: "/host", icoon: "host" },
  { label: "Beslissingen", href: "/beslissingen-overzicht", icoon: "beslissingen" },
  { label: "Ranglijst", href: "/ranglijst", icoon: "ranglijst" },
  { label: "Woordspel", href: "/woordspel", icoon: "woordspel" },
];

const RESORT_ICONEN = { beach: "zon", winter: "sneeuw", cruise: "anker", city: "stad" };

const euro = (waarde) => `€ ${Number(waarde).toLocaleString("nl-NL")}`;

// De rijen van de tabel: welke beslissing, en hoe je de waarde laat zien
const RIJEN = [
  { groep: "Standaard beslissingen" },
  { label: "Kamerprijs", toon: (b) => euro(b.kamerprijs) },
  { label: "Extra kamers", toon: (b) => b.extraKamers ?? 0 },
  { label: "Marketingbudget", toon: (b) => euro(b.marketingBudget) },
  { label: "Marketingfocus", toon: (b) => b.marketingFocus },
  { label: "Medewerkers", toon: (b) => b.aantalMedewerkers },
  { label: "Investering", toon: (b) => `${b.typeInvestering} (${euro(b.investeringKosten)})` },
  { label: "Duurzaamheid", toon: (b) => `${b.duurzaamheidMaatregel} (${euro(b.duurzaamheidKosten)})` },
  { label: "Onderhoud", toon: (b) => b.onderhoudsNiveau },
  { groep: "Extra beslissingen" },
  { label: "Doelgroep", toon: (b) => b.doelGroep ?? "Geen" },
  { label: "Marketingkanaal", toon: (b) => b.marketingKanaal ?? "Geen" },
  { label: "Personeeltraining", toon: (b) => b.personeelTraining ?? "Geen" },
  { label: "Energiecontract", toon: (b) => b.energiecontract ?? "Grijs" },
  { label: "Gastenprogramma", toon: (b) => b.gastenprogramma ?? "Geen" },
  { label: "Budgetverdeling", toon: (b) => b.budgetVerdeling },
  { label: "Korting", toon: (b) => (b.korting ? `${b.korting}%` : "Geen") },
];

export default function BeslissingenOverzicht() {
  const [ronde, setRonde] = useState(1);
  const [overzicht, setOverzicht] = useState(null);
  const [status, setStatus] = useState("loading"); // loading, error, success
  const [fout, setFout] = useState("");
  const [vernieuw, setVernieuw] = useState(0); // ophogen = opnieuw ophalen

  // Ophalen bij het openen, bij een andere ronde en bij "Vernieuwen"
  useEffect(() => {
    const controller = new AbortController();

    getBeslissingenOverzicht(ronde, controller.signal)
      .then((data) => {
        setOverzicht(data);
        setStatus("success");
      })
      .catch((err) => {
        if (err.name === "AbortError") return;
        setFout(err.message);
        setStatus("error");
      });

    return () => controller.abort();
  }, [ronde, vernieuw]);

  // Een andere ronde kiezen of vernieuwen: eerst "laden" tonen, dan ophalen
  const kiesRonde = (nummer) => {
    setStatus("loading");
    setRonde(nummer);
  };

  const vernieuwen = () => {
    setStatus("loading");
    setVernieuw((v) => v + 1);
  };

  const aantalRondes = overzicht?.aantalRondes ?? 8;
  const aantalIngediend = overzicht?.teams.filter((t) => t.ingediend).length ?? 0;

  return (
    <Layout
      menuItems={BEGELEIDER_MENU}
      gebruiker={{ naam: "Spelbegeleider", rol: "Beheerder" }}
      kruimel={["Spel", "Beslissingen"]}
    >
      <section className="bo-kop">
        <div>
          <h1>Beslissingen per ronde</h1>
          <p>Bekijk wat elk team in een ronde heeft besloten.</p>
        </div>
        <button type="button" className="bo-vernieuw" onClick={vernieuwen}>
          Vernieuwen
        </button>
      </section>

      {/* RONDEKIEZER */}
      <div className="bo-rondes" role="group" aria-label="Kies een ronde">
        {Array.from({ length: aantalRondes }, (_, i) => i + 1).map((nummer) => (
          <button
            key={nummer}
            type="button"
            className={nummer === ronde ? "bo-ronde bo-ronde-actief" : "bo-ronde"}
            aria-pressed={nummer === ronde}
            onClick={() => kiesRonde(nummer)}
          >
            Ronde {nummer}
          </button>
        ))}
      </div>

      {status === "loading" && <p className="bo-melding">Beslissingen laden...</p>}

      {status === "error" && (
        <p className="bo-melding bo-melding-fout" role="alert">
          {fout}
        </p>
      )}

      {status === "success" && (
        <>
          <p className="bo-samenvatting">
            <strong>
              {overzicht.competitieNaam ? `Competitie: ${overzicht.competitieNaam}` : "Nog geen competitie"}
            </strong>
            {" · "}
            {aantalIngediend} van de {overzicht.teams.length} teams hebben in ronde {overzicht.ronde} beslissingen ingediend.
          </p>

          <div className="bo-tabel-wrapper">
            <table className="bo-tabel">
              <thead>
                <tr>
                  <th scope="col">Beslissing</th>
                  {overzicht.teams.map((team) => (
                    <th scope="col" key={team.resortType}>
                      <span className="bo-team">
                        <span className="bo-team-icoon">
                          <Icoon naam={RESORT_ICONEN[team.resortType]} grootte={16} />
                        </span>
                        {RESORT_NAMEN[team.resortType] ?? team.resortType}
                      </span>
                      <span className={team.ingediend ? "bo-badge bo-badge-ok" : "bo-badge"}>
                        {team.ingediend ? "Ingediend" : "Nog niet ingediend"}
                      </span>
                    </th>
                  ))}
                </tr>
              </thead>
              <tbody>
                {RIJEN.map((rij) =>
                  rij.groep ? (
                    <tr key={rij.groep} className="bo-groep">
                      <th colSpan={overzicht.teams.length + 1} scope="colgroup">{rij.groep}</th>
                    </tr>
                  ) : (
                    <tr key={rij.label}>
                      <th scope="row">{rij.label}</th>
                      {overzicht.teams.map((team) => (
                        <td key={team.resortType} className={team.ingediend ? "" : "bo-leeg"}>
                          {team.ingediend ? rij.toon(team.beslissing) : "—"}
                        </td>
                      ))}
                    </tr>
                  )
                )}
              </tbody>
            </table>
          </div>
        </>
      )}
    </Layout>
  );
}