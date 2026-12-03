import { useEffect, useState } from "react";
import Layout from "../components/layout";
import Icoon from "../components/icoon";
import { getMe } from "../api/auth";
import "./overzicht.css";
import "./woordspel.css";

const TEAM_MENU = [
    { label: "Overzicht", href: "/overzicht", icoon: "overzicht" },
    { label: "Beslissingen", href: "/beslissingen", icoon: "beslissingen" },
    { label: "Ranglijst", href: "/ranglijst", icoon: "ranglijst" },
    { label: "Host", href: "/host", icoon: "host" },
    { label: "Feedback", href: "/feedback", icoon: "feedback" },
    { label: "Woordspel", href: "/woordspel", icoon: "woordspel" },
];

const HOST_MENU = [
    { label: "Startprofiel", href: "/startprofiel", icoon: "profiel" },
    { label: "Competitie", href: "/competitie", icoon: "host" },
    { label: "Spelers", href: "/host", icoon: "host" },
    { label: "Beslissingen", href: "/beslissingen-overzicht", icoon: "beslissingen" },
    { label: "Ranglijst", href: "/ranglijst", icoon: "ranglijst" },
    { label: "Woordspel", href: "/woordspel", icoon: "woordspel" },
];

const RESORT_LABELS = {
    beach: "Beach resort",
    winter: "Winter resort",
    cruise: "Cruise resort",
    city: "City resort",
};

export default function Woordspel() {
    const [gebruiker, setGebruiker] = useState({ naam: "", rol: "" });
    const [spel, setSpel] = useState(null);
    const [letter, setLetter] = useState("");
    const [woordPoging, setWoordPoging] = useState("");
    const [foutmelding, setFoutmelding] = useState("");

    async function startNieuwSpel() {
        setFoutmelding("");
        try {
            const res = await fetch("/api/woordspel/start");
            if (!res.ok) {
                setFoutmelding("Kon geen nieuw woord ophalen.");
                return;
            }
            const data = await res.json();
            setSpel(data);
            setLetter("");
            setWoordPoging("");
        } catch {
            setFoutmelding("Verbinding met de server mislukt.");
        }
    }

    useEffect(() => {
        startNieuwSpel();

        getMe()
            .then((user) => {
                setGebruiker({
                    naam: user.username ?? "",
                    rol: RESORT_LABELS[user.team] ?? "Speler",
                });
            })
            .catch(() => {});
    }, []);

    async function verstuurLetter(e) {
        e.preventDefault();
        if (!spel || !letter.trim()) return;
        setFoutmelding("");

        const res = await fetch("/api/woordspel/raad", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({
                spelId: spel.spelId,
                letter: letter.trim(),
                geradenLetters: spel.geradenLetters,
                foutPogingen: spel.foutPogingen,
            }),
        });

        if (res.ok) {
            setSpel(await res.json());
            setLetter("");
        } else {
            setFoutmelding("Ongeldige letter.");
        }
    }

    async function verstuurWoord(e) {
        e.preventDefault();
        if (!spel || !woordPoging.trim()) return;
        setFoutmelding("");

        const res = await fetch("/api/woordspel/raad", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({
                spelId: spel.spelId,
                woordPoging: woordPoging.trim(),
                geradenLetters: spel.geradenLetters,
                foutPogingen: spel.foutPogingen,
            }),
        });

        if (res.ok) {
            setSpel(await res.json());
            setWoordPoging("");
        } else {
            setFoutmelding("Kon het woord niet controleren.");
        }
    }

    const klaar = spel ? spel.gewonnen || spel.verloren : false;

    return (
        <Layout
            menuItems={TEAM_MENU}
            gebruiker={gebruiker}
            kruimel={["Woordspel"]}
        >
            <section className="ov-kop">
                <div>
                    <span className="ov-deco">WACHTKAMER MINIGAME</span>
                    <h1>Woordspel</h1>
                    <p>Raad het spel.</p>
                </div>

                <div className="ov-kop-acties">
                    <a href="/overzicht" className="ov-knop-primair">
                        NAAR OVERZICHT
                        <Icoon naam="pijlRechts" grootte={16} />
                    </a>
                </div>
            </section>

            {foutmelding && (
                <p className="ov-melding ov-melding-fout">{foutmelding}</p>
            )}

            {!spel && !foutmelding && (
                <p className="ov-melding">Woord wordt opgehaald…</p>
            )}

            {spel && (
                <section className="ws-kaart">
                    <div className="ws-status-balk">
            <span>
              <strong>Lengte:</strong> {spel.lengte} letters
            </span>
                        <span>
              <strong>Pogingen over:</strong> {spel.overigePogingen}
            </span>
                        <button
                            type="button"
                            onClick={startNieuwSpel}
                            className="ws-knop-secundair"
                        >
                            RESET / NIEUW WOORD
                        </button>
                    </div>

                    <div className="ws-vakjes" aria-label="Te raden woord">
                        {spel.vakjes.map((vak) => (
                            <div
                                key={vak.index}
                                className={`ws-vakje ${vak.geraden ? "ws-vakje-juist" : ""}`}
                            >
                                {vak.geraden ? vak.letter : ""}
                            </div>
                        ))}
                    </div>

                    {!klaar && (
                        <>
                            <form onSubmit={verstuurLetter} className="ws-form-rij">
                                <input
                                    type="text"
                                    maxLength={1}
                                    placeholder="Raad één letter"
                                    value={letter}
                                    onChange={(e) => setLetter(e.target.value)}
                                    className="ws-input"
                                />
                                <button type="submit" className="ws-knop">
                                    CHECK LETTER
                                </button>
                            </form>

                            <form onSubmit={verstuurWoord} className="ws-form-rij">
                                <input
                                    type="text"
                                    placeholder="Of raad het hele woord..."
                                    value={woordPoging}
                                    onChange={(e) => setWoordPoging(e.target.value)}
                                    className="ws-input"
                                />
                                <button type="submit" className="ws-knop">
                                    RAAD WOORD
                                </button>
                            </form>
                        </>
                    )}

                    {spel.feedback && <p className="ws-feedback">{spel.feedback}</p>}
                    {spel.gewonnen && (
                        <p className="ws-feedback">
                            Gewonnen! Je hebt het hele woord geraden.
                        </p>
                    )}
                    {spel.verloren && (
                        <p className="ws-feedback">
                            Helaas, op! Het woord was <strong>{spel.oplossing}</strong>.
                        </p>
                    )}

                    {spel.geradenLetters.length > 0 && (
                        <p className="ws-hint">
                            Geraden letters: {spel.geradenLetters.join(", ")}
                        </p>
                    )}

                    {klaar && (
                        <button
                            type="button"
                            onClick={startNieuwSpel}
                            className="ws-knop"
                            style={{ marginTop: "12px" }}
                        >
                            NIEUW WOORD
                        </button>
                    )}
                </section>
            )}
        </Layout>
    );
}