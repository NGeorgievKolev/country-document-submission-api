# Assumptions and trade-offs

The assignment describes the roles and the workflow but leaves some details open. These are the choices I made, plus the limitations you should know about.

1. **One role per country.** A user is either an Editor or a Reviewer in a given country, but can have different roles in different countries. This only separates editing and reviewing based on the *current* role. If someone moves from Editor to Reviewer, nothing stops them from reviewing a submission they edited earlier.

2. **Editors work as a team.** Any Editor of the submission's country can act on it, not only the creator. The audit trail records who did what. It contains successful actions only; rejected requests are only logged.

3. **Everyone in the country can read.** Editors and Reviewers can see all submissions, snapshots, documents and history in their countries.

4. **Other countries look like missing data.** A submission from a country you don't belong to returns 404, the same as one that doesn't exist. A missing role or a missing reviewer assignment within your own country returns 403.

5. **Roles are checked on every request.** The assigned reviewer must still be a Reviewer of the country when the editor assigns them, when the editor submits, and when the reviewer decides. Assigning someone who isn't a Reviewer there is a 400. If the assigned reviewer has lost the role before submission, submitting is a 409 and another reviewer has to be assigned. A removed role takes effect on the next request, not during one that is already running.

6. **Reviews refer to a specific snapshot.** Approve and return need the ID of the pending snapshot. This prevents decisions on an outdated version, but it can't prove that someone actually read the document. A return needs a comment; an approval doesn't.

7. **Resubmitting without a new upload is allowed.** Each submit still creates a new snapshot. Distribution happens once and uses the approved snapshot. The recipient must be a seeded recipient of the same country, otherwise the request is a 400. There is no external delivery or notification. Nothing can be cancelled or deleted.

8. **The `X-Dev-User` header is a demo, not authentication.** Anyone who can reach the API can pretend to be any seeded user. The app only starts in `Development` and `Testing`, and the launch profile listens on localhost only. `AllowedHosts` only filters Host headers; it isn't access control.

9. **No antiforgery on the upload endpoint.** Antiforgery protects cookie-based logins. Here the identity comes from a custom header, which a browser can't add to a cross-site request without CORS, and CORS isn't enabled.

10. **Basic file checks only.** PDF and DOCX up to 10 MB, configurable through `DocumentUpload:MaxSizeBytes`. The API checks the extension, the content type and the file signature. A DOCX must also contain a Word document part. There is no malware scanning. ASP.NET Core buffers the multipart upload before the endpoint runs, so country access is checked after the body has been received, within the size limit.

11. **Documents are stored in SQLite.** This keeps the content and the workflow change in one transaction and needs no extra storage. The downside is a growing database and whole files held in memory. In production I would move the content to blob storage and deal with the consistency issues that brings.

12. **Immutability is enforced by the application.** Neither the domain nor the `DbContext` allows changing or deleting snapshots, audit entries or document content. Direct access to the database file bypasses both. Some references stored inside EF Core complex types also have no database foreign key: the document content ID, the distribution recipient and snapshot, and the approved snapshot ID.

13. **Errors and caching.** All errors are returned as `application/problem+json`, whatever the `Accept` header says. All `/api` responses send `Cache-Control: no-store` because they contain country-specific data.

14. **Fictional data only.** All countries, users and recipients in the seed data are made up.
