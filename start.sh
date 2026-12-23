#!/bin/bash
# Starts the whole Job Tracker: Colima, SQL Server, RabbitMQ, API, and web app.
set -e
cd "$(dirname "$0")"

if [ -f .env ]; then set -a; . ./.env; set +a; fi
: "${SA_PASSWORD:?Add SA_PASSWORD to .env}"
: "${JWT_KEY:?Add JWT_KEY to .env}"
export Jwt__Key="$JWT_KEY"
export ConnectionStrings__JobTracker="Server=localhost,1433;Database=JobTracker;User Id=sa;Password=${SA_PASSWORD};TrustServerCertificate=True"
export NG_CLI_ANALYTICS=false

free_port() { lsof -ti:"$1" | xargs kill -9 2>/dev/null || true; }
free_port 5080
free_port 4200

echo "1/4  Starting Docker engine (Colima)..."
colima status >/dev/null 2>&1 || colima start

echo "2/4  Starting SQL Server and RabbitMQ..."
if docker ps -a --format '{{.Names}}' | grep -qx sqlserver; then
  docker start sqlserver >/dev/null
else
  docker run -d --name sqlserver -e ACCEPT_EULA=Y \
    -e "MSSQL_SA_PASSWORD=${SA_PASSWORD}" \
    -p 1433:1433 mcr.microsoft.com/azure-sql-edge >/dev/null
fi
if docker ps -a --format '{{.Names}}' | grep -qx rabbitmq; then
  docker start rabbitmq >/dev/null
else
  docker run -d --name rabbitmq -p 5672:5672 -p 15672:15672 rabbitmq:3-management >/dev/null
fi
until nc -z localhost 1433 2>/dev/null; do sleep 2; done
sleep 15

echo "3/4  Starting API (logs in api.log)..."
dotnet run --project src/JobTracker.Api --urls http://localhost:5080 > api.log 2>&1 &
API_PID=$!
trap 'kill $API_PID 2>/dev/null; echo "Stopped API."' EXIT INT TERM

until curl -s -o /dev/null http://localhost:5080/api/applications; do
  if ! kill -0 $API_PID 2>/dev/null; then echo "API failed. See api.log"; exit 1; fi
  sleep 2
done

echo "4/4  Starting web app at http://localhost:4200"
cd web
npx ng serve --port 4200 --open
