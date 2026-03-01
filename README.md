# Gate Analytics API

This project implements a .NET 8 Web API that simulates gate sensor events and exposes an endpoint for retrieving analytics data

## Quick Start

### Pre-requisities
  -  .NET 8 SDK

### Running the application

```bash
dotnet restore
dotnet run --project src/GateAnalytics.Api
```

### Making Requests

Once the API is running, open Swagger at at:
```bash
https://localhost:5292/swagger
```
Or call the endpoint directly via curl

Request examples can be found [here](ANALYTICS_API.md#example-requests)


### Running tests
```bash
dotnet test
```

### Additional Documentation

More detailed documentation is available in the other markdowns: 

  - [SENSOR_EVENTS_README](SENSOR_EVENTS_README.md)
  - [ANALYTICS_API](ANALYTICS_API.md)
