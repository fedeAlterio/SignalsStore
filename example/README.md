# Examples

Both examples start Postgres, SignalStore and a small app. The app creates the space `home` and writes the temperature of the kitchen every second; SignalStore computes how far it is from the wanted one.

| Folder | What it shows |
| --- | --- |
| [`docker`](docker) | One SignalStore on one computer, with Docker Compose |
| [`kubernetes`](kubernetes) | Two replicas in a Kubernetes cluster, with the Helm chart |
| [`app`](app) | The app, the same script for both, which uses only the HTTP API |

The image is not published yet, so build it first, from the root of the repository:

```sh
docker build -t signalstore:local .
```

For three replicas behind a proxy with Docker Compose, see [`deploy/compose`](../deploy/compose).
