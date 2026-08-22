# Reporting System API — Integration Guide

This is a guide for an external system that wants to render your company's reports
programmatically, without a person logging into the web UI.

## 1. Get an API key

API keys are issued by a **Company Master** account, from inside the app:

1. Log in as your company's Master
2. Go to **API Keys** in the navbar
3. Give the key a name (e.g. "Accounting System Integration") and click **Create Key**
4. **Copy the key immediately** — it's shown once, looks like `rk_live_xxxxxxxxxxxx...`,
   and cannot be retrieved again afterward. If it's lost, revoke it and create a new one.

Treat this key like a password. Anyone who has it can act as your company against the API.
Store it in your own system's secrets/environment configuration — never commit it to source
control or share it over an insecure channel.

## 2. Authenticate every request

Send the key as a **Bearer token** in the `Authorization` header on every API call:

```
Authorization: Bearer rk_live_xxxxxxxxxxxx...
```

There is no login step, no session, no cookie — this single header is the entire
authentication mechanism. Every request is independently authenticated.

## 3. Base URL

```
https://d39zcb5tm14rxf.cloudfront.net/api/v1
```

(`https://localhost:44379/api/v1` during local development.)

**Always use the HTTPS address.** The application is also reachable over plain
HTTP on its Elastic Beanstalk hostname, but your API key would travel across the
network in clear text — anyone able to observe the connection could read it and
use it as you. Point your integration at the HTTPS URL and nothing else.

## 4. Endpoints

### `GET /templates`

Lists every template your company owns.

```
GET /api/v1/templates
Authorization: Bearer rk_live_...
```

```json
[
  { "id": "4b25a09f-...", "name": "invoice", "type": "Body", "updatedAt": "2026-08-20T08:48:33Z" }
]
```

### `GET /templates/{id}`

Metadata for one template, plus `sampleData` — a real example of the JSON shape it expects,
taken directly from the template's own stored data source. Use this to understand what
fields to send.

```
GET /api/v1/templates/4b25a09f-.../
Authorization: Bearer rk_live_...
```

### `GET /templates/{id}/render-example`

Returns a **ready-to-use render request** — exactly the body `POST /reports/{id}/render`
expects, pre-assembled. Copy this entire response and use it as-is; there's nothing to
edit or restructure.

```json
{
  "format": "pdf",
  "data": { ... }
}
```

### `POST /reports/{id}/render`

Renders the template against the JSON you send, and returns a PDF.

```
POST /api/v1/reports/4b25a09f-.../render
Authorization: Bearer rk_live_...
Content-Type: application/json

{
  "format": "pdf",
  "data": { ...your own data, shaped like the template expects... }
}
```

Response: `200 OK`, `Content-Type: application/pdf`, the file itself as the response body.

## 5. A safe way to test before integrating

Because report data can be large and deeply nested, hand-editing JSON in a browser tool is
easy to get wrong. The safest path:

1. Call `GET /templates/{id}/render-example`
2. Take that **entire** response, unmodified
3. Send it as the **entire** body of `POST /reports/{id}/render`

Don't wrap it, re-nest it, or paste it as a string inside another JSON object — send it
exactly as received.

## 6. Error responses

| Status | Meaning |
|---|---|
| `401 Unauthorized` | Missing, malformed, or revoked API key |
| `404 Not Found` | Template doesn't exist, or doesn't belong to your company (both cases look identical — this is intentional, so a key can never be used to probe for other companies' template IDs) |
| `400 Bad Request` | Request body is missing `data`, or `format` isn't `"pdf"` |
| `422 Unprocessable Entity` | The template couldn't be rendered with the data you sent |
| `429 Too Many Requests` | You've exceeded the rate limit — see below |

## 7. Rate limits

Requests are limited to **60 per minute per API key**. The limit is counted
against the key itself, not your IP address, so multiple servers sharing one key
share one budget — and issuing a separate key per integration gives each its own.

Exceeding it returns `429 Too Many Requests`. Nothing is rendered and nothing is
charged against your account; the request simply didn't happen.

If you're rendering in bulk — a monthly payroll run, for example — pace the loop
rather than firing every request at once, and treat a `429` as "wait and retry"
rather than a failure. A short delay between calls, or a retry after a pause on
receiving `429`, is enough.

## 8. Interactive documentation

The same three endpoints are also documented at `/swagger`, with a "try it out" option —
useful for exploring the API without writing any integration code first.

## 9. Key management

- One company can hold multiple keys — for example, separate keys per integration or environment.
- **Revoke** a key from the API Keys page the moment it's no longer needed, or if it may have leaked. Revocation takes effect immediately — the very next request using that key is rejected.
- Keys have no expiry by default; rotate them periodically as a matter of good practice.
