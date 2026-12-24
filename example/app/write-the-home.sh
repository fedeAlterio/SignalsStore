#!/bin/sh
set -eu

call() {
  curl --silent --show-error --fail-with-body \
    --header "Authorization: Bearer $SIGNALSTORE_ACCESS_TOKEN" \
    --header "Content-Type: application/json" \
    "$@"
}

until curl --silent --fail --output /dev/null "$SIGNALSTORE_URL/health/ready"; do
  echo "Waiting for SignalStore..."
  sleep 2
done

if ! call --output /dev/null "$SIGNALSTORE_URL/api/spaces/home/tree" 2>/dev/null; then
  echo "Creating the space home."
  call --output /dev/null --data '{"name":"home"}' "$SIGNALSTORE_URL/api/spaces"
fi

call --output /dev/null --data @- "$SIGNALSTORE_URL/api/spaces/home/variables" <<'JSON'
{
  "conflictPolicy": "skip",
  "variables": [
    { "path": "kitchen.temperature", "definition": { "kind": "plain", "type": { "kind": "float" } } },
    { "path": "kitchen.target", "definition": { "kind": "plain", "type": { "kind": "float" }, "startValue": 21 } },
    {
      "path": "kitchen.difference",
      "definition": {
        "kind": "computed",
        "script": {
          "kind": "inline",
          "type": { "kind": "float" },
          "source": "kitchen.target - kitchen.temperature"
        }
      }
    }
  ]
}
JSON

echo "Writing the temperature of the kitchen every second."
second=0
while true; do
  temperature="$((18 + second % 6)).5"
  call --output /dev/null --data "{\"values\":[{\"path\":\"kitchen.temperature\",\"value\":$temperature}]}" "$SIGNALSTORE_URL/api/spaces/home/values" \
    || echo "The write failed: the next one tries again."
  second=$((second + 1))
  sleep 1
done
