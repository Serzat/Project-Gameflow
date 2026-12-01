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
      // - Een speler zonder team kiest eerst een team op het startscherm.
      // - Een speler met team gaat naar het overzicht van zijn resort.
      if (user.roles.includes("Spelbegeleider")) {
        navigate("/startprofiel");
      } else if (!user.team) {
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
              YOUR PARADISE AWAITS
            </span>
          </div>

          <div className="login-welcome">
            <div className="retro-sun">☀</div>
            <h2>Welcome Back!</h2>
            <p>Ready for another day in paradise?</p>
          </div>

          <form onSubmit={handleLogin} className="login-form">
            <label htmlFor="email">EMAIL ADDRESS</label>
            <input
              id="email"
              type="email"
              placeholder="you@example.com"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              required
            />

            <label htmlFor="password">PASSWORD</label>
            <div className="password-field">
              <input
                id="password"
                type={showPassword ? "text" : "password"}
                placeholder="Enter your password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                required
              />
              <button
                type="button"
                className="show-password"
                onClick={() => setShowPassword(!showPassword)}
              >
                {showPassword ? "Hide" : "Show"}
              </button>
            </div>

            <a href="/forgot-password" className="forgot-link">
              Forgot password?
            </a>

            {error && (
              <p className="login-error" role="alert">
                {error}
              </p>
            )}

            <button type="submit" className="login-button" disabled={loading}>
              {loading ? "LOGGING IN..." : "LOG IN →"}
            </button>
          </form>

          <p className="register-link">
            New to paradise? <Link to="/register">Sign up</Link>
          </p>
        </div>
      </section>

      <section className="login-right">
        <div className="image-overlay">
          <span>WELCOME TO PARADISE</span>
        </div>
      </section>
    </div>
  );
}

export default Login;