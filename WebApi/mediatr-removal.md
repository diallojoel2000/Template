# Specification: Remove MediatR and Replace with an In-House Request Dispatcher

## 1. Goal

MediatR is now a commercial package. Remove every dependency on the `MediatR` NuGet package from the solution and replace it with a small in-house implementation that:

1. Keeps the existing CQRS programming model (`IRequest<T>`, `IRequestHandler<,>`, `ISender`) so that the ~17 existing commands/queries/handlers, controllers and tests change as little as possible.
2. Keeps the **exact** pipeline that is configured today in `Application/DependencyInjection.cs`, with the same behaviours in the same order.
3. Adds no new third-party dependency.

## 2. Current State (verified)

### 2.1 Package references
| File | Reference |
|---|---|
| `Domain/Domain.csproj` | `<PackageReference Include="MediatR" Version="[12.4.1]" />` (only package in Domain; no Domain `.cs` file uses it). `Application` and everything downstream get MediatR transitively through this reference. |
| `renovate.json` | `"MediatR"` is listed in `ignoreDeps`. |

### 2.2 Registration (`Application/DependencyInjection.cs`)
```csharp
services.AddMediatR(cfg => {
    cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingBehaviour<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(UnhandledExceptionBehaviour<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehaviour<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehaviour<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(PerformanceBehaviour<,>));
});
```
Pipeline execution order (first registered = outermost):

```
Logging -> UnhandledException -> Authorization -> Validation -> Performance -> Handler
```

### 2.3 MediatR API surface actually used
| Type | Used in |
|---|---|
| `IRequest<TResponse>` | 16 request records under `Application/**` (Authentication, Roles, SampleEntities, Users) and `Application.FunctionalTests/Setup/Testing.cs` |
| `IRequestHandler<TRequest,TResponse>` | the matching handlers (some `public`, most `internal`) |
| `IPipelineBehavior<TRequest,TResponse>` + `RequestHandlerDelegate<TResponse>` | the 5 classes in `Application/Common/Behaviours/` |
| `ISender` (`Send`) | `WebApi/Controllers/ApiControllerBase.cs` (resolved via `HttpContext.RequestServices`), and `Application.FunctionalTests/Setup/Testing.cs` |
| `IBaseRequest` | `Application.FunctionalTests/Setup/Testing.cs` (`SendAsync(IBaseRequest)`) |
| `global using MediatR;` | `Application/GlobalUsings.cs` (this is why handlers and the code generators emit no `using MediatR;`) |
| `using MediatR;` | `WebApi/Controllers/ApiControllerBase.cs`, `Application.FunctionalTests/Setup/Testing.cs` |
| `services.AddMediatR(...)` | `Application/DependencyInjection.cs` and the sample in `Infrastructure/Persistence/CQRSGeneratorUsage.md` |

Not used anywhere: `INotification`, `IPublisher`/`IMediator.Publish`, `IStreamRequest`, `IRequestPreProcessor`/`IRequestPostProcessor`, `IRequestExceptionHandler`, non-generic `IRequest` / `Unit`, custom notification publishers.

## 3. Chosen Approach

Implement a minimal in-house mediator inside the `Application` project that reproduces the used MediatR contracts with the **same type names and method signatures**. Because the names stay identical, handlers, requests, behaviours and controllers need only a namespace change (handled by a single global using).

Alternatives considered (not chosen):
- Third-party replacement (e.g. `Mediator` source generator, `Wolverine`): adds a new dependency, changes handler signatures (`ValueTask`, different behaviour contracts) and touches every handler/behaviour. Higher risk and churn for a template.
- Remove the mediator entirely and inject handlers into controllers: loses the single pipeline unless decorators are hand-built, and requires rewriting all controllers and tests.

## 4. Required Changes

### 4.1 New abstractions (Application project)
Create folder `Application/Common/Messaging/` with namespace `Application.Common.Messaging`.

| File | Content |
|---|---|
| `IBaseRequest.cs` | `public interface IBaseRequest { }` |
| `IRequest.cs` | `public interface IRequest<out TResponse> : IBaseRequest { }` |
| `IRequestHandler.cs` | `public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse> { Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken); }` |
| `IPipelineBehavior.cs` | `public delegate Task<TResponse> RequestHandlerDelegate<TResponse>();` and `public interface IPipelineBehavior<in TRequest, TResponse> where TRequest : notnull { Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken); }` (signature must match the current behaviours exactly, including `notnull` constraint, so the behaviour bodies are untouched) |
| `ISender.cs` | `Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default);` and `Task<object?> Send(object request, CancellationToken cancellationToken = default);` (the second overload is for `IBaseRequest`-typed callers such as `Testing.SendAsync(IBaseRequest)`) |
| `Sender.cs` | Implementation described in 4.2 |

Do not add a non-generic `IRequest`/`Unit`, notifications or streaming (see section 6).

### 4.2 `Sender` implementation requirements
- `internal sealed class Sender : ISender`, constructed with `IServiceProvider` (the scoped provider of the current request).
- `Send<TResponse>(IRequest<TResponse> request, ct)`:
  1. Throw `ArgumentNullException` if `request` is null.
  2. Look up (via a static `ConcurrentDictionary<Type, RequestHandlerWrapper>` keyed by `request.GetType()`) a cached wrapper created once per request type with `Activator.CreateInstance(typeof(RequestHandlerWrapperImpl<,>).MakeGenericType(requestType, typeof(TResponse)))`.
  3. Call `wrapper.Handle(request, serviceProvider, ct)`.
- `RequestHandlerWrapperImpl<TRequest, TResponse> where TRequest : IRequest<TResponse>`:
  1. `serviceProvider.GetRequiredService<IRequestHandler<TRequest, TResponse>>()`. If missing, let `GetRequiredService` throw `InvalidOperationException` (same observable behaviour as MediatR).
  2. `serviceProvider.GetServices<IPipelineBehavior<TRequest, TResponse>>()` -> materialise to array.
  3. Build the chain by folding the behaviours **in reverse registration order** so that the first registered behaviour is the outermost:
     ```csharp
     RequestHandlerDelegate<TResponse> pipeline = () => handler.Handle(request, ct);
     foreach (var behavior in behaviors.Reverse())
     {
         var next = pipeline;
         pipeline = () => behavior.Handle(request, next, ct);
     }
     return pipeline();
     ```
  4. Do not catch exceptions; they must propagate unchanged to `ApiExceptionFilterAttribute`.
- The `Send(object request, ct)` overload resolves the `IRequest<TResponse>` interface from `request.GetType()` via reflection, invokes the generic path through a cached wrapper, and returns the result boxed. Throw `ArgumentException` if the object does not implement `IRequest<>`.
- No static mutable state other than the wrapper cache. The class must be thread-safe.

### 4.3 Service registration (`Application/DependencyInjection.cs`)
Replace the `services.AddMediatR(...)` block with an in-house extension, so that `AddApplicationServices()` keeps its public signature and `Program.cs` is not touched.

Required behaviour:
1. `services.AddScoped<ISender, Sender>();`
2. Scan `Assembly.GetExecutingAssembly()` with `GetTypes()` (**not** `GetExportedTypes()`, because most handlers are `internal`). For each concrete, non-abstract, non-generic class, register every implemented closed `IRequestHandler<,>` interface as `Transient` (`services.AddTransient(interfaceType, implementationType)`). Do not use `TryAdd` silently to hide duplicates; if two handlers exist for the same request type, throw an `InvalidOperationException` at startup naming both types.
3. Register the behaviours as open generics, in this exact order (DI returns `IEnumerable<T>` in registration order, and `Sender` treats the first as outermost):
   ```csharp
   services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehaviour<,>));
   services.AddTransient(typeof(IPipelineBehavior<,>), typeof(UnhandledExceptionBehaviour<,>));
   services.AddTransient(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehaviour<,>));
   services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehaviour<,>));
   services.AddTransient(typeof(IPipelineBehavior<,>), typeof(PerformanceBehaviour<,>));
   ```
   Use `AddTransient` (not `TryAddEnumerable`, which would dedupe open generics incorrectly) so lifetime matches MediatR's default (`PerformanceBehaviour` holds a per-instance `Stopwatch` and must not be a singleton).
4. Keep the existing Mapster and `AddValidatorsFromAssembly` registrations unchanged. `ValidationBehaviour` depends on `IEnumerable<IValidator<TRequest>>`, so validators must still be registered.

Preserve the pipeline requirement: the resulting execution order must remain
`Logging -> UnhandledException -> Authorization -> Validation -> Performance -> Handler`.

### 4.4 Behaviours (`Application/Common/Behaviours/*.cs`)
No logic changes. They already implement `IPipelineBehavior<TRequest,TResponse>` and use `RequestHandlerDelegate<TResponse>`, which will now bind to the new types via the global using (4.6).

Cleanup: remove the commented line `//using MediatR.Pipeline;` and the commented `LoggingBehaviour<TRequest>` class declaration in `LoggingBehaviour.cs`.

### 4.5 Handlers and requests
No code changes in any `Application/**` command/query/handler file; the global using (4.6) resolves `IRequest<>` and `IRequestHandler<,>`. Note that handlers declared `internal` must remain resolvable (hence `GetTypes()` in 4.3).

### 4.6 Global usings
`Application/GlobalUsings.cs`: replace `global using MediatR;` with `global using Application.Common.Messaging;`.

### 4.7 WebApi
`WebApi/Controllers/ApiControllerBase.cs`: replace `using MediatR;` with `using Application.Common.Messaging;`. Keep the `Mediator` property name and the `GetRequiredService<ISender>()` lookup so none of the controllers (`AuthenticationController`, `RolesController`, `SampleDatasController`, `UsersController`) change.

### 4.8 Functional tests
`Application.FunctionalTests/Setup/Testing.cs`:
- Replace `using MediatR;` with `using Application.Common.Messaging;`.
- `SendAsync<TResponse>(IRequest<TResponse>)` stays as is.
- `SendAsync(IBaseRequest)` must call the `ISender.Send(object, ct)` overload and discard the result. (MediatR's `Send(object)` overload is what the current code relies on.)

### 4.9 Packages and tooling
- `Domain/Domain.csproj`: delete the `MediatR` `PackageReference`; remove the now-empty `<ItemGroup>`.
- Confirm no other `.csproj` or `Directory.Packages.props` references MediatR (current grep: none).
- `renovate.json`: remove `"MediatR"` from `ignoreDeps` (keep `"FluentAssertions"`).
- Delete stale `obj/` restore artefacts by running `dotnet restore` after the change; do not hand-edit `project.assets.json`.

### 4.10 Code generators and docs
- `Infrastructure/Persistence/CreateCQRS.cs` and `CreateCRUD.cs` emit `IRequest<...>` / `IRequestHandler<,>` without a `using MediatR;`, relying on the Application global using. Since the type names are unchanged, **no change is required** in the generators. Verify by generating one entity and building.
- `Infrastructure/Persistence/CQRSGeneratorUsage.md`: in the "Dependencies Required" snippet, replace `services.AddMediatR(Assembly.GetExecutingAssembly());` with `services.AddApplicationServices();` (this also corrects the stale `AddAutoMapper` line; Mapster is used).
- `SDS.md`: no MediatR mentions today; add one short paragraph describing the in-house `ISender` and the pipeline order if the document describes architecture.

### 4.11 New tests
Add to `Application.UnitTest` (xUnit + Moq + FluentAssertions already referenced) under `Common/Messaging/`:
1. `Send` invokes the handler and returns its response.
2. Behaviours run in registration order (record call order in a shared list; expect outer-first on entry and reverse on exit).
3. A behaviour that does not call `next()` short-circuits the handler.
4. Exceptions thrown by the handler propagate unchanged.
5. Missing handler -> `InvalidOperationException`.
6. `Send(object)` works for an `IBaseRequest`-typed variable and rejects objects that are not requests.
7. DI test: build a `ServiceCollection` with `AddApplicationServices()` plus stub `IUser`, `IIdentityService`, `IEncryptionService`, `ILogger<>`; assert that `IEnumerable<IPipelineBehavior<LoginCommand, ResponseDto<TokenVm>>>` resolves exactly 5 items in the order from 4.3, and that every `IRequestHandler<,>` implementation in the Application assembly (including `internal` ones) resolves.
8. Validation behaviour: a request with a failing validator results in `Application.Common.Exceptions.ValidationException` through `ISender.Send`.
9. Authorization behaviour: a request decorated with `[Authorize]` and an unauthenticated `IUser` results in `UnauthorizedAccessException`.

## 5. Acceptance Criteria

1. `dotnet build` of the solution succeeds with zero references to the `MediatR` package or namespace (`grep -ri mediatr` over `*.cs`, `*.csproj`, `*.json`, `*.md` returns nothing except this specification file).
2. `dotnet list package --include-transitive` shows no `MediatR*` package.
3. `Application/DependencyInjection.cs` registers the five behaviours in the order given in 4.3 and the resulting pipeline order is verified by the unit test in 4.11 (item 2/7).
4. All existing unit tests and functional tests (`Application.UnitTest`, `Application.FunctionalTests`) pass without behavioural modification, other than the `using` changes in 4.8.
5. HTTP behaviour is unchanged: validation errors still map via `ApiExceptionFilterAttribute`, unauthorised/forbidden requests still throw `UnauthorizedAccessException` / `ForbiddenAccessException`, and requests slower than 500 ms still log the "Long Running Request" warning.
6. No controller, request record or handler file changes other than `ApiControllerBase.cs`.

## 6. Features Lost or Changed

Nothing currently used by the solution is lost. The following MediatR capabilities will **not** be available after the removal (they are unused today, so there is no regression, but they cannot be adopted later without extending the in-house code):

| MediatR feature | Status |
|---|---|
| Notifications (`INotification`, `INotificationHandler`, `IPublisher`, `IMediator.Publish`, publish strategies) | Removed. Domain events would need a new implementation. |
| Streaming (`IStreamRequest`, `ISender.CreateStream`) | Removed. |
| `IMediator` interface | Removed. Only `ISender` exists. Code that injects `IMediator` must use `ISender`. |
| Non-generic `IRequest` and `Unit` (void-returning requests) | Removed. Commands must return a value (all current ones return `ResponseDto`). |
| Request pre/post processors (`IRequestPreProcessor`, `IRequestPostProcessor`) | Removed. Use pipeline behaviours. |
| Exception handlers/actions (`IRequestExceptionHandler`, `IRequestExceptionAction`) | Removed. `UnhandledExceptionBehaviour` remains. |
| Polymorphic / contravariant handler resolution (a handler for a base request type serving derived requests) and open-generic request handlers | Removed. Exactly one closed handler per concrete request type. |
| Generic-constraint-based behaviour filtering and behaviour/handler registration options (`RegisterGenericHandlers`, `TypeEvaluator`, `Lifetime`, `AddOpenBehavior`, `AddRequestPreProcessor`, etc.) | Removed. All behaviours apply to every request; registration is explicit in `DependencyInjection.cs`. |
| MediatR license-key based licensing/telemetry | Not applicable. |
| Ecosystem packages built for MediatR (e.g. `MediatR.Extensions.*`, community behaviours) | Incompatible. |
| Per-request type caching and micro-optimisations of MediatR | Replaced by the simple wrapper cache in 4.2; performance is expected to be equivalent for this workload. |
| Vendor support and upstream bug fixes | Removed. The in-house code (about 150 lines) is owned by this repository. |

Behavioural differences to be aware of:
- A request type with no registered handler throws `InvalidOperationException` from the DI container (message text differs from MediatR's).
- Duplicate handlers for one request fail fast at startup instead of the last registration winning.

## 7. Out of Scope
- Changing the behaviours' logic, the ordering of the pipeline, or the 500 ms threshold.
- Migrating to another mediator library, source generators, or NuGet packages.
- Renaming controllers, request records or handlers.
- Changing the code generators beyond verifying they still compile their output.

## 8. Suggested Execution Order for the Agent
1. Add `Application/Common/Messaging/*` (4.1, 4.2).
2. Update `GlobalUsings.cs` (4.6) and `DependencyInjection.cs` (4.3). Temporarily keep the MediatR package to compare behaviour if needed, then remove it.
3. Update `ApiControllerBase.cs` and `Testing.cs` (4.7, 4.8).
4. Remove the package from `Domain.csproj`, update `renovate.json`, clean up comments (4.4, 4.9).
5. Update docs (4.10).
6. Add the unit tests (4.11).
7. Run `dotnet restore && dotnet build && dotnet test`; verify section 5.
