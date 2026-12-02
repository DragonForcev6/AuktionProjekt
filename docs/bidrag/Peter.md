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
{
    "message": "Username must be between 1 and 50 characters and contain no spaces."
}

We dont allow duplicates
  {
        message = "Email or username is already registered."
        };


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


