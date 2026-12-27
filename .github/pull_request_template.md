## Summary

<!-- What does this PR change, and why? -->

## Behavior to note

<!-- Edge cases, defaults, breaking changes. Delete if there are none. -->

## Testing

<!-- How was this tested? -->

## Checklist

- [ ] `dotnet test` passes with no build warnings
- [ ] New behavior has tests, including failure cases
- [ ] Public members have XML docs with an example and the exceptions thrown
- [ ] Get / read / parse methods that can fail have a `Try` version (set / delete methods don't)
- [ ] New exceptions are in `src/Http.Extensions.Common/Exceptions` and listed in its `PublicAPI.Unshipped.txt`
- [ ] README is updated for public API changes
