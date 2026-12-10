import { useEffect, useRef, useState } from "react";
import "./strandsprint.css";

const BREEDTE = 720;
const HOOGTE = 200;
const GROND = 170; // y-positie van het zand
const ZWAARTEKRACHT = 0.6;
const SPRONGKRACHT = -11;
const START_SNELHEID = 5;

const SPELER = { x: 60, breedte: 28, hoogte: 44 };

// De obstakels die op het strand kunnen staan
const OBSTAKELS = [
  { soort: "stoel", breedte: 36, hoogte: 26 },
  { soort: "palm", breedte: 26, hoogte: 48 },
];

// Hoogste score bewaren in de browser (mag mislukken, dan beginnen we bij 0)
function leesHoogste() {
  try {
    return Number(localStorage.getItem("strandsprint-hoogste")) || 0;
  } catch {
    return 0;
  }
}

function bewaarHoogste(score) {
  try {
    localStorage.setItem("strandsprint-hoogste", String(score));
  } catch {
    // niet erg
  }
}

// Een nieuw, leeg spel
function nieuwSpel() {
  return {
    y: GROND - SPELER.hoogte, // bovenkant van de speler
    snelheidY: 0,
    opGrond: true,
    obstakels: [],
    volgendeIn: 60, // aantal frames tot het volgende obstakel
    snelheid: START_SNELHEID,
    frames: 0,
  };
}

// Twee rechthoeken overlappen? (met een kleine marge, zodat het eerlijk voelt)
function botsen(a, b) {
  const marge = 5;
  return (
    a.x + marge < b.x + b.breedte &&
    a.x + a.breedte - marge > b.x &&
    a.y + marge < b.y + b.hoogte &&
    a.y + a.hoogte > b.y + marge
  );
}

// ===== TEKENEN =====

function tekenAchtergrond(ctx) {
  // Lucht
  ctx.fillStyle = "#fbf6ec";
  ctx.fillRect(0, 0, BREEDTE, HOOGTE);

  // Zon
  ctx.fillStyle = "#f8d9a6";
  ctx.beginPath();
  ctx.arc(BREEDTE - 200, 60, 24, 0, Math.PI * 2);
  ctx.fill();

  // Zand
  ctx.fillStyle = "#efe3cb";
  ctx.fillRect(0, GROND, BREEDTE, HOOGTE - GROND);
  ctx.strokeStyle = "#dccdae";
  ctx.lineWidth = 2;
  ctx.beginPath();
  ctx.moveTo(0, GROND);
  ctx.lineTo(BREEDTE, GROND);
  ctx.stroke();
}

function tekenSpeler(ctx, y, frames, opGrond) {
  const x = SPELER.x;

  // Benen (wisselen tijdens het rennen)
  ctx.strokeStyle = "#264f4b";
  ctx.lineWidth = 4;
  ctx.lineCap = "round";
  const stap = opGrond ? Math.sin(frames / 4) * 5 : 3;
  ctx.beginPath();
  ctx.moveTo(x + 10, y + 32);
  ctx.lineTo(x + 10 + stap, y + 44);
  ctx.moveTo(x + 18, y + 32);
  ctx.lineTo(x + 18 - stap, y + 44);
  ctx.stroke();

  // Lijf (oranje shirt)
  ctx.fillStyle = "#f49a32";
  ctx.fillRect(x + 6, y + 14, 16, 20);

  // Hoofd
  ctx.fillStyle = "#264f4b";
  ctx.beginPath();
  ctx.arc(x + 14, y + 8, 7, 0, Math.PI * 2);
  ctx.fill();

  // Koffer in de hand
  ctx.fillStyle = "#a55f14";
  ctx.fillRect(x + 21, y + 24, 9, 8);
}

function tekenObstakel(ctx, obstakel) {
  const { x, y, breedte, hoogte } = obstakel;

  if (obstakel.soort === "stoel") {
    // Strandstoel: schuine leuning en zitting
    ctx.strokeStyle = "#327b81";
    ctx.lineWidth = 4;
    ctx.beginPath();
    ctx.moveTo(x, y + hoogte);
    ctx.lineTo(x + breedte * 0.35, y);
    ctx.moveTo(x + breedte * 0.25, y + hoogte * 0.6);
    ctx.lineTo(x + breedte, y + hoogte * 0.6);
    ctx.lineTo(x + breedte, y + hoogte);
    ctx.stroke();
  } else {
    // Palmboom: stam en drie bladeren
    ctx.fillStyle = "#a55f14";
    ctx.fillRect(x + breedte / 2 - 3, y + 10, 6, hoogte - 10);
    ctx.fillStyle = "#4f8a4a";
    ctx.beginPath();
    ctx.ellipse(x + breedte / 2 - 9, y + 8, 12, 5, -0.4, 0, Math.PI * 2);
    ctx.ellipse(x + breedte / 2 + 9, y + 8, 12, 5, 0.4, 0, Math.PI * 2);
    ctx.ellipse(x + breedte / 2, y + 4, 5, 10, 0, 0, Math.PI * 2);
    ctx.fill();
  }
}

function tekenTekst(ctx, spel, status, hoogste) {
  ctx.fillStyle = "#264f4b";
  ctx.font = "bold 16px 'DM Sans', sans-serif";
  ctx.textAlign = "right";
  const score = Math.floor(spel.frames / 6);
  ctx.fillText(`Score ${score}   Beste ${hoogste}`, BREEDTE - 16, 26);

  ctx.textAlign = "center";
  if (status === "start") {
    ctx.font = "bold 18px 'DM Sans', sans-serif";
    ctx.fillText("Druk op spatie (of klik) om te starten", BREEDTE / 2, 90);
  }
  if (status === "over") {
    ctx.font = "bold 22px 'DM Sans', sans-serif";
    ctx.fillText("Game over!", BREEDTE / 2, 80);
    ctx.font = "16px 'DM Sans', sans-serif";
    ctx.fillText("Druk op spatie om opnieuw te spelen", BREEDTE / 2, 106);
  }
}

// ===== COMPONENT =====

export default function StrandSprint() {
  const canvasRef = useRef(null);
  const [status, setStatus] = useState("start"); // "start" | "bezig" | "over"
  const [hoogste, setHoogste] = useState(leesHoogste);

  useEffect(() => {
    const canvas = canvasRef.current;
    const ctx = canvas.getContext("2d");

    let spel = nieuwSpel();
    let huidigeStatus = "start";
    let beste = leesHoogste();
    let frameId;

    function zetStatus(nieuw) {
      huidigeStatus = nieuw;
      setStatus(nieuw);
    }

    // Spatie of klik: starten, of springen als het spel al loopt
    function actie() {
      if (huidigeStatus !== "bezig") {
        spel = nieuwSpel();
        zetStatus("bezig");
        return;
      }
      if (spel.opGrond) {
        spel.snelheidY = SPRONGKRACHT;
        spel.opGrond = false;
      }
    }

    // Eén stap van het spel: rekenen en tekenen
    function stap() {
      if (huidigeStatus === "bezig") {
        spel.frames += 1;
        spel.snelheid = START_SNELHEID + spel.frames / 600; // langzaam sneller

        // Zwaartekracht
        spel.snelheidY += ZWAARTEKRACHT;
        spel.y += spel.snelheidY;
        if (spel.y >= GROND - SPELER.hoogte) {
          spel.y = GROND - SPELER.hoogte;
          spel.snelheidY = 0;
          spel.opGrond = true;
        }

        // Nieuw obstakel?
        spel.volgendeIn -= 1;
        if (spel.volgendeIn <= 0) {
          const soort = OBSTAKELS[Math.floor(Math.random() * OBSTAKELS.length)];
          spel.obstakels.push({ ...soort, x: BREEDTE, y: GROND - soort.hoogte });
          spel.volgendeIn = 55 + Math.floor(Math.random() * 60);
        }

        // Obstakels naar links schuiven, en weghalen als ze uit beeld zijn
        spel.obstakels.forEach((o) => (o.x -= spel.snelheid));
        spel.obstakels = spel.obstakels.filter((o) => o.x + o.breedte > 0);

        // Botsing?
        const speler = { x: SPELER.x, y: spel.y, breedte: SPELER.breedte, hoogte: SPELER.hoogte };
        if (spel.obstakels.some((o) => botsen(speler, o))) {
          const score = Math.floor(spel.frames / 6);
          if (score > beste) {
            beste = score;
            bewaarHoogste(score);
            setHoogste(score);
          }
          zetStatus("over");
        }
      }

      tekenAchtergrond(ctx);
      spel.obstakels.forEach((o) => tekenObstakel(ctx, o));
      tekenSpeler(ctx, spel.y, spel.frames, spel.opGrond);
      tekenTekst(ctx, spel, huidigeStatus, beste);

      frameId = requestAnimationFrame(stap);
    }

    // Spatie of pijltje omhoog. Niet als je in een invoerveld typt.
    function toetsIngedrukt(e) {
      const typtInVeld = ["INPUT", "TEXTAREA", "SELECT"].includes(e.target.tagName);
      if (typtInVeld) return;
      if (e.code === "Space" || e.code === "ArrowUp") {
        e.preventDefault(); // anders scrolt de pagina naar beneden
        actie();
      }
    }

    window.addEventListener("keydown", toetsIngedrukt);
    canvas.addEventListener("pointerdown", actie);
    frameId = requestAnimationFrame(stap);

    // Opruimen als het wachtscherm verdwijnt (bijv. omdat de ronde start)
    return () => {
      cancelAnimationFrame(frameId);
      window.removeEventListener("keydown", toetsIngedrukt);
      canvas.removeEventListener("pointerdown", actie);
    };
  }, []);

  return (
    <section className="ss-sprint" aria-label="Minigame Strandsprint">
      <div className="ss-sprint-kop">
        <strong>Strandsprint</strong>
        <span>Beste score: {hoogste}</span>
      </div>
      <canvas ref={canvasRef} width={BREEDTE} height={HOOGTE} className="ss-sprint-canvas" />
      <p className="ss-sprint-uitleg">
        {status === "bezig"
          ? "Spring met de spatiebalk over de strandstoelen en palmbomen."
          : "Spatiebalk of klik om te starten. Het spel stopt vanzelf als de ronde begint."}
      </p>
    </section>
  );
}
