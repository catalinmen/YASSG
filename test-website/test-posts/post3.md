# Postgres Indexing: The Three Queries You Should Explain

Indexes are cheap to add and expensive to get wrong. The fastest way to build intuition
is to run `EXPLAIN (ANALYZE, BUFFERS)` on the queries your application actually sends.
Here are three query shapes worth understanding, and what the plans tell you.

## Query one: the filtered list

```sql
SELECT id, title, created_at
FROM posts
WHERE author_id = 42
ORDER BY created_at DESC
LIMIT 20;
```

With only a primary key, Postgres may scan the table and sort. Add a composite index:

```sql
CREATE INDEX idx_posts_author_created
ON posts (author_id, created_at DESC);
```

The column order matters. Equality predicates come first, then the range or sort column.
Now the planner can walk the index directly and stop after 20 rows. Look for
`Index Scan` with no separate `Sort` node, and a low `rows removed by filter`.

A common mistake is indexing `(created_at, author_id)`. That index can still help, but
it cannot efficiently serve "all posts by author 42 ordered by date" without reading
every author's rows.

## Query two: the covering index

```sql
SELECT title, created_at
FROM posts
WHERE author_id = 42;
```

If this query is hot, include the selected columns:

```sql
CREATE INDEX idx_posts_author_include
ON posts (author_id) INCLUDE (title, created_at);
```

An `Index Only Scan` means the heap was not visited. Watch the `Heap Fetches` number:
if it is high, vacuum may be behind. Covering indexes trade write cost and disk space
for read speed, so reserve them for genuinely hot paths.

## Query three: the expensive join

```sql
SELECT o.id, o.total, c.name
FROM orders o
JOIN customers c ON c.id = o.customer_id
WHERE o.status = 'pending'
  AND o.created_at > now() - interval '7 days';
```

The plan might choose a nested loop with a sequential scan on `orders`. A partial index
can match the predicate exactly:

```sql
CREATE INDEX idx_orders_pending_recent
ON orders (created_at)
WHERE status = 'pending';
```

Partial indexes are smaller and cheaper to maintain, but they only help when the query
predicate matches the index predicate closely. Document why the index exists, because
the next developer will not infer it from the name alone.

## Reading the plan without panic

- Check estimated versus actual rows. A large mismatch usually means stale statistics;
  run `ANALYZE`.
- `Buffers: shared hit` versus `read` tells you how much came from cache.
- A `Seq Scan` on a small table is fine. Do not index a 200-row lookup table to feel
  productive.
- `Sort Method: external merge Disk` is a signal to raise `work_mem` for that query or
  reduce the row count earlier.

## Index hygiene

Every index adds cost to inserts, updates, and deletes. Review them periodically:

```sql
SELECT relname, indexrelname, idx_scan
FROM pg_stat_user_indexes
ORDER BY idx_scan ASC;
```

Indexes with zero scans over a full statistics period are candidates for removal, after
you check that they are not there for a rare but important query. Unused indexes are
not free; they are a tax on every write.

## A workflow that works

1. Capture the real query and its parameters.
2. Run `EXPLAIN (ANALYZE, BUFFERS)` before changing anything.
3. Add one index, then re-run the same statement.
4. Compare rows, buffers, and timing, not just the total cost number.
5. Commit the migration with a comment explaining the query it supports.

Indexing is empirical. The planner is telling you what it knows; the skill is learning
to listen. Once you have read a hundred plans, the shape of a slow query becomes
recognizable before you even run it.
