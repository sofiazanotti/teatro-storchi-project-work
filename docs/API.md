# API Teatro Storchi

Base locale backend: `http://localhost:5283`. Le API del gestionale richiedono la sessione ottenuta con il login demo indicato nel README.

## Autenticazione
- `POST /api/auth/login` — accesso staff.
- `GET /api/auth/me` — utente della sessione corrente.
- `POST /api/auth/logout` — chiusura sessione.

## Gestionale
- `GET /api/theater/events` — catalogo spettacoli.
- `POST /api/theater/events` — creazione spettacolo.
- `GET /api/theater/performances` — repliche e disponibilità.
- `POST /api/theater/performances` — programmazione replica.
- `PATCH /api/theater/performances/{id}/status` — cambio stato replica.
- `GET /api/theater/visitors` — anagrafica visitatori.
- `POST /api/theater/visitors` — nuovo visitatore; email univoca.
- `GET /api/theater/reservations` — prenotazioni.
- `POST /api/theater/reservations` — nuova prenotazione, da 1 a 20 posti, con controllo capienza. Esempio: `{"theaterPerformanceId":1,"theaterVisitorId":2,"seats":2}`.
- `PATCH /api/theater/reservations/{id}/cancel` — annullamento prenotazione e liberazione posti.
- `GET /api/theater/feedback` — valutazioni registrate.
- `POST /api/theater/feedback` — feedback 1-5, solo dopo replica svolta e con prenotazione confermata; un feedback per visitatore e replica.

Risposte principali: `201` creazione riuscita, `204` annullamento riuscito, `400` richiesta o stato non validi, `404` risorsa non trovata, `409` conflitto, per esempio posti insufficienti, email duplicata o feedback già presente.
