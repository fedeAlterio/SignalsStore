# Piano: scritture in streaming con gRPC

Disegno: `docs/specs/2026-12-23-scritture-grpc-design.md`. Ogni task finisce con i suoi test verdi.

1. **Contratto.** Progetto `SignalStore.GrpcContracts` con `signalstore/v1/value_writing.proto`; pacchetti gRPC.
2. **Scritture sul server.** `SignalStore.AspNetCore/StreamedWrites`: servizio, percorsi numerati, divisione in chiamate
   senza variabili ripetute, esiti per gruppo, errori, token, arresto. Test: esiti misti, ordine, impulso visto da un
   effetto anche dentro un gruppo, molti gruppi insieme, ogni errore del disegno, spazio eliminato, arresto.
3. **Un grain per percorso.** `SpacePartitionDirectory` cerca il grain una volta per percorso distinto.
4. **Porta e prima misura.** Porta 8081 HTTP/2 nel server, senza cambiare quella HTTP. Misura contro HTTP: sotto 10 volte
   ci si ferma e si riferisce.
5. **Client .NET.** `SpaceClient.OpenValueWriter()`, `GrpcAddress`, riapertura, annullamento, chiusura ordinata.
6. **Installazione.** Dockerfile, chart, porta interna in compose, README.
7. **Chiusura.** Due revisioni indipendenti, correzioni con test, suite complete, misura finale.
