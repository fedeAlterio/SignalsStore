# SignalStore with Docker Compose

Build the image as the [main page of the examples](../README.md) says, then, from this folder:

1. Copy `.env.example` to `.env` and choose the password and the token.
2. Start everything:

   ```sh
   docker compose up -d
   ```

3. Open http://localhost:8080, write the token and choose the space `home`: `kitchen.temperature` changes every second, and `kitchen.difference` follows it.

Follow the values from a terminal, with your token:

```sh
curl -N -H "Authorization: Bearer change-me-too" "http://localhost:8080/api/spaces/home/stream/values?paths=kitchen.temperature,kitchen.difference"
```

Your own service, in the same Compose file, reaches SignalStore at `http://signalstore:8080`, and at `http://signalstore:8081` for gRPC. From this computer the ports are 8080 and 8081; other computers cannot reach them.

`docker compose down` stops everything and keeps the data. `docker compose down --volumes` also deletes the data.
