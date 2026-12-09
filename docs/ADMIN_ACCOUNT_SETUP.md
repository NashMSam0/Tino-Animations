# First administrator account

The backend supports a one-time administrator bootstrap at `POST /api/v1/admin/bootstrap`. It creates the `Administrator` role and grants it to the configured email. Public registration never grants elevated access. The endpoint stops accepting setup requests as soon as an administrator exists.

## Before setup

The API must be deployed with its production database configured and Identity migrations applied. Configure these temporary API environment variables in the hosting provider's secret settings:

- `AdminBootstrap__Email` — `nyashamsam@gmail.com`
- `AdminBootstrap__Token` — a unique random secret of at least 32 characters

Keep the token private. Do not put it in Git, the frontend, or a chat message. Use a password manager or a local password generator for the account password.

## Create the account

Send a JSON `POST` request to the deployed API's `/api/v1/admin/bootstrap` endpoint with the configured email, a new password of at least 12 characters, and the setup token. The request must include an allowed browser `Origin` header. The successful response sets the normal HTTP-only login cookie.

Example request body (replace the placeholders locally; never commit a real token or password):

```json
{
  "email": "nyashamsam@gmail.com",
  "password": "<your-new-password>",
  "setupToken": "<your-one-time-token>"
}
```

After receiving `201 Created`, immediately remove `AdminBootstrap__Email` and `AdminBootstrap__Token` from the hosting provider and restart/redeploy the API. The account and role remain in the database; the public bootstrap endpoint becomes disabled.

The administrator role currently protects `/api/v1/admin/me`. Further content-management screens and admin operations must be implemented separately before the account can manage books or catalogue content through the website.
