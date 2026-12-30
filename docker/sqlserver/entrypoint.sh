#!/bin/bash
set -e

/opt/mssql/bin/sqlservr &
server_pid=$!

for attempt in $(seq 1 60); do
  if /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "DataTrace!2026" -C -Q "SELECT 1" >/dev/null 2>&1; then
    break
  fi
  sleep 2
done

/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "DataTrace!2026" -C -i /docker-entrypoint-initdb.d/init.sql

wait "$server_pid"
