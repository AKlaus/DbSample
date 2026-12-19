---
paths:
  - "**/*.cs*"
---

# Back-end rules

Applies to every project in this solution. `.editorconfig` sets the code style, such as tabs in C# files.

## Architecture

- **Inward dependencies**: outer layers depend on inner layers, never the reverse: `Api` -> `Domain` -> `Database`.
  `Domain.csproj` hides `Database` from `Api` with `PrivateAssets`. Keep it that way.
- **CQRS**: separate queries from commands into distinct services, suffixed `*QueryService` and `*CommandService`.
- **Result pattern**: operations that can fail return an `IDomainResult` from
  [DomainResult](https://github.com/AKlaus/DomainResult/). `Api` converts it to an HTTP response.
- **No repository pattern**: domain services use `DataContext` directly.
- **Single source of truth**: do not store a value that existing data gives. Derive it where it is used,
  as `ClientQueryService` derives the last invoice date.
- **One rule, one place**: keep each business rule in one place in production code.
- Resolve dependencies through constructors, or `[FromServices]` in controller actions. Do not use
  `IServiceProvider` as a service locator. Composition roots and test code are exempt.
- Within a class, order members as: public methods -> private helper methods -> private types.

## Domain

- A service derives from `BaseService`, and takes `DataContext` through its primary constructor.
  `AddAndConfigureDomainServices` finds each such class and registers it as scoped. Add no manual registration.
- Declare a service's interface in the same file, above the class.
- Domain services must not reference other domain services or the `Api` project.
- Validate input in domain services, not in controllers. Use direct logic, not FluentValidation.
- Return types:
    - Query that can fail: `Task<(GetClientByIdResponse, IDomainResult)> GetById(long clientId)`
    - Query that cannot fail, such as a list: `Task<GetClientListResponse[]> GetList(GetClientListRequest filter)`
    - Command that returns a value: `Task<(long, IDomainResult)> Create(CreateUpdateClientRequest dto)`
    - Command with no value: `Task<IDomainResult> Delete(long id)`
- Never return database entities from a domain service. Map them to DTOs explicitly; add no mapping library.
- DTOs are positional records, suffixed `*Request` and `*Response`. They live in
  `DTOs/<Feature>CommandDtos.cs` and `DTOs/<Feature>QueryDtos.cs`.
- Use `AsNoTracking()` in queries that do not update the entities they load.
- One `SaveChangesAsync()` call is already atomic. If a command needs several, wrap them in a transaction
  inside `DataContext.Database.CreateExecutionStrategy().ExecuteAsync(...)`. `EnableRetryOnFailure()` is on,
  so EF Core throws on a transaction that starts outside an execution strategy.

## Database

- Configure an entity with attributes. Use `OnModelCreating` for what attributes cannot express.
- After a change to the model, add a migration with `dotnet ef migrations add`. `Database/README.md` gives
  the arguments. Commit the migration, its `.Designer.cs` file, and the model snapshot together.
- Do not edit a migration that is already on `main`. Add a new one.
- Keep the versions of all `Microsoft.EntityFrameworkCore.*` packages the same across the projects.

## API

- Use controllers, not minimal APIs.
- Keep actions thin: call one domain service method, and convert its result with `ToActionResult()` or
  `ToActionResultOfT()`.
- Declare each expected status code with `[ProducesResponseType]`. Derive the codes from the `IDomainResult`
  values that the service method returns.
- The sample has no authentication. Do not add it as a side effect of another change.

## XML documentation

- Document what the name and the type do not say. The build suppresses `CS1591`, so a comment is optional.
- The `<summary>` is a short, single statement. Put caveats in `<remarks>`.
- Include `<param>` and `<returns>` only when they add value. A method documents all its parameters or none.

## Testing

- Tests are xUnit tests in `Domain.Tests`, which mirrors the folders of `Domain`.
- Test domain services through their interfaces against the real SQL Server. Do not mock domain services or
  `DataContext`, and do not use the EF Core in-memory provider. Mock only external dependencies.
- If a test needs the database, derive its class from `TestDbBase`. Otherwise, derive it from `TestBase`.
- `TestDbBase` wipes the database before each test. Do not rely on data from another test, and do not
  enable parallel test collections in `xunit.runner.json`.
- Seed data with the `Seed*` helpers of `TestDbBase`. Add a helper there for a new entity.
- Read the database for assertions inside `ScopedDataContextExecAsync`. A new `DataContext` avoids results
  from the EF Core cache.
- Mark the `GIVEN`, `WHEN`, and `THEN` sections of each test with comments.
- Name a test as a sentence with underscores that ends in its outcome, such as
  `Create_Client_With_Non_Unique_Name_Fails`. Name a class `<Feature><Scenario>Tests`, such as `ClientQueryTests`.
- Each test covers a branch, boundary, or contract that no other test covers. Cases that differ only in
  input and expected result are one `[Theory]`.
