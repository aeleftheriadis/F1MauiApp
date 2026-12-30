# Data model: Runtime observation only

| Observation | Evidence | Constraint |
| --- | --- | --- |
| Follow load | Race/session identity, page generation, pending and completion kind | One late success or one fault per overlap. Fault must record entry into the page catch. |
| Atlas detail load | Circuit identity, newer generation, pending and settled state | Remains pending during the Follow continuation and settles only after its own release. |
| UI snapshot | Mode, circuit selection, status, busy state, outline and artwork credit | Compare the pending snapshot before and after the late completion. No Follow identity or status can take over. |
| Redraw observation | Explicit invalidate request from the Follow completion, tagged to its generation | Unrelated paint callbacks do not count as a stale redraw. |

Transition: **Follow pending → Atlas pending → stale Follow continuation observed → Atlas settled**.
The observations are stored as test evidence, not in product storage. No new public contract or schema.
