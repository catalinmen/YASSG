# Notes on Caching: TTLs, Stampedes, and Stale Reads

Caching is one of those topics where the basics are easy and the failure modes are
subtle. These are working notes I keep coming back to when adding a cache to a service.

## Decide what stale means first

Before choosing Redis or a TTL, answer a product question: how old may this data be
before it causes a problem? A user's profile photo can be minutes old. An account
balance cannot be seconds old. Write the answer down. Every later decision follows
from it.

There are three common consistency choices:

- **Read-through with a TTL.** Simple, bounded staleness, easy to reason about.
- **Write-through.** Update the cache on write. Fresher, but writes become slower and
  can fail in new ways.
- **Explicit invalidation.** Delete or update keys when the source changes. Fastest to
  reflect changes, hardest to get right across multiple writers.

Most systems should start with read-through plus a TTL. It is the option with the
fewest ways to be wrong.

## Cache keys are an API

A key like `user:profile:{id}` is a contract. Include the data version in the key when
the shape changes:

```
user:profile:v2:{id}
```

Otherwise a deploy that adds a field will serve old cached objects missing that field,
and someone will spend an afternoon debugging a null. Versioning keys also makes
rollbacks safe: the old version reads its old keys, the new version reads new ones.

## The stampede problem

When a popular key expires, many requests miss at once and all of them hit the
database. Under load this can look like an outage.

Three mitigations:

1. **Single-flight.** The first miss takes a lock and recomputes; the rest wait for the
   result. In-process locks work for one instance; distributed locks are needed across
   instances.
2. **Probabilistic early refresh.** Refresh a key slightly before it expires, with
   randomness so instances do not all refresh together.
3. **Serve stale while refreshing.** Keep a soft expiry and a hard expiry. Between them,
   return the old value and refresh in the background.

For most read-heavy endpoints, serving slightly stale data during a refresh is much
better than a latency spike. Make sure the product owner agrees.

## Negative caching

Caching "not found" results can protect you from repeated lookups of missing rows, but
keep the TTL short. A five-minute negative cache is usually fine; an hour can confuse
users who just created the thing they are looking for.

## Invalidation is a distributed systems problem

If two services write the same entity, deleting the cache key from one service can race
with a read that repopulates it from the other. There is no free lunch here. Options
include:

- Making one service the owner of the entity.
- Publishing change events and invalidating from a single consumer.
- Using short TTLs and accepting brief inconsistency.

Pick the model that matches your consistency needs, and document it. "We just delete
the key" is not a strategy when there are multiple writers.

## Observe the cache

Track hit rate, miss rate, eviction rate, and latency of the backing store. A cache with
a 40% hit rate may still be worth it, but you should know the number. Alert on sudden
drops in hit rate; they often precede database saturation by a few minutes, which is
exactly the window you need.

## A short checklist

- Staleness budget written down.
- TTLs set from that budget, not from habit.
- Versioned keys for changing shapes.
- Stampede protection on hot keys.
- Short negative caching where appropriate.
- A single documented invalidation model.
- Hit-rate and latency dashboards.

Caches are not a correctness layer. They are a performance tool with a consistency
cost. Name the cost, measure it, and keep the escape hatch — the ability to turn the
cache off — working.
