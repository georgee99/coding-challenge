# Analytics Endpoint Documentation

## GET /analytics

Retrieves aggregated sensor event data grouped by gate and type.

### Query Parameters

All parameters are optional and can be combined:

| Parameter | Type | Description | Example |
|-----------|------|-------------|---------|
| `gate` | string | Filter by gate name | `Gate A` |
| `type` | string | Filter by event type (enter/leave, case-insensitive) | `enter` |
| `startTime` | DateTimeOffset | Filter events at or after this time (UTC) | `2026-02-28T10:00:00Z` |
| `endTime` | DateTimeOffset | Filter events at or before this time (UTC) | `2026-02-28T20:00:00Z` |

### Response Format

```json
[
  {
    "gate": "Gate A",
    "type": "enter",
    "numberOfPeople": 100
  },
  {
    "gate": "Gate A",
    "type": "leave",
    "numberOfPeople": 85
  }
]
```

### Example Requests

#### Get all analytics data
```bash
curl -X GET "http://localhost:5292/analytics"
```

#### Filter by gate
```bash
curl -X GET "http://localhost:5292/analytics?gate=Gate%20A"
```

#### Filter by type
```bash
curl -X GET "http://localhost:5292/analytics?type=enter"
```

#### Filter by time range
```bash
curl -X GET "http://localhost:5292/analytics?startTime=2026-02-28T00:00:00Z&endTime=2026-02-28T23:59:59Z"
```

#### Combine all filters
```bash
curl -X GET "http://localhost:5292/analytics?gate=Gate%20A&type=enter&startTime=2026-02-28T00:00:00Z&endTime=2026-02-28T23:59:59Z"
```

### Validation Rules

- If Gate is provided, it must be either `"Gate A"`, `"Gate B"`, `"Gate C`, or `"Gate D"`, otherwise returns **400 Bad Request**
- If `type` is provided, it must be either `"enter"` or `"leave"` (case-insensitive), otherwise returns **400 Bad Request**
- If both `startTime` and `endTime` are provided, `startTime` must not be greater than `endTime`, otherwise returns **400 Bad Request**

## Implementation Details

### Architecture

```
1. Controller
2. IAnalyticsService
3. AnalyticsService 
4. GateAnalyticsDbContext + EF Core (ORM)
```
