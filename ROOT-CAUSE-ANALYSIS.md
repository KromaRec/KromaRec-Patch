# RecNet startup · 0.5.9 experimental

## What the log establishes

The supplied 0.5.8 run loaded the plugin, accepted API http port 8080 in the patch and completed three independent Il2CppSystem.Uri constructions. It does not establish that the game's service dictionary initialized. The first null frame was NOEJICCJIPP.KJMINOEBABI, followed by NDFLHBFOIGB.CEKNNIFPOPG and CHNLCOIEBMH+MALENFONBBN.Invoke.

For POST api/gamesight/event and both GETs (api/gameconfigs/v1/all and api/config/v1/amplitude), the earliest scheme frame is CDMLNBEJKKH..ctor, then FACHPIFDBPF..ctor, CDMLNBEJKKH.GPGHDDABLEF and NDFLHBFOIGB+CNKMFIAEBDB.MoveNext. There are three such stacks, zero relative-resolution markers and zero BestHTTP startup submissions in the supplied log. The later key failure is in MoveNext, after notebook. The key is unknown. A logging frame is not an additional constructor failure.

## Why the changes missed this path

- 0.5.6 added relative resolution at BestHTTP and independent URI probes. The probes succeeded, while the failing requests did not reach that resolver.
- 0.5.7 added frame capture and support for a pinned HTTPS service directory. Frame capture ran. The logged service remained HTTP.
- 0.5.8 allowed a complete HTTPS map with blank MatchUrl and refused session downgrades. The actual accepted directory was still HTTP. This was not a test of the secure path.

## Independent hypotheses

| Hypothesis | Finding and next discriminating evidence |
|---|---|
| HTTPS required | Plausible. Discovery and Uri parsing do not exercise RecNet policy. Compare the same hosts on port 8080 using real HTTPS. A certificate failure cannot answer this question. |
| Directory representation | The live 0.10.8 maps matched the expected keys and authorities under both schemes. No missing API label or malformed service origin reproduced. A dependency on the three omitted reporting labels remains unproven. |
| Incomplete initialization | The preceding null exception could leave state unset. Neither the object nor a data dependency is identified. Compare its occurrence on a successful run. |
| Different actual arguments | No native argument values or selected overload are in the log. The independent probe composed its own values. The generated wrapper report cannot reveal runtime data or the constructor body. |
| Corrections too late | Supported by frame order and missing BestHTTP markers. A send hook cannot repair a request that never exists. Retained it for discovery, tickets and actual submitted requests. |

The fault boundary is localized. The precise rejected value and rule remain unknown. No forced URI substitution, invented dictionary entries or scheme-policy bypass is justified. See NATIVE-TESTING.md for acceptance criteria.
