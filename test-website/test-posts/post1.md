# Designing Idempotent APIs That Survive Retries

Every network is unreliable, every client retries eventually, and every team learns
this the hard way after the first duplicate charge. Idempotency is how you make
retries safe. It is not a library you bolt on at the end; it is a property you design
into the shape of your API.

## What idempotency actually means

An operation is idempotent if performing it twice has the same effect as performing it
once. `GET` and `DELETE` are naturally idempotent. `POST /orders` usually is not.
That single endpoint is where most production incidents live.

There are two broad strategies:

1. **Natural idempotency.** The client supplies the identity of the resource, for
   example `PUT /orders/abc123`. Repeating the request overwrites the same record.
2. **Idempotency keys.** The client generates a unique key per logical operation and
   sends it in a header. The server records the key and replays the original result.

Natural idempotency is simpler and should be your default. Idempotency keys are for
operations where the server owns ID generation, such as payments or job submission.

## A practical idempotency key flow

The contract looks like this:

```http
POST /v1/payments
Idempotency-Key: 0d1f9c2a-6b8e-4e1a-9a63-7f2c1d4b8e11
Content-Type: application/json

{"amount": 4200, "currency": "USD", "customer": "cus_8812"}
```

On the server:

1. Validate the key format. Reject missing keys on unsafe endpoints.
2. Try to insert a row into an `idempotency_keys` table with a unique constraint on
   `(account_id, key)`. This insert is the lock.
3. If the insert succeeds, process the request and store the response status and body.
4. If the insert conflicts, read the existing row. If it is complete, return the stored
   response. If it is still in progress, return `409 Conflict` with a retry hint.
5. Expire keys after a window that comfortably exceeds your clients' retry policy,
   usually 24 hours to 7 days.

The important detail is that step 2 uses the database's uniqueness guarantee. A
read-then-write check is a race waiting to happen.

## Scope keys to the right thing

Keys should be scoped per account or per API credential. A global namespace lets one
tenant's key collide with another's, and it turns a harmless client bug into a
cross-tenant data leak. Store the request fingerprint too — a hash of the method, path,
and body. If a client reuses a key with a different payload, return `422` rather than
silently replaying the old response.

## Handle the in-progress case honestly

Clients hate `409`, but it is better than a duplicate. Document the retry behavior and
include a `Retry-After` header. If your operation is fast, you can also hold the
connection briefly and poll the row, but keep that bounded.

## What to store

- The key and its scope
- A request fingerprint
- Response status, headers you commit to, and body
- Creation and completion timestamps

Do not store the raw request body unless you have a retention policy for it. Payment
data has a way of ending up in places it should not.

## Failure modes to test

- Two identical requests arriving within milliseconds
- A request that crashes after the insert but before completion
- A retry with the same key and a different body
- Key expiry during a long client retry loop
- A client that generates a fresh key on every retry — the most common bug of all

That last one deserves an explicit note in your docs. Idempotency only works if the
client reuses the key. Show a code sample, not just a table of headers.

## Closing thoughts

Idempotency is a small amount of schema and a large amount of discipline. The design
work is mostly deciding what the identity of an operation is, and then making that
identity durable. Do it before your first duplicate charge, not after.

Next time you add a `POST` endpoint, ask one question: if this arrives twice, what
breaks? The answer will tell you which strategy you need.
