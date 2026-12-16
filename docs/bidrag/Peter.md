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
POST http://localhost:5001/api/users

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

------------------------------------------------------------------------

## API tests: WebApplicationFactory content root

### CI failure

CI job `148223404510` reported that all seven API tests failed during
startup with:

```text
System.InvalidOperationException: Solution root could not be located
```

The tests ran from
`tests/SimpleAuctions.Tests.Api/bin/Release/net10.0/`. The repository has
no solution file, so the default `WebApplicationFactory` content-root
search could not find the application project.

### Fix

- Added `ApiWebApplicationFactory`, which sets the application content
  root to the repository root using a path relative to the test output
  directory.
- Updated all API tests to use this shared factory.
- Made the web application's top-level `Program` class public so the
  factory starts the actual application entry point.
- Configured ephemeral data protection keys and cleared test logging
  providers so local tests do not depend on user-level Windows key files
  or Event Log permissions.

### Verification

Ran the same API test project in Release configuration:

```text
dotnet test tests/SimpleAuctions.Tests.Api --configuration Release
Passed: 7, Failed: 0
```

**Conclusion:** All seven API tests pass with the explicit content root;
the tests no longer need a solution file to locate the application.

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

------------------------------------------------------------------------

# December 13, 2026 -- Seller Bid Restriction and Admin Auction Deletion

## Purpose

We manually verified two behaviors through Postman:

- A seller cannot place a bid on their own auction. The API returns **403
  Forbidden** (R-05 / AV-04). The restriction applies when the seller is
  an administrator as well; an administrator may still bid on another
  user's auction.
- Only an administrator can delete an auction through the admin route.
  The auction and its bids are removed together.

## Isolated Postman environment

The manual deletion checks used the separate Compose setup in
`compose.postman-test.yaml`:

- API: `http://localhost:5001`
- MySQL host port: `localhost:3310`
- Auction used: ID `3`, named `Postman Admin Delete Test`
- Three bids existed on the auction before deletion.

This test target was separate from the regular local API/database ports.
The checks below were made against the isolated test environment; no
production database was involved.

## Manual results

| Scenario | Request/result | Data check |
| --- | --- | --- |
| Seller bids on their own auction | Bid request returned **403 Forbidden** | The bid was not accepted. |
| No login attempts admin deletion | `DELETE /api/admin/auctions/3` returned **401 Unauthorized** | The auction and its bids remained. |
| Normal user attempts admin deletion | `DELETE /api/admin/auctions/3` returned **403 Forbidden** | The auction and its bids remained. |
| Admin deletes the auction | `DELETE /api/admin/auctions/3` returned **204 No Content** | Subsequent `GET /api/auctions/3` and `GET /api/auctions/3/bids` returned **404 Not Found**. |

These are manual Postman results. They do not mean the automated test
suite was run during this review.

## Implementation and remaining automated coverage

The admin deletion route is in `Endpoints/AdminEndpoints.cs` at
`DELETE /api/admin/auctions/{id:int}`. The repository operation in
`Repositories/AuctionRepository.cs` removes the auction's bids and the
auction in a database transaction. The authorization outcomes are 401
for a missing/invalid session, 403 for a non-admin, 204 for a successful
deletion, and 404 when the auction does not exist.

The seller restriction is implemented in `Endpoints/BidEndpoints.cs`,
where the authenticated user's ID is compared with the auction's
`SellerId` before accepting the bid.

AV-04 automated regression covered;
test for the seller restriction and an API test that verifies the 403
response. The manual Postman retest is recorded as TC-18 in
`docs/MANUAL_TESTS.md`. Admin deletion cases are documented there as
TC-27 through TC-29; the integration test code is in
`tests/SimpleAuctions.Tests.Integration/AdminAuthorizationTests.cs`, but
its results should only be reported after that suite has actually been
run.

------------------------------------------------------------------------

# December 15, 2026 -- Auction Listing Integration Tests

## Automated test run

After Docker was available, the integration test project was run from the
repository root:

```powershell
dotnet test tests/SimpleAuctions.Tests.Integration
```

**Result:** 16 passed, 0 failed, 0 skipped.

The passing suite included the auction listing tests for R-32 and R-33:

- `AuctionRepositoryTests.GetAll_ExcludesEndedAuctionsByDefault`
- `AuctionRepositoryTests.GetAll_IncludeEndedTrue_ReturnsEndedAndActiveAuctions`
- `AuctionRepositoryTests.GetAll_AuctionEndingExactlyNow_IsStillActive`
- `AuctionRepositoryTests.GetAll_SortsAllFieldsAscendingAndDescending`

These integration tests use the disposable MySQL database started through
Testcontainers. The successful run confirms the listing filter and sort
queries worked against MySQL, including both sort directions and the
auction ID tie-breaker.

The same run also included the AV-04 seller-bid regression test in
`AdminAuthorizationTests`; the test verifies the seller receives **403
Forbidden** and no bid is saved.

## Manual Postman check of the auction list

The Postman test environment was used at `http://localhost:5001` to send:

```http
GET /api/auctions?sortBy=name&sortOrder=asc
```

**Result:** `200 OK`; the response contained one auction (ID 2,
`Postman Admin Delete Test`). This confirms the request returned a list,
but one result is not enough to verify ascending or descending ordering.

The normal-user account from the `MySqlFixture` is documented in the
"Test users and database fixture" section above. It is in the disposable
MySQL container started by integration tests. The Postman Compose
environment uses a separate database and does not seed this account
automatically.

-----------------------------------------------------------------------

# December 15, 2026 -- Auction Winner and Missing-Auction Bid Tests

## Purpose

This session covered two API behaviors:

- An ended auction shows the highest bidder as the winner, including the
  bidder's ID and username.
- Trying to bid on an auction that does not exist returns **404 Not Found**.

## Ended-auction winner tests

The new integration test class is
`tests/SimpleAuctions.Tests.Integration/AuctionWinnerEndpointTests.cs`.
It uses the disposable MySQL database from `MySqlFixture` and reads the
auction through `GET /api/auctions/{id}`.

| Scenario | Expected result | Automated test | Result |
| --- | --- | --- | --- |
| Ended auction with bids of 10.50 and 11.00 | `ended: true`; `currentPrice: 11.00`; winner is user ID 3, username `normaluser` | `GetAuction_WhenEndedWithBids_ReturnsHighestBidderAsWinner` | **PASS** |
| Active auction with a bid | `ended: false`; `winner: null` | `GetAuction_WhenActiveWithBid_DoesNotReturnWinner` | **PASS** |
| Ended auction without bids | `ended: true`; `currentPrice: null`; `winner: null` | `GetAuction_WhenEndedWithoutBids_ReturnsNoWinner` | **PASS** |

**Test run:** 3 passed, 0 failed, 0 skipped. Build succeeded.

## Bid on an unknown auction

The test was added to
`tests/SimpleAuctions.Tests.Integration/AdminAuthorizationTests.cs`,
which already provides an authenticated API client and the MySQL fixture.
It sends `POST /api/auctions/999/bids` with an amount of 10 as a logged-in
user.

**Expected and actual:** `404 Not Found`; no bid was saved. The test
`PlaceBid_WhenAuctionDoesNotExist_Returns404` passed (1 passed, 0 failed,
0 skipped; build succeeded).

The endpoint already checked whether the auction exists before processing
the bid, so this session added regression coverage for the missing error
case rather than changing that behavior.

## Conclusion

Both requested behaviors are covered by passing API integration tests.
The winner tests also confirm that active auctions do not show a winner
and ended auctions without bids return no winner.
