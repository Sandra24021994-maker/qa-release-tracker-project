# QA Release Tracker

QA Release Tracker is a web application for following a software version from the first tests to the release decision. A QA engineer can see whether a version is ready, blocked, or still in testing, and why.

The app helps QA engineers keep test results, defects, and release rules in one place. Instead of checking several files or tickets by hand, they can open a version, add the latest results, and evaluate the release gates. The same checks are used for the readiness score, the blocking reasons, and the approve step.

Main features:

- Sign in and register
- Create and edit releases for a project, environment, and planned date
- Add and edit test runs, including suite results and duration
- Report and edit defects with description, steps to reproduce, expected and actual results, images, and one video
- Evaluate release gates: test runs exist, pass rate is at least 95%, no open blockers, no open Critical defects, and the latest run of each suite has no failed tests
- See readiness score, pass rate, open blockers, flaky suites, and blocking reasons
- Approve a release only when it is Ready and the current gates still pass
- Download the readiness report as JSON or CSV

- **Code:** C# / ASP.NET Core
- **Database:** MySQL 8.4

## Project structure

The solution has four projects:

- `QaReleaseTracker.Domain` — entities, enums, exceptions, and release gate rules
- `QaReleaseTracker.Application` — services, validation, and repository interface
- `QaReleaseTracker.Infrastructure` — Entity Framework Core and MySQL
- `QaReleaseTracker.Web` — Razor Pages, REST API, login, and file uploads

Each gate rule is a class. `HasTestRunsRule`, `PassRateThresholdRule`, `NoOpenBlockersRule`, `NoOpenCriticalDefectsRule`, and `NoFailedTestsOnLatestRunsRule` inherit from `ReleaseGateRule` and implement `IReleaseGateRule`. Evaluation calls `Evaluate` on each rule through that interface.

Run every command from the repository root, the folder that contains this `README.md`.

## Prerequisites

- .NET 10 SDK
- MySQL 8 on port 3306, using **one** of these:
  - Docker Desktop, or
  - a local MySQL 8 install

If Docker is not installed, skip the Docker steps and use local MySQL.

## Start MySQL

### Option A: Docker

1. Start Docker Desktop.
2. From the repository root:

```bash
docker compose up -d
```

3. Wait until the container is healthy:

```bash
docker compose ps
```

Docker creates the database and user `qa` / `qa_dev_password`.

### Option B: Local MySQL

1. Start the MySQL 8 service so it listens on port 3306.
2. Open a MySQL client as `root`. In MySQL Workbench, connect as `root`. In a terminal:

```bash
mysql -u root -p
```

On Windows, if `mysql` is not recognized, use the full path, for example:

```powershell
& "C:\Program Files\MySQL\MySQL Server 8.4\bin\mysql.exe" -u root -p
```

3. Run:

```sql
CREATE DATABASE IF NOT EXISTS qa_release_tracker CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
CREATE USER IF NOT EXISTS 'qa'@'localhost' IDENTIFIED BY 'qa_dev_password';
GRANT ALL ON qa_release_tracker.* TO 'qa'@'localhost';
FLUSH PRIVILEGES;
```

Connection string: `src/QaReleaseTracker.Web/appsettings.json`

On first start the app applies `database/schema.sql` and, if the database is empty, `database/seed.sql`.

## Fresh database

The quick test expects the seed data. If the overview already shows extra versions, or **PORTAL 1.5.0** is no longer Draft, reset the database.

Stop the app first.

Docker:

```bash
docker compose down -v
docker compose up -d
```

Local MySQL, as `root`:

```sql
DROP DATABASE IF EXISTS qa_release_tracker;
CREATE DATABASE qa_release_tracker CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
GRANT ALL ON qa_release_tracker.* TO 'qa'@'localhost';
FLUSH PRIVILEGES;
```

Then start the app again. It recreates the tables and inserts the seed data.

## Run

From the repository root:

```bash
dotnet run --project src/QaReleaseTracker.Web --launch-profile http
```

Leave that terminal open while reviewing.

- UI: http://localhost:5014
- Login: `qa` / `Qa123!` or `admin` / `Admin123!`
- API docs: http://localhost:5014/scalar
- API key for `/api` requests: `X-Api-Key: dev-ci-key`
- Signed-in browser users can open JSON and CSV readiness links without typing the API key.

If startup fails, MySQL is not running on port 3306 or the `qa` user is missing.

## Quick test

Start from a fresh database. See **Fresh database** above. On first start, **PORTAL 1.5.0** is Draft and has no test runs.

1. Open http://localhost:5014 and sign in with `qa` / `Qa123!`.
2. On **PORTAL 1.5.0**, click **Details**. Pass rate should show `-` because there are no test runs yet.
3. Add a test run:
   - Suite: `Smoke`
   - Total: `40`
   - Passed: `40`
   - Failed: `0`
   - Skipped: `0`
   - Total must be greater than 0.
   - `Passed + Failed + Skipped` must equal `Total`.
4. Add a defect with title `Sample defect` and severity `Low`. Leave **Blocker** unchecked.
5. Click **Evaluate**. The release should become **Ready** if the gate rules pass.
6. Click **Edit release**, **Edit** on the test run, or **Edit** on the defect. Change a value, save, and confirm the new value is shown.
7. Open **PAY 2.1.0** and click **Evaluate**. It should stay **Blocked** because of failed tests and an open Critical blocker.

Optional checks:

- **PORTAL 1.4.0** has a flaky Smoke suite: the first run failed, the later run passed.
- JSON / CSV on the details page download the readiness report.
- For a release with no test runs, the details page and CSV show pass rate `-`, and JSON shows `"passRate": null`.

## Check MySQL

Open the database with one of these clients.

Docker:

```bash
docker exec -it qa-release-mysql mysql -u qa -pqa_dev_password qa_release_tracker
```

Local MySQL, if `mysql` is on PATH:

```bash
mysql -u qa -pqa_dev_password qa_release_tracker
```

MySQL Workbench:

- Host: `localhost`
- Port: `3306`
- Username: `qa`
- Password: `qa_dev_password`
- Default schema: `qa_release_tracker`

Then run:

```sql
SELECT VERSION(), @@version_comment;
USE qa_release_tracker;
SHOW TABLES;
SELECT id, version, status FROM releases;
SELECT * FROM v_release_metrics;
```

Expected tables include `projects`, `releases`, `test_runs`, `defects`, `defect_attachments`, `release_gates`, `users`, and the view `v_release_metrics`.

After the quick test, `PORTAL 1.5.0` should have at least one test run, and `PAY 2.1.0` should still be `Blocked`.

## Gate rules

A release is **Ready** only if all of these pass:

1. At least one test run exists
2. Latest suite pass rate is at least 95%
3. No open blocker defect
4. No open Critical defect
5. Latest run of each suite has no failed tests

Approve works only for a Ready release whose current gates still pass.

If a release has no test runs, pass rate is not calculated. The overview and details pages show `-`.
