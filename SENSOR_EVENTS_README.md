# Random Sensor Event Simulation System

## Overview

This system simulates sensor events that are produced and consumed asynchronously built on .NET 8.

## Architecture

### Components

#### 1. **Domain Model** (`SensorEvent`)
- **Purpose**: Represents a sensor event in the domain layer
- **Properties**:
  - `Id`: Unique identifier (Guid)
  - `Gate`: Gate identifier (e.g., "Gate A", "Gate B", etc)
  - `Type`: Event type ("enter" or "leave")
  - `TimestampUtc`: UTC timestamp of the event
  - `NumberOfPeople`: Number of people involved

#### 2. **IEventQueue Abstraction**
- **Purpose**: Defines a thread-safe queue for sensor events
- **Methods**:
  - `WriteAsync()`: Enqueue events asynchronously
  - `ReadAsync()`: Dequeue events asynchronously (blocks until available)
  - `CompleteWriter()`: Signals no more writes will occur

#### 3. **InMemoryEventQueue**
- **Location**: `GateAnalytics.Infrastructure/EventQueue/InMemoryEventQueue.cs`
- **Purpose**: Thread-safe implementation using `System.Threading.Channels`

#### 4. **EventGeneratorHostedService**
- **Location**: `GateAnalytics.Infrastructure/BackgroundServices/EventGeneratorHostedService.cs`
- **Purpose**: Background service that generates random sensor events every 1-5 seconds randomly

#### 5. **EventConsumerHostedService**
- **Location**: `GateAnalytics.Infrastructure/BackgroundServices/EventConsumerHostedService.cs`
- **Purpose**: Background service that consumes events from queue, maps to domain model and persists to database

## Configuration

### Queue Capacity
Queue capcaity can be modified in `InMemoryEventQueue` constructor. Currently is at 100

### Event Generation Rate
Modify constants in `EventGeneratorHostedService`:
```csharp
private const int MinDelayMilliseconds = 2000;  // 2 seconds
private const int MaxDelayMilliseconds = 5000;  // 5 seconds
```

### Gate Configuration
Gates can be configured with the `Gates` array in file `EventGeneratorHostedService`:
```csharp
private static readonly string[] Gates = ["Gate A", "Gate B", "Gate C", "Gate D"];
```

## Dependency Injection

Services are registered in `ServiceCollectionExtensions.AddInfrastructure()`:


## Running the Application

### Running
```bash
dotnet run --project src/GateAnalytics.Api
```

The application will:
1. Start the Event Generator (produces events)
2. Start the Event Consumer (persists events)
3. Begin processing events immediately
4. Continue until manually stopped

### Testing
```bash
dotnet test
```

The application will run four integrations tests using a test database.

## Notes

- The queue is **in-memory only**, events are lost on restart
- Services run **continuously** until the application stops
- All operations are **fully asynchronous** and cancellation safe
