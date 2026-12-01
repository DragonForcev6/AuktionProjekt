# Docker setup for the simplified Simple-Auctions project

This setup runs a separate API and MySQL database for the simplified team project. It is isolated from the original functioning Simple-Auctions Docker environment.

## Host ports
- Simplified API: http://localhost:5001
- Simplified MySQL: localhost:3308
- Original environment remains on API port 5000 and MySQL host port 3307 (based on the existing setup).

Inside Docker, the API connects to MySQL using `database:3306`. Do not use localhost:3308 in the API connection string.

## Install
1. Copy `Dockerfile` and `compose.yaml` into the root of the simplified project, beside `SimpleAuctions.csproj`.
2. Copy `.env.example` to `.env` and replace both example passwords with local passwords.
3. Ensure the simplified project's `Database/script.sql` is present. Note: this SQL script is run only when the MySQL data volume is first created. If you later change the schema, use a migration or deliberately reset the volume after backing up any data.
4. From the simplified project root, run:

```bash
docker compose up --build -d
```

5. Check status and logs:

```bash
docker compose ps
docker compose logs -f api
docker compose logs -f database
```

6. Open Postman and send requests to `http://localhost:5001`.

## Stop / restart

Stop without deleting database data:

```bash
docker compose down
```

Start again:

```bash
docker compose up -d
```

## Reset this environment's database (destructive)
Only use if you intentionally want to delete this  project's database data:

```bash
docker compose down -v
```

The named volume is `simple-auctions-simplified_simplified_mysql_data`, so it is separate from the original project's volume.
