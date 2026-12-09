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

