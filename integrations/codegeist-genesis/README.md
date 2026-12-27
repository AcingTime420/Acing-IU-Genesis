# Genesis Context Gate — Codegeist 2026

Category: Apps for Software Teams. A small Jira Forge issue panel that collects live issue context, unresolved blockers (recognized English link labels only), subtasks, ownership, description and remote-link metadata into an explicit human review checklist. It does not issue approvals or certify readiness. No external services or LLM calls.

## Install locally

Node 22.12+ or a compatible current Node version and npm required. Install Forge CLI separately following https://developer.atlassian.com/platform/forge/getting-started/. Sign in with your own Atlassian account; never share an API token in chat.

```sh
npm ci
npm test
npm run build
forge register "Genesis Context Gate"
forge lint
forge deploy
forge install
```

Registration assigns a real app ID to manifest.yml; the checked-in manifest deliberately omits it. Select a development site with Jira, and verify the consent scopes. Do not commit credentials. Use https://developer.atlassian.com/platform/forge/distribute-your-apps/ to create a judge installation link after validation and sharing approval.

## Verification

Local: 8 unit tests and Vite build passed on Node 24.24.0 (2026-12-20). Forge lint/deploy, live Jira APIs and user permission isolation remain unverified. Test actual issue with and without prerequisites, no links, blocked tasks, revoked Jira access and permission-restricted links. Linked resource contents are NOT verified. The read-only acknowledgement is view-local and resets on refresh; not an evidence receipt.

## Demo (under 5 minutes)

0:00 problem: context exists across tools but isn't approval. 0:45 open test issue with missing description/assignee or unresolved blocker. 1:30 show evidence checklist and linked Confluence decision. 2:20 correct issue through normal Jira UI, refresh panel; demonstrate unknown state on missing link access. 3:10 acknowledge review, showing no approval/write. 3:40 explain Forge as-user boundary and Genesis design; show tests and limitations. 4:30 recap impact. Record live deployment, no fabrication.

## Bonus tracks

Not implemented or claimed: Rovo/Assignable Agents, Forge MCP server, Teamwork Graph API integration, Marketplace listing. A standard Jira issue-link and remote-link read is not Teamwork Graph API usage. Consider bonuses only after installed core works and actual platform-specific tests and evidence exist.

## Data and security

No credential collection, no external network egress, no backend app credentials, no write scopes, no approval persistence; Jira permissions and Forge scope limit API calls. Treat issue text as untrusted (render via textContent). Resource links are only HTTPS without userinfo and are opened by a user click; external link contents not trusted. Missing API context remains unknown. See AUTHENTICATION.md. No claim of production release.

## Release gate

Owner validates site access, Forge lint, installation, scope consent, realistic data, failure behavior, accessibility and review; then create judge share link, public demo (under five minutes), Devpost submission and optionally Marketplace only with approval. No entry submitted yet.

