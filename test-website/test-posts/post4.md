# Shipping a Static Site Generator with a Tiny Plugin Pipeline

Static site generators tend to start simple and end up as frameworks. For YASSG, a
small C# generator I maintain, the goal was the opposite: keep the core boring and let
a narrow plugin pipeline handle the variations. Here is how it fits together.

## The core loop

The generator does four things:

1. Walk the input folder into a tree of files and folders.
2. Parse each markdown file into a document with metadata and body.
3. Render the body to HTML.
4. Apply templates and write the output tree.

That is it. No routing layer, no content graph, no incremental build cache in version
one. The tree from step one is just a `Node` hierarchy:

```csharp
public class Node
{
    public NodeTypeEnum NodeType { get; set; }
    public required string Name { get; set; }
    public string[] FullPathArray { get; set; } = [];
    public string[] RelativePathArray { get; set; } = [];
}
```

Folders and files share the same base type, which makes traversal uniform. A renderer
can ask for children, filter by extension, and build URLs from the relative path array
without special cases.

## Where plugins belong

The temptation is to let plugins do anything. That produces a system where behavior
depends on load order and nobody can explain the output. Instead, define a few explicit
extension points:

- **Transformers** run on a document after parsing and before rendering. They can add
  metadata, rewrite links, or compute reading time.
- **Renderers** convert a document body to HTML. Markdown is the default; others can be
  registered by extension.
- **Template helpers** expose small functions to the template engine, such as date
  formatting or asset hashing.
- **Output hooks** run after a file is written, for example to generate a sitemap.

Each extension point has a typed input and a typed output. Plugins cannot reach into
the generator's internals, and they cannot reorder each other silently.

## Keep the pipeline explicit

A transformer is just a function:

```csharp
public interface IDocumentTransformer
{
    string Name { get; }
    Document Transform(Document document);
}
```

The generator runs them in registration order and logs each name. If two transformers
disagree, the log tells you which one ran second. That single log line has saved me
more debugging time than any abstraction.

## Templates should be dumb

I use a minimal template syntax: variable substitution, a conditional, and a loop.
Anything more complex belongs in a transformer that precomputes the data. Templates
that call arbitrary code become programs, and programs need tests, versioning, and
error handling. A site generator should not sneak a second language into your content
folder.

## Metadata without a schema

Front matter is parsed as key-value pairs and exposed to templates. I deliberately do
not validate it in the core. Instead, a transformer can assert the fields a given site
needs and fail with a clear message. Different sites have different requirements, and
a rigid schema in the core would force everyone into the same shape.

## Build output and determinism

Two rules keep builds trustworthy:

- Output paths are derived solely from input paths and configuration.
- The same input always produces byte-identical output.

The second rule makes diffs meaningful and caching possible later. It also catches
accidental timestamps and random ordering in generated files. When I added it, three
latent bugs surfaced immediately.

## What I would add next

- A content index that transformers can query, for related posts and tag pages.
- Opt-in incremental builds keyed by input hash.
- A link checker that runs as an output hook.

None of these require changing the core loop. That is the test of a good extension
model: new features should mostly be new plugins, not new conditionals in the center.

## Takeaway

A small generator is not one with few features. It is one where each feature has a
clear place to live. Define a handful of typed extension points, run them in a visible
order, and resist the urge to make the core clever. Your future self will thank you
when the site still builds in under a second.
