# Lab 5 Setup in GitHub Codespaces (no local machine needed)

This sets up PostgreSQL and the .NET 8 SDK in a cloud VS Code environment you can open in a web browser.

## 1. Open the Codespace
1. Push this repository to GitHub (or open the existing repository).
2. Click **Code → Codespaces → Create codespace on main**.
3. Wait for the container to build. The `postCreateCommand` runs `scripts/setup-postgres.sh` automatically.

## 2. What the setup script does
- Installs PostgreSQL if it is missing and starts the server.
- Creates the application role `equipment_app` and the database `equipment_borrowing`.
- Generates a random password and writes the connection string to `.env`. `.env` is git-ignored and must not be committed.
- Confirms that the application role can connect.
- Is safe to re-run. It reuses the saved password.

To check the database by hand:

    PGPASSWORD=$(grep ^DB_PASSWORD .env | cut -d= -f2) psql -h localhost -U equipment_app -d equipment_borrowing -c 'select 1;'

## 3. Limits
- Codespaces can run the API and the tests, and can call the endpoints with curl or a similar HTTP client.
- The Avalonia desktop window cannot be displayed in Codespaces. Run and record the UI demo on a machine with a screen, or ask your instructor how to handle this.
- This script does not create tables. Migrations and seed data come later, after the API and EF Core layer are in place.

## 4. Confirm before submitting
- Each partner must run the setup and the tests on their own Codespace or machine, and record their own evidence.
- Do not commit `.env` or any password.
