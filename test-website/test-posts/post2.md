# A Practical Guide to Structured Logging in .NET

Most teams do not have a logging problem. They have a finding-things-in-logs problem.
Structured logging fixes that by treating each log entry as data instead of a sentence.
Here is the setup I reach for in .NET services, and the habits that make it useful.

## Start with message templates, not interpolation

The single most common mistake is string interpolation:

```csharp
logger.LogInformation($"Order {orderId} shipped to {country}");
```

This compiles the values into one string. Your log platform cannot group by `country`
or filter by `orderId` without regex. Use templates instead:

```csharp
logger.LogInformation("Order {OrderId} shipped to {Country}", orderId, country);
```

The placeholders become structured properties. The rendered message still looks the
same, but now it is queryable.

## Configure JSON output once

In `Program.cs`, clear the default providers and add a JSON console formatter:

```csharp
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
    options.UseUtcTimestamp = true;
});
```

For production, most teams ship to a collector rather than stdout. The same structured
properties flow through OpenTelemetry or Serilog sinks unchanged. The point is to make
the format a deployment concern, not something each call site decides.

## Use scopes for request context

Scopes attach properties to every log written inside a block:

```csharp
using (logger.BeginScope(new Dictionary<string, object>
{
    ["TraceId"] = Activity.Current?.TraceId.ToString() ?? "none",
    ["TenantId"] = tenantId,
    ["UserId"] = userId
}))
{
    logger.LogInformation("Processing invoice {InvoiceId}", invoiceId);
}
```

Now every entry in that request carries tenant and user information. When a customer
reports a problem, you can filter to their tenant and see the whole story instead of
guessing from a request ID.

In ASP.NET Core, consider middleware that opens a scope after authentication, once the
user and tenant are known. Keep the scope small and avoid putting sensitive values in it.

## Log events, not narration

A useful test: can someone count occurrences of this event without parsing prose?
Prefer:

```csharp
logger.LogWarning("Payment retry exhausted after {Attempts} attempts for {PaymentId}",
    attempts, paymentId);
```

Over:

```csharp
logger.LogWarning("We tried the payment a bunch of times and gave up");
```

The first gives you a metric for free. The second gives you a support ticket.

## Choose levels deliberately

- `Trace` — extremely detailed, usually off in production.
- `Debug` — developer diagnostics, off by default.
- `Information` — business events worth keeping: order placed, job completed.
- `Warning` — something recovered or degraded, but the request succeeded.
- `Error` — the request failed and someone may need to act.
- `Critical` — the service cannot do its job.

Most production systems should log far fewer `Information` entries than they do. If
every request emits ten lines, the one line that matters is buried.

## Never log secrets or personal data

This is worth a lint rule. Passwords, tokens, full card numbers, and raw request bodies
do not belong in logs. If you need to correlate, log a hash or a last-four fragment.
Make redaction a shared helper so no one has to remember the rules at 2 a.m.

## Add correlation at the edge

Accept an inbound `traceparent` or request ID, generate one if absent, and return it in
the response headers. Put it in the log scope. When support gives you that ID, you
should be one query away from the relevant entries.

## A short checklist

1. Message templates everywhere.
2. JSON output configured centrally.
3. Request scope with trace, tenant, and user.
4. Event-style messages with meaningful properties.
5. A level policy the team agrees on.
6. Redaction helpers and a review step for new log lines.
7. Retention and indexing that match your query habits.

Structured logging is not about volume. It is about making each line answer a question
you will actually ask later. Set it up once, review it occasionally, and your future
on-call self will be grateful.
