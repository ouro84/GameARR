#!/bin/sh
# Healthy when /ping answers 200: the application is up and reads its database.
# The port is the one the application uses: the variable, then config.xml.

set -eu

port="${GAMEARR__SERVER__PORT:-}"
if [ -z "$port" ]; then
  port=$(sed -n 's:.*<Port>\([0-9]*\)</Port>.*:\1:p' /config/config.xml 2> /dev/null || true)
fi

# -Y off: never through the proxy of the user
exec wget -q -Y off -T 8 -O /dev/null "http://127.0.0.1:${port:-6464}/ping"
