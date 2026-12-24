---
name: stream-client
description: Follow the live values of SignalStore from a program, over HTTP with Server-Sent Events.
---

# Following live values

Every stream is an HTTP response of type `text/event-stream` that stays open. The addresses below start with `/api`, unless the application that hosts SignalStore chose another prefix. When the server has an access token, send it as `Authorization: Bearer <token>`.

## The values of some variables

`GET /api/spaces/{space}/stream/values?paths=room1.humidity,room1.state` follows 1 to 500 variables. For a long list, `POST` the same address with the body `{"paths": ["room1.humidity"]}`.

- `full`: the first event, `{"variables": [{"path", "value", "changedAt", "error"}]}`. Replace everything you hold with it.
- `changed`: `{"variables": [...], "removed": ["room1.state"]}`. Update only these variables. Fast changes of one variable can arrive as one, with the latest value.
- `keepAlive`: sent after 15 seconds of silence. Ignore it, or use it to notice a dead connection.

`error` is there only when the last run of a script failed.

## A filtered page

`GET /api/spaces/{space}/stream/variables?text=heater&skip=0&take=50` follows a page of a search.

- `total`: `{"total": 120}`, how many variables match.
- `page`: `{"variables": [...]}`, the rows of the page with their definitions. Replace the rows you hold with it.
- `changed`: `{"variables": [{"path", "value", "changedAt", "error"}], "redefined": [...], "removed": ["room1.state"]}`: new values, variables whose definition changed, paths that are gone.
- `keepAlive`: as above.

## The children of a namespace

`GET /api/spaces/{space}/stream/tree?namespace=room1` sends `children`, the whole list, at every change. Without `namespace` it follows the root.

To follow several namespaces with one connection, `POST` the same address with `{"includesTheRoot": true, "namespaces": ["room1", "room2"]}`, 1 to 200 in all. Each `children` event then has the `namespace` it is about, absent for the root. `missing`, with `{"namespace": "room1"}`, tells that a namespace does not exist or was removed: the others go on. It is the last event about that namespace: when its parent lists it again, connect again to follow it.

## Connecting again

A stream ends when the server restarts, and when what it follows is moved or deleted. Connect again after a short wait: a new connection sends everything again, so nothing has to be resumed. A status 503 means that a namespace is moving, or that the server that ran it just stopped: try again after a short wait. A status such as 404 or 401 is an answer, not a lost connection: do not repeat the request.

```bash
curl -N "http://localhost:8080/api/spaces/home/stream/values?paths=room1.humidity"
```
