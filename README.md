# Teatro Storchi – Gestionale culturale

Prototipo didattico per la digitalizzazione di alcuni processi di un teatro: catalogazione degli spettacoli, programmazione delle repliche, gestione dei visitatori, prenotazioni e raccolta feedback.

Il caso di studio usa il Teatro Storchi di Modena, sede reale di attività culturali. Il prototipo non è un sistema ufficiale né è collegato a Emilia Romagna Teatro Fondazione. I titoli, le date, le capienze, i prezzi, i visitatori e le prenotazioni contrassegnati **Demo** sono dati sintetici fittizi creati solo per mostrare il funzionamento.

Riferimenti istituzionali: [Teatro Storchi sul sito del Comune di Modena](https://www.comune.modena.it/vivere-modena/luoghi/cultura/teatro-storchi) e [Emilia Romagna Teatro](https://modena.emiliaromagnateatro.com/).

## Architettura e tecnologie

- Frontend: Vue 3, Vuetify 4 e Vite.
- Backend: ASP.NET Core Web API con controller MVC e C#.
- Persistenza: Entity Framework Core e SQLite.
- Comunicazione: API REST con payload JSON.
- Chiavi primarie: `Id` numerici; le relazioni usano chiavi esterne basate su ID.

## Struttura del repository

```text
backend/TeatroStorchi.Api/
  Controllers/       API MVC: ricezione HTTP, validazione e orchestrazione
  Contracts/Theater/ DTO usati per richieste e risposte JSON
  Data/              TheaterDbContext, migrazioni EF Core e seed demo
  Models/            Entità del dominio e relazioni
  Program.cs         Configurazione e avvio dell'applicazione
frontend/src/
  App.vue            Schermate e interazione utente
  services/api.js    Client HTTP verso le API
  main.js            Avvio Vue e configurazione Vuetify
  style.css          Stili globali
```

Il flusso di una prenotazione è: `App.vue` raccoglie i dati -> `services/api.js` invia una richiesta HTTP a `/api/theater/reservations` -> `TheaterController` controlla visitatore, replica e capienza -> `TheaterDbContext` salva tramite Entity Framework Core -> SQLite persiste i record. Il proxy Vite configurato in `vite.config.js` inoltra `/api` al backend su `localhost:5283`.

La soluzione è una Single Page Application: il backend usa controller MVC per esporre le API; la vista è l'applicazione Vue/Vuetify separata, non una vista Razor di ASP.NET.


## Processi implementati

- **Catalogo spettacoli**: titolo, categoria, descrizione, durata e pubblicazione.
- **Programmazione**: repliche con data, sede, capienza, prezzo e stato.
- **Visitatori**: anagrafica con email univoca.
- **Prenotazioni**: visitatore, replica, numero di posti e codice di conferma. Il backend impedisce di superare la capienza disponibile e libera i posti in caso di annullamento.
- **Feedback**: valutazione da 1 a 5 e commento. Può essere lasciato dopo una replica svolta da un visitatore con prenotazione confermata; un visitatore può inviare un solo feedback per replica.
- **Panoramica**: conteggi di spettacoli e prenotazioni, repliche imminenti, visitatori registrati e valutazione media.
- **Accesso**: login con account dello staff conservati in SQLite; le password sono salvate come hash e le API del gestionale richiedono una sessione.
- **Tema**: switch chiaro/scuro con preferenza conservata nel browser.

## Modello dati

| Entità | Relazioni principali |
|---|---|
| `TheaterEvent` | Uno spettacolo ha più repliche. |
| `TheaterPerformance` | Appartiene a uno spettacolo e ha prenotazioni e feedback. |
| `TheaterVisitor` | Può effettuare più prenotazioni e lasciare più feedback. |
| `TheaterReservation` | Collega un visitatore a una replica e riserva uno o più posti. |
| `TheaterFeedback` | Collega un visitatore a una replica con valutazione e commento. |
| `TheaterUser` | Account dello staff con email univoca, password hash e ruolo. |

## API principali

- `POST /api/auth/login`, `GET /api/auth/me` e `POST /api/auth/logout`
- `GET /api/theater/events` e `POST /api/theater/events`
- `GET /api/theater/performances`, `POST /api/theater/performances` e `PATCH /api/theater/performances/{id}/status`
- `GET /api/theater/visitors` e `POST /api/theater/visitors`
- `GET /api/theater/reservations`, `POST /api/theater/reservations` e `PATCH /api/theater/reservations/{id}/cancel`
- `GET /api/theater/feedback` e `POST /api/theater/feedback`

In ambiente Development è disponibile il documento OpenAPI generato da ASP.NET Core.

Credenziali demo: `admin@teatrostorchi.demo` / `StorchiDemo2026!`. Sono create al primo avvio. Cambiale prima di qualsiasi uso diverso dalla dimostrazione.

## Dati dimostrativi

Al primo avvio, il backend applica le migrazioni e inserisce spettacoli e repliche inventati, visitatori di esempio, alcune prenotazioni e feedback. Il seed è idempotente: i riavvii non duplicano gli elementi demo. I record creati dall’utente vengono marcati come dati non demo.

## Avvio in sviluppo

Dalla cartella principale del progetto, avviare il backend:

```powershell
dotnet run --project backend/TeatroStorchi.Api/TeatroStorchi.Api.csproj
```

In un secondo terminale:

```powershell
cd frontend
npm install
npm run dev
```

Aprire l’indirizzo locale stampato da Vite, normalmente `http://localhost:5173`. Il file SQLite viene creato e aggiornato automaticamente all’avvio del backend.

Su Windows: se Powershell blocca l'esecuzione di npm, utilizzare npm.cmd install e npm.cmd run dev.

## Perimetro del prototipo

Il prototipo non gestisce pagamenti, assegnazione dei posti numerati, abbonamenti, gestione degli account dalla UI, recupero password, invio di email o integrazioni con i sistemi ufficiali del teatro. Questi elementi sono possibili sviluppi futuri.
