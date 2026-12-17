# Native RecNet investigation · 0.7.2

## Confirmed boundary

The latest developer run loaded 0.7.1, contacted http://ns.rec.test:8080 and accepted an HTTP API origin on 8080. Three patch-created IL2CPP URI round trips succeeded and the original discovery callback was present, forwarded and returned. The earlier NullReferenceException and KeyNotFoundException were absent from this run. They are excluded from the current failure chain.

RecNet then reported Invalid URI scheme while constructing POST API api/gamesight/event, GET API api/gameconfigs/v1/all, GET API api/config/v1/amplitude and POST DataCollection data/event. Failed to construct Web request and notebook followed. No HTTP status for these failed constructions has been established. A response change at the API endpoint cannot affect construction that precedes transmission.

## What the declarations establish

The genuine report places GPGHDDABLEF and both constructors in RecNet.Runtime. All three accept a URI, method and typed completion action. GPGHDDABLEF returns CDMLNBEJKKH. These declarations do not establish which constructor calls which, the URI supplied, the value of the callback target, or the protocol policy. The unrelated Tool delegate and the string helper are not interception targets. No asynchronous state machine or global URI constructor was patched.

The 0.7.1 check builds absolute addresses using the patch's own map. The game's service lookup may produce a different object or use a different initialization path. A returned callback only bounds its synchronous work. The patch passes the original valid response once in the existing delegate context. No thread switch, native URI retention or callback substitution was added to the constructors. The trace reads URI fields synchronously. A later continuation and native object lifetime still require in-game observation.

## Reproduced defects and scope

The previous parser accepted a trailing slash in a service origin. Its managed checks saw a root path while the original JSON still contained the slash. The backend contract forbids a trailing slash. The new parser rejects that shape and empty port suffixes before handing a malformed success to the game. Release 0.10.9 emitted neither in the checked fixtures. This finding does not explain the reported failure. A custom DataCollection alias could also evade the old first-label filter. The validated collector host is now covered when telemetry is disabled.

The 0.10.9 reference and local profiles passed managed checks. The upstream HTTPS dictionary makes an HTTPS-only native policy plausible. No supplied native run establishes such a requirement. The earlier HTTPS refusal happened at TCP connection time. An unexpected_message TLS alert is a separate failure and does not identify a destination port by itself. No plaintext fallback, URI scheme substitution or fabricated services were introduced.

## Outstanding decision

Use NATIVE-TESTING.md to compare both transports. A relative or malformed original, a disagreement between parsers, a mismatched directory origin and a correct URI rejected by a constructor require different fixes. No genuine 0.7.2 execution or constructor argument capture was available. Invalid URI scheme and notebook remain unresolved.
