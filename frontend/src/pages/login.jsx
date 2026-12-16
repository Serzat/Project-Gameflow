import { useState } from "react";
import { Link, useNavigate } from "react-router";
import { login, getMe } from "../api/auth";
import "./login.css";

function Login() {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [showPassword, setShowPassword] = useState(false);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(false);
  const navigate = useNavigate();

  const handleLogin = async (e) => {
    e.preventDefault();
    setError("");
    setLoading(true);

    try {
      await login(email, password);

      // Na het inloggen vragen we op wie er is ingelogd
      const user = await getMe();

      // Doorsturen naar de juiste pagina, op basis van de rol.
      // - De spelbegeleider kiest eerst de modus van het startprofiel.
      // - Een speler zonder team of rol kiest die eerst op het startscherm.
      // - Een speler met team en rol gaat naar het overzicht van zijn resort.
      if (user.roles.includes("Spelbegeleider")) {
        navigate("/startprofiel");
      } else if (!user.team || !user.teamRol) {
        navigate("/startscherm");
      } else {
        navigate("/overzicht");
      }
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="login-page">
      <section className="login-left">
        <div className="login-content">
          <div className="login-brand">
            <h1>RESORT<br />MANAGEMENT</h1>
            <span className="brand-subtitle">
              DE MANAGEMENTSIMULATIE
            </span>
          </div>

          <div className="login-welcome">
            <div className="retro-sun">☀</div>
            <h2>Welkom terug, manager!</h2>
            <p>Log in en ga verder met het spel van jouw team.</p>
          </div>

          <form onSubmit={handleLogin} className="login-form">
            <label htmlFor="email">E-MAILADRES</label>
            <input
              id="email"
              type="email"
              placeholder="jij@voorbeeld.nl"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              required
            />

            <label htmlFor="password">WACHTWOORD</label>
            <div className="password-field">
              <input
                id="password"
                type={showPassword ? "text" : "password"}
                placeholder="Vul je wachtwoord in"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                required
              />
              <button
                type="button"
                className="show-password"
                onClick={() => setShowPassword(!showPassword)}
              >
                {showPassword ? "Verberg" : "Toon"}
              </button>
            </div>

            {error && (
              <p className="login-error" role="alert">
                {error}
              </p>
            )}

            <button type="submit" className="login-button" disabled={loading}>
              {loading ? "BEZIG MET INLOGGEN..." : "INLOGGEN →"}
            </button>
          </form>

          <p className="register-link">
            Nog geen account? <Link to="/register">Doe mee aan het spel</Link>
          </p>
        </div>
      </section>

      <section className="login-right">
        <div className="image-overlay">
          <span>BEHEER JE EIGEN RESORT</span>
        </div>
      </section>
    </div>
  );
}

export default Login;