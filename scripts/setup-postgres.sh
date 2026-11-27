#!/usr/bin/env bash
# Installs PostgreSQL, creates an application role and database, and writes
# the connection string to .env (git-ignored). Safe to run more than once.
set -euo pipefail

DB_NAME="${DB_NAME:-equipment_borrowing}"
DB_USER="${DB_USER:-equipment_app}"
REPO_ROOT="$(cd "$(dirname "$0")/.." && pwd)"
ENV_FILE="$REPO_ROOT/.env"

SUDO=""
if [ "$(id -u)" -ne 0 ]; then SUDO="sudo"; fi

if ! command -v psql >/dev/null 2>&1; then
  $SUDO apt-get update -qq
  DEBIAN_FRONTEND=noninteractive $SUDO apt-get install -y -qq postgresql postgresql-client
fi

# Start the server (Codespaces containers have no systemd, so use service).
if ! $SUDO service postgresql status >/dev/null 2>&1; then
  $SUDO service postgresql start
fi
for _ in $(seq 1 30); do
  if sudo -u postgres psql -tAc 'select 1' >/dev/null 2>&1; then break; fi
  sleep 1
done

# Reuse the password from an earlier run; otherwise generate one.
if [ -f "$ENV_FILE" ] && grep -q '^DB_PASSWORD=' "$ENV_FILE"; then
  DB_PASSWORD="$(grep '^DB_PASSWORD=' "$ENV_FILE" | cut -d= -f2-)"
else
  DB_PASSWORD="$(head -c 24 /dev/urandom | base64 | tr -dc 'A-Za-z0-9' | head -c 24)"
fi

sudo -u postgres psql -v ON_ERROR_STOP=1 -q <<SQL
DO $$
BEGIN
  IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = '$DB_USER') THEN
    CREATE ROLE $DB_USER LOGIN PASSWORD '$DB_PASSWORD';
  ELSE
    ALTER ROLE $DB_USER WITH LOGIN PASSWORD '$DB_PASSWORD';
  END IF;
END
$$;
SQL

if ! sudo -u postgres psql -tAc "SELECT 1 FROM pg_database WHERE datname = '$DB_NAME'" | grep -q 1; then
  sudo -u postgres createdb -O "$DB_USER" "$DB_NAME"
fi

cat > "$ENV_FILE" <<ENV
# Local development settings. Do not commit this file.
DB_HOST=localhost
DB_PORT=5432
DB_NAME=$DB_NAME
DB_USER=$DB_USER
DB_PASSWORD=$DB_PASSWORD
ConnectionStrings__EquipmentBorrowing=Host=localhost;Port=5432;Database=$DB_NAME;Username=$DB_USER;Password=$DB_PASSWORD
ENV
chmod 600 "$ENV_FILE"

if [ -f "$REPO_ROOT/.gitignore" ]; then
  grep -qxF '.env' "$REPO_ROOT/.gitignore" || echo '.env' >> "$REPO_ROOT/.gitignore"
else
  echo '.env' > "$REPO_ROOT/.gitignore"
fi

# Verify the application role can actually connect with the saved password.
PGPASSWORD="$DB_PASSWORD" psql -h localhost -U "$DB_USER" -d "$DB_NAME" -tAc 'select current_user, current_database();'
echo "PostgreSQL ready. Connection string saved to .env (password not printed)."
