# Pattern: Containers that own their internal tree (InsertChild + obsolete Append)

Status: DRAFT
Verified on: not yet tested in-game as a pattern (StackPanel and Row already use it in the repo; 2026-10-12)

## Use when
A custom container wraps its children in internal elements (a list, a sliding panel), so callers must not
`Append` directly to the outer element.

## Don't use when
- The element is a plain leaf or has no internal structure.

## Code
```csharp
public void InsertChild(UIElement element) => _inner.Append(element);

[Obsolete("Use InsertChild instead of Append on <PLACEHOLDER>.", true)]
public new void Append(UIElement element)
{
    throw new InvalidOperationException("Do not use Append() on a <PLACEHOLDER>. Use InsertChild() instead.");
}

// Inside the class, add internal children with base.Append(...)
```

## Why it works / undocumented details
- `[Obsolete(..., true)]` turns the call into a compile error for callers using the concrete type.
- `new` only hides the method. Code holding the element as a plain `UIElement` still reaches
  `UIElement.Append` and bypasses this. Keep fields typed as the concrete class.

## Common mistakes (compile but fail in-game)
- Calling `Append` (instead of `base.Append`) inside the class: it throws at runtime.
- Storing the container in a `UIElement`/`UIPanel` field and appending through that field.

## Real examples in this repo
- Content/UIComponents/OrganizationalComponents/StackPanel.cs, Row.cs
- Content/UIComponents/OrganizationalComponents/ResizeableSlidePanel.cs (DRAFT)
