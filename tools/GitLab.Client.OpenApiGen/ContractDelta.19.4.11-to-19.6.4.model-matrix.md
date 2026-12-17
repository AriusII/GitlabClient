# GitLab REST contract delta matrix (bounded to client-exposed models in this workstream)

**Compared sources**

- **Old pinned source**: `v19.4.11-ee` (`doc/api/openapi/openapi_v3.yaml`, tag target
  `192897c38c9beafeab650a9bd6e29fbb9533bb21`, release commit `34705805417d7986509e0392fc30e24d15e74a82`)
- **New pinned source**: commit `73923d277b865e0eb2463c9e362ac9eb819bf2f2` (`doc/api/openapi/openapi_v3.yaml`)

**Semantic delta method**

- Fully dereference request and response schemas before comparison.
- Ignore non-wire noise (`description`, examples, title, external docs, object property order, generated internal
  component/hash naming churn).
- Keep wire-affecting deltas only (requiredness, property set, type/format/nullability, enum, default, array/item,
  allOf/oneOf/anyOf, `additionalProperties`, media type, status-code schema).

**Global operation-level totals (from the semantic comparer)**

| Metric                  | Count |
|-------------------------|------:|
| Old operations          |  1866 |
| New operations          |  1863 |
| Added routes            |    28 |
| Removed routes          |    31 |
| Changed existing routes |   671 |
| Changed request bodies  |    74 |
| Changed response shapes |   631 |

This workstream intentionally scopes implementation to **existing SDK operation contracts** and excludes new-route
implementation.

## Client-exposed model matrix (implemented in this session)

| Area                                     | Route family                                                                  | Schema delta (19.4.11 -> 19.6.4)                                                                                                                              | SDK contract update                                                                                                                                                                                                                           |
|------------------------------------------|-------------------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Boards list response (`APIEntitiesList`) | `GET/POST/PUT/DELETE /projects/:id/boards/.../lists...` and group equivalents | Added `status` object (`APIEntitiesWorkItemsStatus`) containing `id`, `name`, `category`, `color`, `icon_name`, `position`; old shape had no `status` object. | Added `GitLabBoardList.Status : GitLabWorkItemStatus?` and new `GitLabWorkItemStatus` model. Kept `StatusId` as a legacy compatibility alias for older payloads (`status_id`) to preserve backward-friendly deserialization across 19.0-19.6. |

