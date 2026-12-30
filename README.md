# Personal Job Automation Worker

lightweight ,  polls  from exposed Ouedkniss api for the newest job postings, filters and deduplicates them against a local **SQLite** database, and dispatches new listings to **Telegram** 24/7.

---

```text
Periodic Timer tick
   │
   ▼
Query → Fetch latest listings over GraphQL
   │
   ▼
Map & filter → JobListing & drop noise
   │
   ▼
Compare → Skip listings already stored in the DB
   │
   ▼
  → SendJob + save to SQLite
