# Infrastructure.Auditing

A generic, centralized audit and change-tracking solution for .NET that automatically captures and persists entity-level changes across your application.

## Features

- ✅ **Automatic Change Tracking**: Captures Create, Update, Patch, and Delete operations
- ✅ **Field-Level Diffing**: Tracks previous vs current values for each changed field
- ✅ **Who/When/What Tracking**: Captures actor, timestamp, entity, and operation details
- ✅ **Database Agnostic**: Supports EF Core, MongoDB, and custom storage backends
- ✅ **Pattern Agnostic**: Works with Clean Architecture, DDD, CQRS, or simple CRUD
- ✅ **Zero Entity-Specific Code**: Works automatically with minimal configuration
- ✅ **Sensitive Data Masking**: Automatically masks sensitive fields
- ✅ **Extensible**: Easy to customize and extend for specific needs

## Installation

```bash
dotnet add package Infrastructure.Auditing
```

## Quick Start

### 1. Configure in Program.cs

```csharp
using Infrastructure.Auditing.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Add auditing infrastructure
builder.Services.AddAuditing();

// Add MongoDB audit sink
builder.Services.AddMongoAuditSink(
    connectionString: builder.Configuration["MongoDb:ConnectionString"] ?? "mongodb://localhost:27017",
    databaseName: builder.Configuration["MongoDb:DatabaseName"] ?? "auditdb",
    collectionName: "audit_events");

var app = builder.Build();
app.UseAuditing();
app.Run();
```

### 2. Mark Entities as Auditable

```csharp
using Infrastructure.Auditing.Core;

[Auditable]
public class User
{
    public Guid Id { get; set; }
    public string Email { get; set; }
    
    [Sensitive] // This field will be masked
    public string PasswordHash { get; set; }
    
    [AuditIgnore] // This field won't be tracked
    public string InternalNotes { get; set; }
}
```

### 3. Use Extension Methods

```csharp
using Infrastructure.Auditing.Mongo;

// Create with audit
await _users.InsertOneWithAuditAsync(
    user, _auditEventFactory, _auditPipeline, _configurator);

// Update with audit
await _users.ReplaceOneWithAuditAsync(
    u => u.Id == id, user, 
    _auditEventFactory, _auditPipeline, _configurator);

// Delete with audit
await _users.DeleteOneWithAuditAsync(
    u => u.Id == id,
    _auditEventFactory, _auditPipeline, _configurator);
```

## Documentation

- [Architecture & Flow](ARCHITECTURE_AND_FLOW.md)
- [Clean Setup Guide](CLEAN_SETUP_GUIDE.md)
- [Quick Reference](QUICK_REFERENCE.md)

## License

MIT License

## Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

