import { useState } from "react";
import { Link, useNavigate } from "react-router";
import { signup } from "../api/auth";
import "./register.css";

function Register() {
  const [username, setUsername] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(false);
  const navigate = useNavigate();

  const handleRegister = async (e) => {
    e.preventDefault();
    setError("");

    if (password !== confirmPassword) {
      setError("De wachtwoorden zijn niet hetzelfde.");
      return;
    }

    // Zelfde regels als de backend: minstens 8 tekens, een kleine letter en een cijfer
    if (password.length < 8 || !/[a-z]/.test(password) || !/[0-9]/.test(password)) {
      setError("Je wachtwoord moet minstens 8 tekens hebben, met een kleine letter en een cijfer.");
      return;
    }

    setLoading(true);

    try {
      const user = await signup(username, email, password);

      alert(`Je account is aangemaakt! Welkom, ${user.username}. Je kunt nu inloggen.`);

      // Na registreren naar de loginpagina
      navigate("/");
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="register-page">
      <section className="register-left">
        <div className="register-content">

          <div className="register-brand">
            <h1>
              RESORT<br />
              MANAGEMENT
            </h1>

            <span className="register-subtitle">
              DE MANAGEMENTSIMULATIE
            </span>
          </div>

          <div className="register-welcome">
            <div className="register-sun">☀</div>
            <h2>Word resortmanager!</h2>
            <p>Maak een account, kies je team en neem samen de beslissingen.</p>
          </div>

          <form
            className="register-form"
            onSubmit={handleRegister}
          >
            <label htmlFor="username">GEBRUIKERSNAAM</label>
            <input
              id="username"
              type="text"
              placeholder="Kies een gebruikersnaam"
              value={username}
              onChange={(e) => setUsername(e.target.value)}
              autoComplete="username"
              minLength={3}
              maxLength={30}
              required
            />

            <label htmlFor="register-email">
              E-MAILADRES
            </label>
            <input
              id="register-email"
              type="email"
              placeholder="jij@voorbeeld.nl"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              autoComplete="email"
              required
            />

            <label htmlFor="register-password">
              WACHTWOORD
            </label>
            <input
              id="register-password"
              type="password"
              placeholder="Min. 8 tekens, met een kleine letter en een cijfer"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              autoComplete="new-password"
              minLength={8}
              required
            />

            <label htmlFor="confirm-password">
              HERHAAL WACHTWOORD
            </label>
            <input
              id="confirm-password"
              type="password"
              placeholder="Typ je wachtwoord nog een keer"
              value={confirmPassword}
              onChange={(e) => setConfirmPassword(e.target.value)}
              autoComplete="new-password"
              required
            />

            {error && (
              <p className="register-error" role="alert">
                {error}
              </p>
            )}

            <button
              type="submit"
              className="register-button"
              disabled={loading}
            >
              {loading ? "ACCOUNT AANMAKEN..." : "ACCOUNT AANMAKEN →"}
            </button>
          </form>

          <p className="register-login-link">
            Heb je al een account?{" "}
            <Link to="/">Log in</Link>
          </p>

        </div>

      </section>

      <section className="register-right">
        <div className="register-image-overlay">
          <span>8 RONDES · 4 RESORTS · 1 WINNAAR</span>
        </div>
      </section>
    </div>
  );
}

export default Register;