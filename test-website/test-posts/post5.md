# Zero-Downtime Deployments Without Kubernetes

You do not need an orchestrator to deploy without dropping requests. A load balancer,
two application instances, and a disciplined rollout will get you most of the way. This
is the pattern I use for small and mid-sized services, and the details that actually
matter.

## The basic shape

Put a reverse proxy in front of at least two instances. Deploy to the idle instance,
health-check it, shift traffic, then deploy to the other. The proxy must support
graceful connection draining. Nginx, Caddy, and most cloud load balancers do.

The rollout looks like this:

1. Build an immutable artifact and record its version.
2. Start the new version on the idle port with the new configuration.
3. Wait for readiness, not just liveness.
4. Shift traffic gradually: 10%, 50%, 100%.
5. Watch error rate and latency for a few minutes.
6. Keep the old instance running until in-flight requests finish.
7. Repeat for the second instance.

If any step fails, shift traffic back. The old process is still there, which makes the
rollback a routing change rather than a rebuild.

## Readiness is not liveness

A liveness check answers "is the process alive?" A readiness check answers "should this
process receive traffic?" They are different questions.

Your readiness endpoint should verify the things a request needs: database connectivity,
required configuration, and any warm caches that matter. It should not run a heavy
query on every probe. Cache the result for a few seconds and return `503` until the
service is genuinely ready.

```http
GET /health/ready
200 OK  {"status":"ready","version":"2026.12.1"}
503 Service Unavailable  {"status":"starting","checks":{"db":"pending"}}
```

## Drain connections properly

When you tell an instance to stop, it should:

1. Fail readiness immediately so the proxy stops sending new requests.
2. Keep accepting requests already in flight.
3. Wait a grace period longer than your slowest normal request.
4. Exit.

Most frameworks support this with a shutdown signal. The bug I see most often is a
fixed sleep that is shorter than the real tail latency. Measure your p99 and add
margin. If a request can take 30 seconds, a 10-second drain will drop traffic.

## Database migrations must be backward compatible

Zero downtime is mostly a data problem. Follow the expand-and-contract pattern:

- **Expand:** add the new column or table, nullable and unused by old code.
- **Deploy:** ship code that writes both old and new shapes, reads the old shape.
- **Migrate:** backfill existing rows in batches.
- **Switch:** change reads to the new shape.
- **Contract:** remove the old column or table in a later release.

Never combine a destructive schema change with an application deploy. If the old
version is still running during rollout, it must still work.

## Configuration and secrets

Load configuration at startup, validate it, and fail fast if something is missing.
Keep secrets out of the artifact. Version your configuration alongside the code and
make the effective configuration visible in the readiness response or a debug endpoint
that is access-controlled.

## What to measure during a rollout

- Request rate per instance
- Error rate by status code
- p50, p95, and p99 latency
- Readiness probe failures
- Database connection pool saturation

Automate the decision to continue or roll back. A human watching a dashboard at 2 a.m.
is not a control system.

## When you do need more

This pattern assumes a handful of instances and a database you can migrate carefully.
Once you have dozens of services, dynamic scaling, or multi-region requirements, a
scheduler earns its complexity. But many teams adopt Kubernetes to solve deployment
problems that two ports and a proxy would have solved.

Start with the boring version. Make the rollout script explicit, test the rollback, and
write down the drain timing. Boring deployments are a feature, not a lack of ambition.
