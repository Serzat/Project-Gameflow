import { useState, useEffect } from 'react';
import { useNavigate } from 'react-router';
import './beslissingen.css';
import Layout from '../components/layout';
import TeamStats from '../components/teamstats';
import { RESORT_NAMEN } from '../components/resorts';
import { getOverzicht } from '../api/overzicht';
import { slaBeslissingenOp } from '../api/beslissingen';
// NIEUW: vaste prijzen; de backend valideert en berekent de werkelijke kosten.
const INVESTERINGEN = { Geen: 0, Bar: 300, Gym: 400, "Spa & Wellness": 800, Casino: 1000 };
const MAATREGELEN = { Geen: 0, "Slimme aansturing en verlichting": 150, "Ventilatie en waterbesparing": 250, Isolatie: 400, "Zonnepanelen installeren": 600 };
const TEAM_MENU = [
  { label: "Overzicht", href: "/overzicht", icoon: "overzicht" },
  { label: "Beslissingen", href: "/beslissingen", icoon: "beslissingen" },
  { label: "Ranglijst", href: "/ranglijst", icoon: "ranglijst" },
  { label: "Feedback", href: "/feedback", icoon: "feedback" },
    { label: "Woordspel", href: "/woordspel", icoon: "woordspel" },
];


export default function Beslissingen() {

    const [opslaanTekst, setOpslaanTekst] = useState("► Beslissingen opslaan");
    const [kamerprijs, setKamerprijs] = useState("");
    const [marketingBudget, setMarketingBudget] = useState("0");
    const [marketingFocus, setMarketingFocus] = useState("Alle doelgroepen");
    const [aantalMedewerkers, setAantalMedewerkers] = useState("2");
    const [typeInvestering, setTypeInvestering] = useState("Geen");
    const [duurzaamheidMaatregel, setDuurzaamheidMaatregel] = useState("Geen");
    const [onderhoudsNiveau, setOnderhoudsNiveau] = useState("Minimaal");

    const navigate = useNavigate();

    // Team, ronde en KPI's van de ingelogde speler (zelfde gegevens als het overzicht)
    const [overzicht, setOverzicht] = useState(null);
    const [laadFout, setLaadFout] = useState("");
    const [melding, setMelding] = useState(null); // { tekst, fout }

    useEffect(() => {
        const controller = new AbortController();
        getOverzicht(controller.signal)
            .then((data) => {
                setOverzicht(data);
                setKamerprijs(String(data.kpis.find(k => k.key === "kamerprijs")?.waarde ?? data.team.startprijs));
                setAantalMedewerkers(String(data.team.aantalMedewerkers));
            })
            .catch((err) => {
                if (err.name !== "AbortError") setLaadFout(err.message);
            });
        return () => controller.abort();
    }, []);

    const startprijs = overzicht?.team.startprijs ?? 45;
    const prijzen = [-5, 0, 5, 10].map(verschil => startprijs + verschil);

    const handleReset = (e) => {
        e.preventDefault();
        setKamerprijs(String(overzicht?.team.startprijs ?? 45));
        setMarketingBudget("0");
        setMarketingFocus("Alle doelgroepen");
        setAantalMedewerkers(String(overzicht?.team.aantalMedewerkers ?? 2));
        setTypeInvestering("Geen");
        setDuurzaamheidMaatregel("Geen");
        setOnderhoudsNiveau("Minimaal");
    };

    const handleOpslaan = async (e) => {
        e.preventDefault();
        // Team en ronde stuurt de frontend niet mee: die bepaalt de backend
        const beslissingData = {
            kamerprijs: parseFloat(kamerprijs) || 0,
            marketingBudget: parseFloat(marketingBudget) || 0,
            marketingFocus: marketingFocus,
            aantalMedewerkers: parseInt(aantalMedewerkers) || 0,
            typeInvestering: typeInvestering,
            investeringKosten: INVESTERINGEN[typeInvestering],
            duurzaamheidMaatregel: duurzaamheidMaatregel,
            duurzaamheidKosten: MAATREGELEN[duurzaamheidMaatregel],
            onderhoudsNiveau: onderhoudsNiveau
        };

        setMelding(null);
        try {
            const result = await slaBeslissingenOp(beslissingData);
            setMelding({ tekst: `Beslissingen voor ronde ${result.ronde} zijn opgeslagen.`, fout: false });

            // Tekst tijdelijk veranderen naar Opgeslagen!
            setOpslaanTekst("Opgeslagen!");
            setTimeout(() => {
                setOpslaanTekst("► Beslissingen opslaan");
            }, 2000);

        } catch (error) {
            setMelding({ tekst: error.message, fout: true });
        }
    };

    return (
        <Layout
            menuItems={TEAM_MENU}
            gebruiker={{
                naam: overzicht?.team.speler ?? "",
                rol: RESORT_NAMEN[overzicht?.team.resortType] ?? "Speler",
            }}
            kruimel={[`Ronde ${overzicht?.ronde.huidig ?? ""}`, "Beslissingen"]}
        >
            <div className="dec-page">

                <div className="h1-ronde-container">
                    <div className="h1-container">
                        <h1>Beslissingen</h1>
                        <p>Maak hier de beslissingen voor de huidige ronde.</p>
                    </div>
                    <div className="ronde-card">
                        <h2>Ronde {overzicht ? `${overzicht.ronde.huidig}/${overzicht.ronde.totaal}` : "-"}</h2>
                        <p>Beslissingen kunnen alleen tijdens de actieve ronde worden opgeslagen.</p>
                    </div>
                </div>

                {laadFout && <p className="dec-melding dec-melding-fout" role="alert">{laadFout}</p>}
                {overzicht && <TeamStats overzicht={overzicht} />}

                <div className="cards-container">
                    {/* Kamerprijs */}
                    <div className="card" data-card="kamerprijs">
                        <div>
                            <h2>Kamerprijs</h2>
                            <p>Bepaal de gemiddelde prijs per kamer per nacht.</p>
                        </div>
                        <div>
                            <label>Prijs per nacht (€)</label><br />
                            <select value={kamerprijs} onChange={(e) => setKamerprijs(e.target.value)}>
                                {prijzen.map(prijs => <option key={prijs} value={prijs}>€ {prijs}</option>)}
                            </select>
                        </div>
                    </div>

                    {/* Marketing */}
                    <div className="card" data-card="marketing">
                        <div>
                            <h2>Marketing</h2>
                            <p>Stel het marketingbudget in voor deze ronde.</p>
                        </div><br />
                        <div className="field-container">
                            <div>
                                <label>Marketingbudget (€)</label><br />
                                <select value={marketingBudget} onChange={(e) => setMarketingBudget(e.target.value)}>
                                    {[0, 100, 200, 300].map(budget => <option key={budget} value={budget}>€ {budget}</option>)}
                                </select>
                            </div>
                            <div>
                                <label>Marketing focus.</label><br />
                                <select value={marketingFocus} onChange={(e) => setMarketingFocus(e.target.value)}>
                                    <option value="Alle doelgroepen">Alle Doelgroepen</option>
                                    <option value="Jong volwassenen">Jong volwassenen</option>
                                    <option value="Ouderen">Ouderen</option>
                                </select>
                            </div>
                        </div>
                    </div>

                    {/* Personeel */}
                    <div className="card" data-card="personeel">
                        <div>
                            <h2>Personeel</h2>
                            <p>Pas het aantal medewerkers aan.</p>
                        </div><br />
                        <div>
                            <label>Aantal medewerkers.</label><br />
                            <select value={aantalMedewerkers} onChange={(e) => setAantalMedewerkers(e.target.value)}>
                                {[1, 2, 3, 4, 5, 6].map(aantal => <option key={aantal} value={aantal}>{aantal}</option>)}
                            </select>
                        </div>
                    </div>

                    {/* Investeringen */}
                    <div className="card" data-card="investering">
                        <div>
                            <h2>Investeringen</h2>
                            <p>Investeer in nieuwe faciliteiten of uitbreidingen.</p>
                        </div><br />
                        <div className="field-container">
                            <div>
                                <label>Type investering</label><br />
                                <select value={typeInvestering} onChange={(e) => setTypeInvestering(e.target.value)}>
                                    {Object.entries(INVESTERINGEN).map(([naam, kosten]) => <option key={naam} value={naam}>{naam} (€ {kosten})</option>)}
                                </select>
                            </div>
                            <div>
                                <label>Kosten (€)</label><br />
                                <p>€ {INVESTERINGEN[typeInvestering]} (eenmalig)</p><small>Eerder gekozen? Dan € 0.</small>
                            </div>
                        </div>
                    </div>

                    {/* Duurzaamheid */}
                    <div className="card" data-card="duurzaamheid">
                        <div>
                            <h2>Duurzaamheid</h2>
                            <p>Kies een duurzaamheidsmaatregel.</p>
                        </div><br />
                        <div className="field-container">
                            <div>
                                <label>Maatregel</label><br />
                                <select value={duurzaamheidMaatregel} onChange={(e) => setDuurzaamheidMaatregel(e.target.value)}>
                                    {Object.entries(MAATREGELEN).map(([naam, kosten]) => <option key={naam} value={naam}>{naam} (€ {kosten})</option>)}
                                </select>
                            </div>
                            <div>
                                <label>Kosten (€)</label><br />
                                <p>€ {MAATREGELEN[duurzaamheidMaatregel]} (eenmalig)</p><small>Eerder gekozen? Dan € 0.</small>
                            </div>
                        </div>
                    </div>

                    {/* Onderhoud & Service */}
                    <div className="card" data-card="onderhoud&service">
                        <div>
                            <h2>Onderhoud & Service</h2>
                            <p>Kies het onderhoudsniveau voor kamers en faciliteiten.</p>
                        </div><br />
                        <div>
                            <label>Onderhoudsniveau</label><br />
                            <select value={onderhoudsNiveau} onChange={(e) => setOnderhoudsNiveau(e.target.value)}>
                                <option value="Minimaal">Minimaal (€ 50)</option>
                                <option value="Normaal">Normaal (€ 100)</option>
                                <option value="Maximaal">Maximaal (€ 200)</option>
                            </select>
                        </div>
                    </div>
                </div>

                {melding && (
                    <p className={melding.fout ? "dec-melding dec-melding-fout" : "dec-melding"} role="status">
                        {melding.tekst}
                    </p>
                )}

                <div className="button-container">
                    <button data-card="resetten" onClick={handleReset}>Resetten</button>
                    <button data-card="beslissingen-opslaan" onClick={handleOpslaan} disabled={!overzicht}>{opslaanTekst}</button>
                    <button data-card="meer-beslissingen" onClick={() => navigate("/extra-beslissingen")}>Meer beslissingen ➜</button>
                </div>
            </div>
        </Layout>
    );
}