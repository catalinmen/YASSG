# TypeScript Utility Types I Reach For Weekly

TypeScript's built-in utility types are small, composable, and easy to forget. These
are the ones that earn their place in everyday application code, with the situations
where each one helps.

## Partial and Required

`Partial<T>` makes every property optional. It is the right type for update payloads
where only changed fields are sent:

```ts
type UserPatch = Partial<Pick<User, "name" | "email" | "timezone">>;

function updateUser(id: string, patch: UserPatch) {
  // ...
}
```

The pitfall is using `Partial` for objects that must have at least one field. It also
permits `{ name: undefined }`, which may overwrite a value depending on your update
logic. For strict patches, consider a union of single-field objects or a schema
validator at the boundary.

`Required<T>` is the inverse, handy when a config object has optional defaults applied
during loading and the rest of the code should see a complete shape.

## Pick and Omit

`Pick<T, K>` selects fields. `Omit<T, K>` removes them. Both are excellent at the edges
of a system:

```ts
type PublicUser = Omit<User, "passwordHash" | "internalNotes">;
type UserSummary = Pick<User, "id" | "name" | "avatarUrl">;
```

A warning: `Omit` on a type with an index signature removes the key from the specific
properties but leaves the index signature intact, so the removed field may still be
assignable. If that matters, prefer explicit `Pick`.

## Record

`Record<K, V>` builds a map with known keys:

```ts
type FeatureFlags = Record<"search" | "billing" | "exports", boolean>;
```

It is also useful for lookup tables where you want exhaustiveness:

```ts
const statusLabel: Record<OrderStatus, string> = {
  pending: "Pending",
  paid: "Paid",
  shipped: "Shipped",
};
```

If you add a new `OrderStatus`, the compiler points at this object. That is exactly the
feedback you want.

## ReturnType and Parameters

These extract types from functions, which is useful when wrapping libraries:

```ts
type ApiResponse = ReturnType<typeof fetchUser>;
type FetchArgs = Parameters<typeof fetchUser>;
```

For React, `ReturnType<typeof useFoo>` is occasionally necessary, but if you find
yourself doing it often, the hook probably needs a named return type.

## Awaited

`Awaited<T>` unwraps promises recursively. It is invaluable when typing generic async
helpers:

```ts
async function cached<T>(key: string, load: () => Promise<T>): Promise<T> {
  // ...
}

type Value = Awaited<ReturnType<typeof cached<string>>>;
```

In application code, prefer `await` and a concrete type. `Awaited` earns its keep in
library and wrapper code.

## NonNullable

`NonNullable<T>` removes `null` and `undefined`. It is the clean way to express "this
value has been checked" without a cast:

```ts
function assertDefined<T>(value: T | null | undefined): asserts value is T {
  if (value == null) throw new Error("Expected value");
}

const user: User | null = await findUser(id);
assertDefined(user);
console.log(user.name); // user is User here
```

That pattern is better than a non-null assertion because it fails loudly instead of
lying to the compiler.

## Readonly and ReadonlyArray

`Readonly<T>` prevents reassignment of properties. `ReadonlyArray<T>` prevents mutation
methods. Use them for function parameters that should not be modified:

```ts
function total(items: ReadonlyArray<LineItem>): number {
  return items.reduce((sum, item) => sum + item.price, 0);
}
```

TypeScript's `readonly` is shallow. Nested objects remain mutable, so do not treat it as
deep immutability.

## A note on restraint

Utility types are not a goal in themselves. A type alias with a clear name is often
better than a clever composition:

```ts
// Hard to read at the call site
type X = Omit<Partial<Pick<User, "a" | "b">>, "c">;

// Easier
type UserDraft = Pick<User, "a" | "b">;
```

Prefer named intermediate types, keep them close to the code that uses them, and let the
compiler do the bookkeeping. The best utility type is the one that makes an error message
shorter and the intent clearer.
