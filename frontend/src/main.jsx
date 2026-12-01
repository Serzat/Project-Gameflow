import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './index.css'
import App from './App.jsx'
import { Spelbewaking } from './components/spelstatus.jsx'

createRoot(document.getElementById('root')).render(
  <StrictMode>
    <Spelbewaking><App /></Spelbewaking>
  </StrictMode>,
)
