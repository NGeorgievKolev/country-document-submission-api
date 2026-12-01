# Country Document Submission API

A small ASP.NET Core API for submitting country documents through a fixed two-step workflow. A Country Editor uploads a document and sends it for review, the assigned Country Reviewer approves it or returns it, and once it is approved the Editor distributes it to a recipient. Every version sent for review is kept as an immutable snapshot, and every successful workflow action is recorded in an audit trail.

It runs on .NET 10 with EF Core and SQLite, so the only thing you need is the .NET 10 SDK.

## Getting started

Clone the repository and run the API from the root folder:

```bash
dotnet run --project src/CountrySubmission.Api
```

Then open <http://localhost:5042/swagger>. On the first start the app creates `src/CountrySubmission.Api/countrysubmission.db`, applies the migrations and seeds a few fictional users, countries and recipients. To start over, stop the application and delete that file.

## Signing in locally

There is no real login. Instead, you send the user name of a seeded user in the `X-Dev-User` header. In Swagger, click **Authorize**, type a user name and you are that user until you log out. `GET /api/me` shows who you are and your role in each country.

| User | Northland (NRL) | Southmere (SMR) |
|---|---|---|
| `north.editor1`, `north.editor2` | Editor | – |
| `north.reviewer1`, `north.reviewer2` | Reviewer | – |
| `south.editor` / `south.reviewer` | – | Editor / Reviewer |
| `dual.role` | Reviewer | Editor |
| `no.access` | – | – |

The header only says *who* you claim to be. Roles and countries always come from the database. This is strictly a local demo mechanism, so the app refuses to start outside the `Development` and `Testing` environments.

## The workflow

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> InReview: submit
    InReview --> Returned: return
    InReview --> Approved: approve
    Returned --> InReview: resubmit
    Approved --> Distributed: distribute
```

While a submission is in `Draft` or `Returned`, an Editor can upload a new document and change the reviewer. Each submit creates the next snapshot (v1, v2, …), even if the document did not change. The reviewer has to send the ID of the snapshot they are deciding on. If a newer version was submitted in the meantime, the request fails with 409 instead of approving the wrong document.

## Trying it in Swagger

Authorize as `north.editor1` and create a submission with `POST /api/submissions`:

```json
{ "countryCode": "NRL", "title": "Country Partnership Framework" }
```

Copy the `id` from the response and use it for the next calls:

1. `PUT /api/submissions/{id}/document`: upload a small PDF or DOCX file.
2. `GET /api/submissions/{id}/eligible-reviewers`: copy the `id` of `north.reviewer1`.
3. `PUT /api/submissions/{id}/reviewer` with `{ "reviewerId": "..." }`.
4. `POST /api/submissions/{id}/submit`: the response contains `pendingReviewSnapshotId`. That is snapshot v1.

Now switch to `north.reviewer1` and send it back with `POST /api/submissions/{id}/return`:

```json
{ "snapshotId": "<v1>", "comment": "Please update the results framework." }
```

As `north.editor1`, upload a revised file and submit again to get v2. As `north.reviewer1`, try approving v1 first and you get a 409. Then approve with `{ "snapshotId": "<v2>" }`. Finally, as `north.editor1`, pick a recipient from `GET /api/submissions/{id}/eligible-recipients` and call `POST /api/submissions/{id}/distribute` with `{ "recipientId": "..." }`.

`GET /api/submissions/{id}/history` shows the full audit trail. `GET /api/submissions/{id}/snapshots` lists both versions, and each one can be downloaded with `GET /api/submissions/{id}/snapshots/{snapshotId}/document`.

A couple of things worth trying: as `south.editor`, the submission simply does not exist (404), and as `north.reviewer2` you can read it but not approve it (403).

Errors come back as `application/problem+json`: 400 for invalid input, 401 without a known user, 403 for a missing role or assignment, 404 for missing or other-country resources, and 409 for workflow and concurrency conflicts.

## How the code is organized

The solution is a single web app split into four projects:

- **Domain**: the `Submission` aggregate. All workflow rules, snapshots and audit entries live here.
- **Application**: one folder per use case, plus the country-based authorization checks.
- **Infrastructure**: EF Core, SQLite, migrations and seed data.
- **Api**: Minimal API endpoints, the development authentication and error handling.

I kept it to one aggregate and plain handler classes. A typical change loads the submission, checks access for the submission's country, calls a domain method and saves once. The workflow change, any new document content and the audit entry are therefore committed in the same transaction. Concurrent changes to the same submission are detected with an optimistic concurrency version and return 409.

## Running the tests

```bash
dotnet test
```

The domain tests are plain unit tests. Everything else runs against a real SQLite file created for each test, and the HTTP tests host the full API with the same `X-Dev-User` authentication. CI runs the same command in Release on GitHub Actions.

## Limitations

This is a take-home project, so a few things are deliberately simple. Authentication is a header, not a real identity provider. Uploaded files are stored in SQLite and only checked by extension, content type and file signature, with no malware scanning. Snapshots and audit entries can't be changed through the application, but someone with direct access to the database file could still change them. There are no notifications and no real document delivery.

The full list of assumptions and trade-offs is in [docs/assumptions.md](docs/assumptions.md). There is also a short proposal for an AI drafting assistant in [docs/ai-assistant-concept.md](docs/ai-assistant-concept.md). It is only an idea and is not implemented.
