# Scritture in streaming con gRPC

Stato: approvata il 23/12/2026, con la regola che nessun valore scritto viene scartato. Supera il "niente gRPC" del disegno iniziale, solo per le scritture dei valori.

## Perché

Oggi dall'esterno i valori si scrivono solo con `POST /api/spaces/{space}/values`. Ogni richiesta porta intestazioni,
JSON e percorsi per intero, e chi scrive aspetta la risposta. Con 100 valori per richiesta il limite è il grain (oltre
un milione di valori al secondo su questo PC); con **un valore per richiesta** ci si ferma a circa 16.000 al secondo,
e lì il costo è HTTP. Chi produce valori uno alla volta e di continuo (un collettore di segnali, un agente vicino ai
dispositivi) è il caso da migliorare.

La strada più economica esiste già: raggruppare i valori in una sola POST. gRPC serve a chi non può o non vuole
raggruppare.

## Obiettivi

- Una connessione aperta su cui scrivere valori di continuo, in binario.
- Stesse regole e stessi motivi di rifiuto dell'endpoint HTTP.
- Ordine garantito: due valori della stessa variabile mandati sullo stesso stream si applicano nell'ordine di invio.
- Se il server non sta dietro, chi scrive rallenta: nessuna coda che cresce senza limite.
- Uso semplice dal client .NET.

## Fuori dal lavoro

- Letture e stream live: restano HTTP e SSE. Lo stesso contratto potrà accoglierle dopo.
- Creare variabili scrivendo (`createAs`): resta in HTTP.
- Browser e client TypeScript: i browser non aprono stream gRPC in due direzioni.
- MQTT.

## Da evitare

- Perdere valori in silenzio, scartando quelli intermedi quando il server è carico.
- Attese a tempo per formare i gruppi.
- Una seconda copia delle regole di scrittura: il motore resta uno.

## Vincoli

- HTTP/2 senza TLS non può stare sulla porta HTTP/1.1: Kestrel non sa distinguere i due protocolli. Serve una seconda porta.
- Definire porte da codice in Kestrel fa ignorare `ASPNETCORE_URLS` e `ASPNETCORE_HTTP_PORTS`: vanno dichiarate entrambe
  senza cambiare il comportamento di chi oggi imposta la porta HTTP.
- Una chiamata al grain è un solo cambiamento: se contiene due volte la stessa variabile, computed, effetti e stream
  vedono solo l'ultimo valore.
- Un servizio Kubernetes di tipo ClusterIP lega ogni connessione a un pod: uno stream resta sulla replica che lo ha aperto.
- Orleans non garantisce che due chiamate in corso verso lo stesso grain arrivino in ordine.
- Il token, quando c'è, vale anche qui.

## Strade considerate

1. **Stream gRPC in due direzioni (scelta).** I gruppi salgono, gli esiti scendono. Contratto tipato, binario, client
   già pronti in molti linguaggi.
2. **WebSocket con un formato nostro.** Funziona dal browser, ma contratto, errori e client sono tutti da scrivere.
3. **TCP con un formato nostro.** L'involucro più leggero, il lavoro maggiore, e il limite resta il grain.

## Il disegno

### Contratto

`signalstore.v1.ValueWriting`, un metodo: `WriteValues(stream WriteRequest) returns (stream WriteReply)`.

`WriteRequest` è uno di:

- `OpenSpace { space }`: il primo messaggio, una volta sola.
- `NameVariables { variables: [{ variable_number, path }] }`: assegna un numero a ogni percorso, valido per lo stream. Il
  percorso viaggia e si controlla una volta sola. Un numero già usato non si riassegna.
- `WriteBatch { batch_number, writes: [{ variable_number, value, measured_at? }] }`.

`value` è uno di `number` (double), `text`, `boolean`, `json` (testo JSON, per tutto il resto e per gli interi che un
double non rappresenta). Sono gli stessi quattro casi di `ReceivedJsonValue`, quindi il grain non cambia.
`measured_at` è un `google.protobuf.Timestamp`. Valgono le regole di oggi: se manca, è nel futuro o è più vecchio di 10
secondi, conta l'istante in cui il grain riceve il valore.

`WriteReply { batch_outcomes: [{ batch_number, indexes_ignored_as_older, rejected: [{ index_in_batch, reason }] }] }`: un esito per
ogni gruppo, e più esiti pronti insieme viaggiano nello stesso messaggio.
Gli indici sono le posizioni nel gruppo; ciò che non è elencato è stato scritto. "Scritto" significa applicato in
memoria dal grain, come nella risposta HTTP di oggi: il salvataggio su Postgres segue le regole dello spazio.

### Sul server

- Per ogni stream si fa **una sola chiamata al motore alla volta**. I gruppi arrivati nel frattempo si uniscono nella
  chiamata dopo, fino a un massimo di valori: con poco traffico un valore parte subito, con molto si raggruppano da soli.
  Nessun timer.
- **Nessun valore si scarta.** Una chiamata non contiene mai due volte la stessa variabile: alla ripetizione ne comincia
  un'altra, anche dentro lo stesso gruppo. Così computed ed effetti vedono ogni valore e un impulso `true` poi `false`
  non sparisce. Costo: una sola variabile che cambia di continuo richiede una chiamata per valore.
- Un gruppo più grande del massimo si divide in più chiamate: un gruppo non è una transazione.
- L'elenco dei grain di una chiamata si calcola una volta per percorso distinto (oggi una volta per valore). Evita che
  due valori della stessa variabile finiscano su grain diversi mentre un namespace si sposta. Vale anche per HTTP.
- Mentre una chiamata è in corso il server non legge: i messaggi restano nella finestra di HTTP/2, che ha un limite in
  byte e ferma chi scrive quando è piena. Nessuna coda nostra.
- La chiamata è `ISignalStoreSpaces.WriteJsonValues`, la stessa di HTTP.

### Errori

- Valore del tipo sbagliato, variabile che manca, variabile calcolata: esito `rejected` di quel valore; lo stream continua.
- Spazio che non esiste o eliminato durante lo stream: `NOT_FOUND`. Il server dimentica anche l'identificativo tenuto in
  memoria, come fanno HTTP e MCP. Uno spazio ricreato con lo stesso nome richiede uno stream nuovo.
- Token mancante o sbagliato: `UNAUTHENTICATED`.
- Primo messaggio diverso da `OpenSpace`, percorso non valido, numero mai assegnato o riassegnato, percorso già nominato, valore assente,
  istante fuori dai limiti: `INVALID_ARGUMENT`. Messaggio troppo grande: `RESOURCE_EXHAUSTED`.
- Server in arresto o chiamata al motore fallita, anche per un grain solo: `UNAVAILABLE` e lo stream si chiude. I gruppi
  senza risposta possono essere stati applicati oppure no.
- All'arresto del server gli stream si chiudono subito, come quelli SSE, senza trattenere lo spegnimento.

### Client .NET

`SpaceClient.OpenValueWriter()` restituisce un `ValueWriter` (`IAsyncDisposable`). `Write(values, cancellationToken)`
finisce quando arriva l'esito del suo gruppo; più `Write` possono essere in corso insieme. I numeri dei percorsi li
gestisce il client. Se la connessione cade, le `Write` in corso falliscono e la successiva riapre lo stream. Il client
non rimanda da solo i gruppi senza esito: potrebbero essere già stati applicati, e decide chi scrive. L'ordine è
garantito dentro uno stream, non a cavallo di una riapertura: per quello c'è `measured_at`.

- L'indirizzo gRPC è un'opzione a parte (`GrpcAddress`). Se manca, `OpenValueWriter` fallisce spiegando cosa impostare.
- Il canale gRPC appartiene al client SignalStore ed è condiviso dai `ValueWriter`.
- Prima di superare il limite di percorsi di uno stream, il client aspetta gli ultimi esiti e ne apre un altro.
- Una `Write` troppo grande per il server viene rifiutata subito, senza toccare le altre.
- Annullare una `Write` già partita smette di aspettarne l'esito; non annulla la scrittura né lo stream.

### Installazione

- Porta gRPC separata, 8081, sugli stessi host della porta HTTP, configurabile e disattivabile. Dockerfile, chart e servizio Kubernetes la espongono.
- Si usa solo dentro il cluster: niente TLS e niente passaggio da nginx. In docker compose i servizi della stessa rete si
  collegano direttamente alla porta 8081.
- Il chart espone la porta con un servizio headless: con un indirizzo `dns:///` il client trova ogni replica e ogni nuovo
  stream si apre sulla successiva.
- `AddSignalStoreGrpc` e `MapSignalStoreGrpc` nella libreria, facoltativi come MCP. Chi ospita SignalStore nel proprio
  processo sceglie la porta HTTP/2.
- Il contratto `.proto` sta in un progetto suo, `SignalStore.GrpcContracts`, usato da server e client.

### Verifiche

- Test di contratto su host in memoria: esiti, ordine, impulsi visti dagli effetti, più gruppi in corso, limiti, errori,
  token, spazio eliminato durante lo stream, arresto del server.
- Prova con il server vero: le due porte, il rallentamento di chi scrive, lo spegnimento con stream aperti.
- Misura prima e dopo, stesso PC, contro HTTP: un valore per messaggio con molte `Write` in corso su variabili diverse,
  100 valori per gruppo, e una sola variabile che cambia di continuo. Obiettivo per un valore per messaggio su variabili
  diverse: almeno 10 volte le richieste HTTP di oggi. Se non ci si arriva, si dice e si decide prima di andare oltre.
  Esito del 23/12/2026: obiettivo non raggiunto con uno stream solo (70.000 valori/s, contro 123.000 di HTTP con 64
  richieste insieme e 2.800 con una alla volta). Il confronto partiva da 16.000 richieste/s, limite del client di prova e
  non del server. Deciso dall'utente di andare avanti.

## Lasciato a chi costruisce

- Limiti esatti di valori per chiamata e percorsi per stream, scelti con la misura.
- Versioni dei pacchetti gRPC, compatibili con .NET 11.
