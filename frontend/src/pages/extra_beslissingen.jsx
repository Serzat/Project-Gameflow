import { useState, useEffect } from 'react';
import { useNavigate } from 'react-router';
import './beslissingen.css';
import Layout from '../components/layout';
import TeamStats from '../components/teamstats';
import { RESORT_NAMEN } from '../components/resorts';
import { getOverzicht } from '../api/overzicht';
import { slaExtraBeslissingenOp } from '../api/beslissingen';
const TEAM_MENU = [
  { label: "Overzicht", href: "/overzicht", icoon: "overzicht" },
  { label: "Beslissingen", href: "/beslissingen", icoon: "beslissingen" },
  { label: "Ranglijst", href: "/ranglijst", icoon: "ranglijst" },
  { label: "Feedback", href: "/feedback", icoon: "feedback" },
    { label: "Woordspel", href: "/woordspel", icoon: "woordspel" },
];


export default function ExtraBeslissingen() {

    const [opslaanTekst, setOpslaanTekst] = useState("► Beslissingen opslaan");
    const [doelGroep, setDoelGroep] = useState("Geen");
    const [marketingKanaal, setMarketingKanaal] = useState("Geen");
    const [personeelTraining, setPersoneelTraining] = useState("Geen");
    const [korting, setKorting] = useState("Geen");

    const navigate = useNavigate();

    // Team, ronde en KPI's van de ingelogde speler (zelfde gegevens als het overzicht)
    const [overzicht, setOverzicht] = useState(null);
    const [laadFout, setLaadFout] = useState("");
    const [melding, setMelding] = useState(null); // { tekst, fout }

    useEffect(() => {
        const controller = new AbortController();
        getOverzicht(controller.signal)
            .then(setOverzicht)
            .catch((err) => {
                if (err.name !== "AbortError") setLaadFout(err.message);
            });
        return () => controller.abort();
    }, []);
    
    const handleReset = (e) => {
        e.preventDefault();
        setDoelGroep("Geen");
        setMarketingKanaal("Geen");
        setPersoneelTraining("Geen");
        setKorting("Geen");
    };

    const handleOpslaan = async (e) => {
        e.preventDefault();

        // Team en ronde stuurt de frontend niet mee: die bepaalt de backend
        const extraBeslissingData = {
            doelGroep: doelGroep === "Geen" ? null : doelGroep,
            marketingKanaal: marketingKanaal === "Geen" ? null : marketingKanaal,
            personeelTraining: personeelTraining === "Geen" ? null : personeelTraining,
            korting: korting === "Geen" ? null : parseInt(korting)
        };

        setMelding(null);
        try {
            const result = await slaExtraBeslissingenOp(extraBeslissingData);
            setMelding({ tekst: `Extra beslissingen voor ronde ${result.ronde} zijn opgeslagen.`, fout: false });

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
            kruimel={[`Ronde ${overzicht?.ronde.huidig ?? ""}`, "Extra beslissingen"]}
        >
            <div className="dec-page">

                <div className="h1-ronde-container">
                    <div className="h1-container">
                        <h1>Extra beslissingen</h1>
                        <p>Maak aanvullende keuzes voor deze ronde.</p>
                    </div>
                    <div className="ronde-card">
                        <h2>Ronde {overzicht ? `${overzicht.ronde.huidig}/${overzicht.ronde.totaal}` : "-"}</h2>
                        <p>Deadline: nog niet ingesteld</p>
                    </div>
                </div>

                {laadFout && <p className="dec-melding dec-melding-fout" role="alert">{laadFout}</p>}
                {overzicht && <TeamStats overzicht={overzicht} />}

                <div className="cards-container">
                    {/* Doelgroep */}
                    <div className="card" data-card="doelgroep">
                        <div>
                            <h2>Doelgroep</h2>
                            <p>Kies op welke soort gasten je vooral wilt richten.</p>
                        </div>
                        <div>
                            <label>Keuze</label><br />
                            <select value={doelGroep} onChange={(e) => setDoelGroep(e.target.value)}>
                                <option value="Geen">Geen</option>
                                <option value="gezinnen">gezinnen</option>
                                <option value="Studenten">Studenten</option>
                                <option value="Particulieren">Particulieren</option>
                            </select>
                        </div>
                    </div>

                    {/* Marketingkanaal */}
                    <div className="card" data-card="marketingkanaal">
                        <div>
                            <h2>Marketingkanaal</h2>
                            <p>Kies waar je jouw resort vooral wilt promoten.</p>
                        </div><br />
                        <div>
                            <label>Keuze</label><br />
                            <select value={marketingKanaal} onChange={(e) => setMarketingKanaal(e.target.value)}>
                                <option value="Geen">Geen</option>
                                <option value="Instagram">Instagram</option>
                                <option value="Facebook">Facebook</option>
                                <option value="X">X</option>
                                <option value="Threads">Threads</option>
                            </select>
                        </div>
                    </div>

                    {/* Personeeltraining */}
                    <div className="card" data-card="personeeltraining">
                        <div>
                            <h2>Personeeltraining</h2>
                            <p>Bepaal hoeveel training je personeel krijgt.</p>
                        </div><br />
                        <div>
                            <label>Keuze</label><br />
                            <select value={personeelTraining} onChange={(e) => setPersoneelTraining(e.target.value)}>
                                <option value="Geen">Geen</option>
                                <option value="Basis">Basis (€ 50)</option>
                                <option value="Gemiddeld">Gemiddeld (€ 100)</option>
                                <option value="Hoog">Hoog (€ 200)</option>
                            </select>
                        </div>
                    </div>

                    {/* Korting */}
                    <div className="card" data-card="korting">
                        <div>
                            <h2>Korting</h2>
                            <p>Kies hoeveel korting je deze ronde aanbiedt.</p>
                        </div><br />
                        <div>
                            <label>Keuze</label><br />
                            <select value={korting} onChange={(e) => setKorting(e.target.value)}>
                                <option value="Geen">Geen</option>
                                <option value="10">10%</option>
                                <option value="15">15%</option>
                                <option value="20">20%</option>
                                <option value="25">25%</option>
                            </select>
                        </div>
                    </div>
                </div>

                <div className="info-card-extra-beslissingen-container">
                    <h3>Deze extra beslissingen zijn optioneel. Marketingkanalen werken alleen met een marketingbudget. Instagram past bij jong volwassenen, Facebook bij ouderen of gezinnen, X bij particulieren en Threads bij studenten.</h3>
                    <p>Ze kunnen invloed hebben op bezettingsgraad, gasttevredenheid, personeelsresultaten en winst.</p>
                </div>

                {melding && (
                    <p className={melding.fout ? "dec-melding dec-melding-fout" : "dec-melding"} role="status">
                        {melding.tekst}
                    </p>
                )}

                <div className="button-container-extra-beslissingen">
                    <div className="button-container-left">
                        <button data-card="meer-beslissingen" onClick={() => navigate("/beslissingen")}>⬅ Standaard beslissingen</button>
                    </div>
                    <div className="button-container-right">
                        <button data-card="resetten" onClick={handleReset}>Resetten</button>
                        <button data-card="extra-beslissingen-opslaan" onClick={handleOpslaan}>{opslaanTekst}</button>
                    </div>
                </div>
            </div>
        </Layout>
    );
}