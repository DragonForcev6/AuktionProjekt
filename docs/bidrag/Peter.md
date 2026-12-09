# Test Documentation


### User registration
---

1. Test identification
2. Field	Details
3. Feature	User Registration
4. Test type	Manual API test
5. Test method	Positive / happy-path test
6. Test tool	Postman
7. Test status	PASS — observed behaviour
8. Environment	Docker environment

We added the username so now we have three values that needs to be "fetched" username, email and password input and the API return a successful creating response. 

#### __Requets details__
POST http://localhost:5000/api/users

`application/json
{
    "username": "testuser1",
    "email": "testuser1@example.com",
    "password": "TestPassword123!"
}

And it responded with {
    "id": 1,
    "email": "testuser1@example.com"
}
`
As we notice it does not expose the password. But this only verifies that it didnt contain the password.

### Troubleshooting
---

The 500 internal server error; Docker API logs revealed the database error: 
MySqlConnector.MySqlException:
Unknown column 'username' in 'field list'

The API registration attempts to insert `username`, but the database schema didnt have it yet thus required a column named unsername.
And then the test went trough.
Returning ![alt text](image-1.png)




To fully close this requirement we query the database 

SELECT id, username, email
FROM users
WHERE id = 1;

giving us:

![alt text](image.png)


### QA conslusion
-------------------------------
Positive return `201`
The initial was documented rather than omitted


`RegistrationRules.cs`

1. Username Must not be empty
2. Username	Maximum 50 characters in the actual validation code
3. Username	Cannot contain whitespace
4. Email	Maximum 254 characters in the actual validation code
5. Email	Must pass MailAddress.TryCreate()
6. Email	Parsed address must match the submitted     normalized email
7. Password	Cannot be null, empty, or whitespace
8. Password	Maximum 128 characters

The sql has restrains on username and email:
username VARCHAR(50) NULL UNIQUE,
email VARCHAR(254) NOT NULL UNIQUE,

and sends us a 409 conflict if true:

![alt text](image-7.png)


Throw an exception if the username is to long
```c#
{
    "message": "Username must be between 1 and 50 characters and contain no spaces."
}

We dont allow duplicates
  {
        message = "Email or username is already registered."
        };
```

The request is failing with a `409` Conflict because the username or email is already registered.


![alt text](image-5.png)

We added some more conditions needed to be fullfilled and throwing some exception there they were meet; Didnt wanna see generic messages:

![alt text](image-3.png)

![alt text](image-6.png)

When doin postman `POST` and are meet with an error you can go into the terminal to see the fail and see what happened, was meet with :

![alt text](image-2.png)

`docker compose up -d --build api` = for the updated version

![alt text](image-4.png)

We are comfirming that register adds a hash instead of supplying the real password in the database.

![alt text](image-10.png)
![alt text](image-11.png)


#### Conclusion — User Registration Validation
The registration endpoint was reviewed and tested to verify that the input validation and duplicate-registration handling work as intended. The validation checks ensure that usernames are not empty, do not exceed 50 characters, and contain no whitespace. Emails must not exceed 254 characters, pass MailAddress.TryCreate(), and match the parsed address after normalization. Passwords must not be null, empty, or whitespace, and must not exceed 128 characters.

![alt text](image-8.png)

![alt text](image-9.png)

The database also enforces unique constraints on both username and email, providing an additional layer of protection against duplicate registrations. When a duplicate username or email is encountered, the API returns HTTP 409 Conflict with the message that they are already registered. 
When adding code to the main code on this particular setup and my environment the 
 workflow becomes docker compose up -d --build api --> updated code--->docker compose up -d --build api = for the updated version that can run postman tests. 






## AV-12 and AV-13

**Scope:** Verification of bid restrictions for ended auctions and
auction deadline boundary behaviour.

------------------------------------------------------------------------

## AV-12 --- Prevent bidding on ended auctions

**Requirement:** Users must not be able to place bids on auctions that
have already ended.

### Implementation

-   `AuctionRules.IsEnded()` determines whether the auction deadline has
    passed.
-   `BidEndpoints` checks the auction status before attempting to create
    a bid.
-   An ended auction returns **HTTP 409 Conflict**
-   An active auction can accept a bid.

### Test 1 --- Bid on an active auction

  Field               Test evidence
  ------------------- -----------------------------
  Auction ID          `5`
  Auction name        `AV-12 Active Bid Test`
  Request             `POST /api/auctions/5/bids`
  Request body        `{"amount": 100}`
  Expected response   `201 Created`
  Actual response     `201 Created`
  Bid ID              `4`
  Buyer ID            `25`
  **Result**          **PASS**

### Test 2 --- Bid on an expired auction

  Field               Test evidence
  ------------------- -----------------------------
  Auction ID          `4`
  Auction name        `AV-12 Time Test`
  Request             `POST /api/auctions/4/bids`
  Request body        `{"amount": 100}`
  Expected response   `409 Conflict`
  Actual response     `409 Conflict`
  Error message       `The auction has ended.`
  **Result**          **PASS**

**AV-12 conclusion:** Both scenarios behaved as expected. Active
auctions accept bids, while expired auctions reject them.

------------------------------------------------------------------------

## AV-13 --- Auction deadline boundary

**Requirement:** An auction remains active until its exact end time and
becomes ended only after the deadline has passed.

### Implementation

``` csharp
public static bool IsEnded(
    DateTimeOffset endTime,
    TimeProvider timeProvider)
{
    return timeProvider.GetUtcNow() > endTime;
}
```

The strict `>` comparison means the auction is **not** considered ended
at the exact deadline. It becomes ended only when the current time is
later than the end time.

### Unit test results

A `FakeTimeProvider` controls the current time so the deadline boundary
can be tested deterministically, without waiting for real time.

  Test case                    Offset  Expected   Actual     Result
  --------------------- ------------- ---------- --------- ----------
  Before deadline         `-10 ticks`  `false`    `false`   **PASS**
  Exactly at deadline       `0 ticks`  `false`    `false`   **PASS**
  After deadline          `+10 ticks`   `true`    `true`    **PASS**

**AV-13 conclusion:** All three boundary tests passed. The auction
becomes ended only when the current UTC time is later than its end time.

------------------------------------------------------------------------

## Technical notes

-   `TimeProvider.System` supplies the system clock in UTC.
-   `FakeTimeProvider` makes time-dependent unit tests deterministic.
-   `AuctionRules` contains the time-based auction status logic.
-   `BidEndpoints` checks auction status before creating a bid.
-   HTTP `409 Conflict` is returned when a bid is attempted on an ended
    auction.

------------------------------------------------------------------------

## Overall test results

  Requirement / scenario                     Result
  ---------------------------------------- ----------
  AV-12 --- Active auction accepts bids     **PASS**
  AV-12 --- Expired auction rejects bids    **PASS**
  AV-13 --- Before deadline                 **PASS**
  AV-13 --- Exactly at deadline             **PASS**
  AV-13 --- After deadline                  **PASS**

### Final status

**All tested scenarios for AV-12 and AV-13 passed.**



SQL Database Initialization – Implementation & CI Troubleshooting
1. Overview
This work focused on separating database initialization into two SQL scripts and ensuring that the database is initialized consistently across local development, Docker Compose, integration testing, and GitHub Actions.

The goal was to make the database setup easier to maintain while ensuring that automated tests and CI pipelines use the same database structure and initial data.

2. Database Structure
The original database initialization referenced a single file:

Database/script.sql

We changed the setup to use two separate SQL files:

Database/
├── Database.sql
└── Insert_Data.sql
Database.sql
Responsible for creating the database and its tables.

CREATE DATABASE IF NOT EXISTS simple_auctions;
USE simple_auctions;
This script establishes the database schema.

Insert_Data.sql
Responsible for inserting the initial kitchen product data into the Köksredskap table.

Because the schema and seed data are executed in separate MySQL sessions in GitHub Actions, we added:

USE simple_auctions;
This ensures that the insert statements always target the correct database.

Important: A USE statement only applies to the current MySQL session. Selecting the database in Database.sql does not automatically select it in a separate MySQL command.

3. Docker Compose Integration
The Docker Compose configuration previously mounted the old script.sql file into MySQL's initialization directory.

We updated the volume configuration to mount both SQL files:

volumes:
  - simplified_mysql_data:/var/lib/mysql
  - ./Database/Database.sql:/docker-entrypoint-initdb.d/001-schema.sql:ro
  - ./Database/Insert_Data.sql:/docker-entrypoint-initdb.d/002-seed-data.sql:ro
The numbered filenames ensure that the schema script is processed before the seed-data script.

Important Docker behaviour
MySQL's Docker entrypoint executes initialization scripts when the database data directory is initially empty.

Changing the mounted SQL files does not automatically rerun initialization scripts against an existing persistent volume.

For a fresh initialization, an empty database volume is required. Existing database data should not be deleted without first considering whether it needs to be preserved.

4. Integration Test Configuration
During the CI investigation, the integration test project still referenced the old filename.

The original configuration in:

tests/SimpleAuctions.Tests.Integration/SimpleAuctions.Tests.Integration.csproj

referenced:

<None Include="..\..\Database\script.sql"
      Link="script.sql"
      CopyToOutputDirectory="PreserveNewest" />
We replaced this with references to both SQL files:

<ItemGroup>
    <None Include="..\..\Database\Database.sql"
          Link="Database.sql"
          CopyToOutputDirectory="PreserveNewest" />

    <None Include="..\..\Database\Insert_Data.sql"
          Link="Insert_Data.sql"
          CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
This ensures that both scripts are copied into the integration test output directory.

MySqlFixture.cs
The integration test fixture also attempted to load the old script.sql file.

The original implementation was:

await container.StartAsync();

string script = await File.ReadAllTextAsync(
    Path.Combine(AppContext.BaseDirectory, "script.sql"));

await container.ExecScriptAsync(script);
We updated it to load and execute both files:

await container.StartAsync();

string databaseScript = await File.ReadAllTextAsync(
    Path.Combine(AppContext.BaseDirectory, "Database.sql"));

string insertScript = await File.ReadAllTextAsync(
    Path.Combine(AppContext.BaseDirectory, "Insert_Data.sql"));

await container.ExecScriptAsync(databaseScript);
await container.ExecScriptAsync(insertScript);
The execution order is important:

Start the MySQL container.

Execute Database.sql.

Execute Insert_Data.sql.

This allows the integration tests to work with the same schema and initial data structure as the normal application setup.

5. GitHub Actions CI Configuration
The CI workflow also contained a reference to the old SQL file.

The original step was:

- name: Skapa tabeller
  run: mysql -h 127.0.0.1 -P 3306 -uroot -pci-root-only < Database/script.sql
We replaced it with two separate steps:

- name: Skapa tabeller
  run: mysql -h 127.0.0.1 -P 3306 -uroot -pci-root-only < Database/Database.sql

- name: Lägg in grunddata
  run: mysql -h 127.0.0.1 -P 3306 -uroot -pci-root-only < Database/Insert_Data.sql
Each command starts a separate MySQL session.

This exposed an important issue: the database selected through USE simple_auctions in the first script was not selected in the second session.

The result was:

ERROR 1046 (3D000): No database selected
Adding USE simple_auctions; to the beginning of Insert_Data.sql resolved the issue.

6. Troubleshooting Process
The following problems were identified and resolved during the implementation.

Problem	Cause	Resolution
CI could not copy script.sql	The old filename was still referenced in the integration test project	Updated the .csproj to include both SQL files
Integration tests could not find script.sql	MySqlFixture.cs still loaded the old filename	Updated the fixture to load both scripts
Docker initialization referenced the old file	compose.yaml still mounted script.sql	Updated the volume mappings
GitHub Actions referenced the old file	ci.yml still executed Database/script.sql	Split initialization into two steps
MySQL returned error 1046	The second MySQL command started a new session without a selected database	Added USE simple_auctions; to Insert_Data.sql
7. Local Testing
We tested the changes locally before relying on GitHub Actions.

Integration tests
Command:

dotnet test tests/SimpleAuctions.Tests.Integration --configuration Release
Result:

Total: 1
Failed: 0
Succeeded: 1
Skipped: 0

Build succeeded
The test used Testcontainers to start MySQL, initialize the database, and execute the integration test.

API tests
Command:

dotnet test tests/SimpleAuctions.Tests.Api --configuration Release
Result:

Total: 5
Failed: 0
Succeeded: 5
Skipped: 0

Build succeeded
Why the test projects were executed separately
The repository does not contain a solution file (.sln or .slnx) in its root directory.

Therefore, we ran the two test projects explicitly instead of relying on dotnet test from the repository root.

8. GitHub Actions Verification
After committing and pushing the corrections to the existing SQL branch and pull request, we reran the GitHub Actions workflow.

The first attempts exposed the missing-file references and the missing database selection.

After correcting these issues, the final pull request showed four successful checks:

Check	Result
CI / API-test med Postman (Newman)	Passed
CI / build-and-test	Passed
Code scanning results / CodeQL	Passed
CodeQL / Kodanalys	Passed
Final result: 4 successful checks, 0 failed checks.

The Newman API tests and build-and-test workflow both completed successfully.

9. Additional CI Warning
During the workflow execution, GitHub Actions displayed a Node.js 20 deprecation warning.

The warning identified the following actions:

actions/checkout@v4

actions/setup-dotnet@v4

actions/upload-artifact@v4

These actions were being forced to run using Node.js 24.

This was a warning rather than the cause of the SQL initialization failures. It did not prevent the final workflow from passing.

10. Final Outcome
The database initialization is now separated into two independent scripts:

Database.sql handles database and table creation.

Insert_Data.sql handles initial data insertion.

The references in Docker Compose, the integration test project, MySqlFixture.cs, and GitHub Actions were updated to use the new structure.

Both local test projects passed, and all four required GitHub Actions checks passed.

The pull request was then ready for review.

Remaining requirement: At least one approving review from a user with write access was required before merging the pull request.

This documents the actual work we carried out, including the two separate CI failures and how we diagnosed them. It also captures the final successful verification rather than just describing the code changes.

do this in a .md syntax
Here is the complete documentation in plain Markdown (.md) syntax, ready to copy into a file such as SQL_IMPLEMENTATION.md.

# SQL Database Initialization – Implementation & CI Troubleshooting

## 1. Overview

This work focused on separating database initialization into two SQL scripts and ensuring that the database is initialized consistently across local development, Docker Compose, integration testing, and GitHub Actions.

The goal was to make the database setup easier to maintain while ensuring that automated tests and CI pipelines use the same database structure and initial data.

## 2. Database Structure

The original database initialization referenced a single file:

`Database/script.sql`

We changed the setup to use two separate SQL files:

```text
Database/
├── Database.sql
└── Insert_Data.sql
```

### Database.sql

Responsible for creating the database and its tables.

```sql
CREATE DATABASE IF NOT EXISTS simple_auctions;
USE simple_auctions;
```

This script establishes the database schema.

### Insert_Data.sql

Responsible for inserting the initial kitchen product data into the `Köksredskap` table.

Because the schema and seed data are executed in separate MySQL sessions in GitHub Actions, we added:

```sql
USE simple_auctions;
```

This ensures that the insert statements always target the correct database.

**Important:** A `USE` statement only applies to the current MySQL session. Selecting the database in `Database.sql` does not automatically select it in a separate MySQL command.

## 3. Docker Compose Integration

The Docker Compose configuration previously mounted the old `script.sql` file into MySQL's initialization directory.

We updated the volume configuration to mount both SQL files:

```yaml
volumes:
  - simplified_mysql_data:/var/lib/mysql
  - ./Database/Database.sql:/docker-entrypoint-initdb.d/001-schema.sql:ro
  - ./Database/Insert_Data.sql:/docker-entrypoint-initdb.d/002-seed-data.sql:ro
```

The numbered filenames ensure that the schema script is processed before the seed-data script.

### Important Docker behaviour

MySQL's Docker entrypoint executes initialization scripts when the database data directory is initially empty.

Changing the mounted SQL files does not automatically rerun initialization scripts against an existing persistent volume.

For a fresh initialization, an empty database volume is required. Existing database data should not be deleted without first considering whether it needs to be preserved.

## 4. Integration Test Configuration

During the CI investigation, the integration test project still referenced the old filename.

The original configuration in:

`tests/SimpleAuctions.Tests.Integration/SimpleAuctions.Tests.Integration.csproj`

referenced:

```xml
<None Include="..\..\Database\script.sql"
      Link="script.sql"
      CopyToOutputDirectory="PreserveNewest" />
```

We replaced this with references to both SQL files:

```xml
<ItemGroup>
    <None Include="..\..\Database\Database.sql"
          Link="Database.sql"
          CopyToOutputDirectory="PreserveNewest" />

    <None Include="..\..\Database\Insert_Data.sql"
          Link="Insert_Data.sql"
          CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
```

This ensures that both scripts are copied into the integration test output directory.

### MySqlFixture.cs

The integration test fixture also attempted to load the old `script.sql` file.

The original implementation was:

```csharp
await container.StartAsync();

string script = await File.ReadAllTextAsync(
    Path.Combine(AppContext.BaseDirectory, "script.sql"));

await container.ExecScriptAsync(script);
```

We updated it to load and execute both files:

```csharp
await container.StartAsync();

string databaseScript = await File.ReadAllTextAsync(
    Path.Combine(AppContext.BaseDirectory, "Database.sql"));

string insertScript = await File.ReadAllTextAsync(
    Path.Combine(AppContext.BaseDirectory, "Insert_Data.sql"));

await container.ExecScriptAsync(databaseScript);
await container.ExecScriptAsync(insertScript);
```

The execution order is important:

1. Start the MySQL container.
2. Execute `Database.sql`.
3. Execute `Insert_Data.sql`.

This allows the integration tests to work with the same schema and initia



# December 8, 2026 -- Admin Authorization Review Notes

## Purpose

Today we implemented and verified an admin-only API endpoint using both
automated integration tests and manual Postman requests.

The goal was to confirm three authorization outcomes:

-   An unauthenticated request is rejected with **401 Unauthorized**.
-   An authenticated normal user is rejected with **403 Forbidden**.
-   An authenticated administrator is allowed through with **200 OK**.

------------------------------------------------------------------------

## 1. Automated integration tests

We added/used an admin authorization integration test setup in:

-   `Endpoints/AdminEndpoints.cs`
-   `tests/SimpleAuctions.Tests.Integration/AdminAuthorizationTests.cs`
-   `tests/SimpleAuctions.Tests.Integration/MySqlFixture.cs`

The test project uses `WebApplicationFactory<Program>` and a MySQL
Testcontainers database.

### Admin endpoint behaviour

The endpoint is:

``` http
GET /api/admin
```

Its logic is:

1.  Read `UserId` from the current session.
2.  If there is no session user ID, return `401 Unauthorized`.
3.  Retrieve the user from `UserRepository`.
4.  If the user does not exist, return `401 Unauthorized`.
5.  If `user.IsAdmin` is false, return `403 Forbidden`.
6.  Otherwise, return `200 OK` with an admin-access response.

The endpoint uses:

``` csharp
return Results.StatusCode(StatusCodes.Status403Forbidden);
```

rather than `Results.Forbid()`. In this application, authentication is
session-based and no ASP.NET authentication handler is registered.
`Results.Forbid()` attempted to invoke an authentication service and
resulted in a 500 error. Returning the explicit 403 status code fixed
that.

`Program.cs` also contains:

``` csharp
public partial class Program { }
```

This makes the top-level `Program` class accessible to
`WebApplicationFactory<Program>`.

### Test users and database fixture

`MySqlFixture.ResetAsync()` creates two test accounts with real password
hashes:

  Account       Email                  Password              Admin
  ------------- ---------------------- --------------------- ---------
  Normal user   `user@example.test`    `UserPassword123!`    `false`
  Admin user    `admin@example.test`   `AdminPassword123!`   `true`

The fixture creates password hashes with `PasswordHasher<User>` and
resets the test database before the test class runs.

The fixture executes `Database.sql` and `Insert_Data.sql` by splitting
each script on semicolons and executing the resulting statements. This
works with the current scripts, but it is a simple approach and is not a
general-purpose SQL script parser.

### Test results

Command used:

``` bash
dotnet test tests/SimpleAuctions.Tests.Integration/SimpleAuctions.Tests.Integration.csproj
```

Result:

``` text
Test summary: total: 4; failed: 0; succeeded: 4; skipped: 0
```

The four passing tests were:

-   `AdminEndpoint_WithoutLogin_Returns401`
-   `AdminEndpoint_NormalUser_Returns403`
-   `AdminEndpoint_AdminUser_Returns200`
-   `BidRepositoryTests.Create_BidAtMaxAmount_IsSavedAndReadBackUnchanged`

### Important test-environment detail

The MySQL database created by Testcontainers is separate from the MySQL
database running through Docker Compose. Test users created by
`MySqlFixture` therefore do not automatically exist in the database used
by Postman.

The integration-test clients also needed HTTPS when logging in because
the application uses `CookieSecurePolicy.Always` in the `Testing`
environment. Without HTTPS, the secure session cookie was not sent on
the next request.

------------------------------------------------------------------------

## 2. Docker Compose and Postman troubleshooting

At first, Postman could not reach:

``` http
http://localhost:5000/api/admin
```

Postman showed:

``` text
ECONNREFUSED 127.0.0.1:5000
```

We checked the running containers with:

``` bash
docker compose ps
```

The API container was running, but its port output showed only:

``` text
8080/tcp
```

The database had a published port mapping:

``` text
0.0.0.0:3306->3306/tcp
```

The `api` section in `compose.yaml` already contained the correct
mapping:

``` yaml
ports:
  - "5000:8080"
```

The running container had not been created with the current mapping. We
recreated the API service using:

``` bash
docker compose up -d --build api
```

After that, the API port was published as expected:

``` text
0.0.0.0:5000->8080/tcp
```

Postman could then reach the API.

------------------------------------------------------------------------

## 3. Manual Postman verification

We used the Docker Compose database for the manual tests.

### Test A -- No login

Request:

``` http
GET http://localhost:5000/api/admin
```

Expected: `401 Unauthorized`

Actual: **401 Unauthorized -- passed**

This confirmed that an unauthenticated request was rejected.

### Test B -- Register a normal user

Request:

``` http
POST http://localhost:5000/api/users
```

Body:

``` json
{
  "username": "postmanuser",
  "email": "postmanuser@example.com",
  "password": "UserPassword123!"
}
```

Expected: `201 Created`

Actual: **201 Created -- passed**

Response included:

``` json
{
  "id": 1,
  "email": "postmanuser@example.com",
  "isAdmin": false
}
```

This confirmed that public registration created a normal user.

The registration implementation sets the new user's admin flag to
`false`:

``` csharp
var user = new User(0, email, "", username, false);
```

The registration endpoint validates the username, email and password
using `UserRegistrationRules.Validate(...)`, hashes the password using
`IPasswordHasher<User>`, and creates the user through `UserRepository`.

### Test C -- Log in as the normal user

Request:

``` http
POST http://localhost:5000/api/auth/login
```

Body:

``` json
{
  "email": "postmanuser@example.com",
  "password": "UserPassword123!"
}
```

Expected: `200 OK`

Actual: **200 OK -- passed**

Postman received a session cookie. The login endpoint stores the user's
ID in the session:

``` csharp
context.Session.SetInt32("UserId", user.Id);
```

### Test D -- Normal user accesses the admin endpoint

Request:

``` http
GET http://localhost:5000/api/admin
```

We reused the same Postman cookie jar from the login request.

Expected: `403 Forbidden`

Actual: **403 Forbidden -- passed**

This confirmed that the user was authenticated but did not have admin
privileges.

### Test E -- Register an admin candidate

We registered a second account through the public registration endpoint:

``` http
POST http://localhost:5000/api/users
```

Body:

``` json
{
  "username": "postmanadmin",
  "email": "postmanadmin@example.com",
  "password": "AdminPassword123!"
}
```

Actual: **201 Created -- passed**

As expected, this account was initially created with `is_admin = 0`.
Public registration does not grant admin privileges.

### Test F -- Promote the development test account

We used DBeaver's SQL editor connected to the Docker Compose `auktioner`
database to promote the account manually:

``` sql
UPDATE `Användare`
SET is_admin = TRUE
WHERE email = 'postmanadmin@example.com';
```

We verified the result with:

``` sql
SELECT id, username, email, is_admin
FROM `Användare`
WHERE email = 'postmanadmin@example.com';
```

DBeaver showed:

    id username       email                        is_admin
  ---- -------------- -------------------------- ----------
     2 postmanadmin   postmanadmin@example.com            1

This was a development/testing operation, not a public API feature.

### Test G -- Log in as the admin

Request:

``` http
POST http://localhost:5000/api/auth/login
```

Body:

``` json
{
  "email": "postmanadmin@example.com",
  "password": "AdminPassword123!"
}
```

Expected: `200 OK`

Actual: **200 OK -- passed**

The response confirmed:

``` json
{
  "user": {
    "id": 2,
    "email": "postmanadmin@example.com",
    "isAdmin": true
  }
}
```

### Test H -- Admin accesses the admin endpoint

Request:

``` http
GET http://localhost:5000/api/admin
```

We used the same Postman cookie jar so the admin session was sent.

Expected: `200 OK`

Actual: **200 OK -- passed**

This confirmed that an authenticated administrator could access the
endpoint.

------------------------------------------------------------------------

## 4. Postman results summary

  Scenario                            Expected status   Actual status Result
  --------------------------------- ----------------- --------------- --------
  No session → `GET /api/admin`                   401             401 Passed
  Register normal user                            201             201 Passed
  Normal user login                               200             200 Passed
  Normal user → `GET /api/admin`                  403             403 Passed
  Register admin candidate                        201             201 Passed
  Promote admin in development DB      `is_admin = 1`             `1` Passed
  Admin login                                     200             200 Passed
  Admin → `GET /api/admin`                        200             200 Passed

------------------------------------------------------------------------

## 5. Points to review tomorrow

These are review questions and follow-up checks, not claims that the
work is incomplete or incorrect.

1.  **Review `AdminEndpoints.cs` line by line.**
    -   Why do we read `UserId` from the session?
    -   Why do we retrieve the user from the database?
    -   Why do we distinguish between 401 and 403?
    -   Why do we return a limited response rather than the complete
        user object?
2.  **Review `AdminAuthorizationTests.cs` line by line.**
    -   What does `WebApplicationFactory<Program>` do?
    -   Why do we use a test database?
    -   Why do we log in through the API in the normal-user and admin
        tests?
    -   Why must the login client use HTTPS in the `Testing`
        environment?
3.  **Review session-cookie handling.**
    -   How does the login response set the session cookie?
    -   How does Postman retain and send it?
    -   What happens when we log in as a different user?
4.  **Review registration and privilege boundaries.**
    -   Confirm that public registration always sets `IsAdmin` to
        `false`.
    -   Check that no public endpoint allows a user to promote
        themselves.
    -   Discuss how administrator accounts should be created or managed
        outside public registration.
5.  **Review the manual test documentation.**
    -   Decide where to record the Postman requests, expected results
        and actual results.
    -   Keep the manual Postman evidence distinct from the automated
        integration-test results.
6.  **Check the final Git changes.**
    -   Review `git status` and `git diff`.
    -   Confirm which files should be committed.
    -   Avoid committing secrets or local-only configuration.

------------------------------------------------------------------------

## 6. Key distinction to remember

-   **Authentication** answers: "Who are you?" In this application,
    login establishes a session and stores the user's ID.
-   **Authorization** answers: "Are you allowed to do this?" The admin
    endpoint checks the user's `IsAdmin` property.

The three main outcomes are:

-   `401 Unauthorized` -- no valid authenticated session.
-   `403 Forbidden` -- authenticated, but insufficient permission.
-   `200 OK` -- authenticated and authorized.

**Status at the end of December 8:** The admin authorization integration
tests passed (4/4), and the manual Postman checks confirmed the
unauthenticated, normal-user and administrator scenarios.


# Seed Data Duplicate Prevention -- December 9, 2026

## Problem

`Insert_Data.sql` inserted the same eight rows into `Köksredskap` every
time the script ran. It had no duplicate protection.

## Changes made

1.  Added a unique constraint to the product name:

``` sql
ALTER TABLE `Köksredskap`
ADD CONSTRAINT uq_koksredskap_namn UNIQUE (Namn);
```

2.  Updated the INSERT statement to handle existing names:

``` sql
ON DUPLICATE KEY UPDATE
    Namn = VALUES(Namn);
```

This means an existing product name will not create another row when the
seed script is run again.

## Verification

-   Executed the updated `Insert_Data.sql` twice.
-   Checked the table using `SELECT COUNT(*) FROM`Köksredskap`;`.
-   The count remained **8** after both executions.

**Result:** Duplicate prevention was verified.

## Follow-up

Add the unique constraint to `Database.sql` as well, so newly created
databases receive the same protection. During review, consider replacing
the deprecated `VALUES()` syntax with the newer MySQL row-alias syntax.
