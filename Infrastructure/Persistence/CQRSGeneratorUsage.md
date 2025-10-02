# CQRS Generator Usage Guide

## Overview

The `CreateCQRS.cs` class provides a comprehensive solution for generating complete CQRS (Command Query Responsibility Segregation) folder structures and files for all database tables in your Entity Framework project.

## Features

The generator creates the following structure for each entity:

### Commands
- **Create Command**: With handler and validator
- **Update Command**: With handler and validator (includes ID encryption/decryption)
- **Delete Command**: With handler and validator (includes ID encryption/decryption)

### Queries
- **Entity DTO**: Data transfer object with AutoMapper configuration
- **Get All Query**: Returns list of all entities
- **Get By ID Query**: Returns single entity by encrypted ID
- **Get Paged Query**: Returns paginated list of entities

## Generated Folder Structure

```
GeneratedCQRS/
└── Application_YYYYMMDD_HHMMSS/
    └── [EntityName]s/
        ├── Commands/
        │   ├── Create/
        │   │   ├── Create[EntityName]Command.cs
        │   │   └── Create[EntityName]CommandValidator.cs
        │   ├── Update/
        │   │   ├── Update[EntityName]Command.cs
        │   │   └── Update[EntityName]CommandValidator.cs
        │   └── Delete/
        │       ├── Delete[EntityName]Command.cs
        │       └── Delete[EntityName]CommandValidator.cs
        └── Queries/
            ├── [EntityName]Dto.cs
            ├── Get[EntityName]s/
            │   └── Get[EntityName]sQuery.cs
            ├── Get[EntityName]ById/
            │   └── Get[EntityName]ByIdQuery.cs
            └── Get[EntityName]sPaged/
                └── Get[EntityName]sPagedQuery.cs
```

## Usage

### Method 1: Using ApplicationDbContextInitialiser

1. Uncomment the line in `TrySeedAsync()` method:
   ```csharp
   public async Task TrySeedAsync()
   {
       CreateAllCQRSClasses(); // Uncomment this line
       // ... rest of the seeding code
   }
   ```

2. Run your application startup/migration process.

### Method 2: Direct Usage

```csharp
// In your service or controller
public void GenerateCQRS()
{
    using var scope = _serviceProvider.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<ApplicationDbContextInitialiser>>();
    
    var initializer = new ApplicationDbContextInitialiser(logger, context, null, null);
    initializer.CreateAllCQRSClasses();
}
```

### Method 3: Standalone Usage

```csharp
// Generate CQRS for a specific entity
var entityTypes = context.Model.GetEntityTypes();
var customerEntity = entityTypes.First(e => e.ClrType.Name == "Customer");

CreateCQRS.GenerateAllCQRS(
    customerEntity.ClrType,
    customerEntity.GetProperties(),
    @"C:\MyProject\GeneratedCQRS"
);
```

## Features of Generated Code

### Commands
- **Create Command**: Uses `ResponseDto` return type with success messages
- **Update Command**: Includes encrypted ID handling with `IEncryptionService`
- **Delete Command**: Includes encrypted ID handling with `IEncryptionService`
- **Validators**: FluentValidation with proper validation rules including:
  - Required field validation for non-nullable strings
  - Maximum length validation when specified in entity
  - Encrypted ID validation for update/delete operations

### Queries
- **DTO Classes**: Include AutoMapper configuration with encrypted ID mapping
- **Get All**: Returns `List<EntityDto>`
- **Get By ID**: Uses encrypted ID with `IEncryptionService` decryption
- **Get Paged**: Returns `PaginatedList<EntityDto>` with page number and size parameters

## Dependencies Required

The generated code requires these services to be registered in your DI container:

```csharp
services.AddScoped<IApplicationDbContext, ApplicationDbContext>();
services.AddScoped<IEncryptionService, EncryptionService>();
services.AddAutoMapper(Assembly.GetExecutingAssembly());
services.AddMediatR(Assembly.GetExecutingAssembly());
services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());
```

## Customization

### Excluding Properties
The generator automatically excludes:
- Properties from `BaseEntity` (Id)
- Properties from `BaseAuditableEntity` (Created, CreatedBy, LastModified, LastModifiedBy, JsonRequest, JsonRequestStatus)

### Type Mapping
The generator includes comprehensive type mapping:
- `Int32` → `int`
- `Int64` → `long`
- `String` → `string`
- `Boolean` → `bool`
- `DateTime` → `DateTime`
- `Decimal` → `decimal`
- `Double` → `double`
- `Single` → `float`
- `Byte[]` → `byte[]`

### Nullable Support
The generator properly handles nullable reference types and value types.

## Example Generated Files

### Create Command Example
```csharp
using Application.Common.Interfaces;
using Application.Common.Models;
using Domain.Entities;

namespace Application.Customers.Commands;

public record CreateCustomerCommand : IRequest<ResponseDto>
{
    public string Nin { get; init; }
    public string FirstName { get; init; }
    public string LastName { get; init; }
    // ... other properties
}

internal class CreateCustomerCommandHandler : IRequestHandler<CreateCustomerCommand, ResponseDto>
{
    private readonly IApplicationDbContext _context;

    public CreateCustomerCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ResponseDto> Handle(CreateCustomerCommand request, CancellationToken cancellationToken)
    {
        var customer = new Customer
        {
            Nin = request.Nin,
            FirstName = request.FirstName,
            LastName = request.LastName,
            // ... other properties
        };

        _context.Customers.Add(customer);
        await _context.SaveChangesAsync(cancellationToken);

        return new ResponseDto
        {
            DisplayMessage = "Record has been added successfully"
        };
    }
}
```

### Query Example
```csharp
using Application.Common.Interfaces;

namespace Application.Customers.Queries;

public record GetCustomersQuery : IRequest<List<CustomerDto>>;

internal class GetCustomersQueryHandler : IRequestHandler<GetCustomersQuery, List<CustomerDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IMapper _mapper;

    public GetCustomersQueryHandler(IApplicationDbContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<List<CustomerDto>> Handle(GetCustomersQuery request, CancellationToken cancellationToken)
    {
        return await _context.Customers.ProjectTo<CustomerDto>(_mapper.ConfigurationProvider).ToListAsync(cancellationToken);
    }
}
```

## Integration with Existing Project

After generating the CQRS files:

1. **Copy the generated files** to your Application project under the appropriate entity folders
2. **Update your controllers** to use the new commands and queries
3. **Register the handlers** (if using manual registration instead of assembly scanning)
4. **Update your API endpoints** to match the new command/query structure

## Notes

- The generator creates files in a timestamped folder to avoid overwriting existing files
- All generated code follows the existing project conventions and patterns
- The generator logs its progress for debugging purposes
- Generated files are ready to use with minimal modifications required