# BRRRR

UnitOfWork varies between projects and requirements. This one has history from a project where we needed temporary dual writes while migrating from SQL Server to Postgres while keeping the application running and not disturbing user activity.

UnitOfWork enforces standardized input/output contracts with SPs/Functions. Auth depends on application. This one expects user id passed from API down to repo. Depends, can be injected into db context in interceptor otherwise.

# LINKS

[UnitOfWork](Example.Core/Components/UnitOfWork.cs)

[UnitOfWorkInterceptor](Example.Core/Interceptors/UnitOfWorkInterceptor.cs)

# API

```csharp
[HttpPost("")]
public CreateExampleItemResponse CreateExampleItem([FromBody] CreateExampleItemRequest request)
{
  return exampleItemService.CreateExampleItem(request);
}
```

# SERVICE

```csharp
[UnitOfWork]
public CreateExampleItemResponse CreateExampleItem(CreateExampleItemRequest request)
{
  return mapper.Map<CreateExampleItemResponse>(
    exampleItemRepository.CreateExampleItem(
      mapper.Map<DataModel.Request.CreateExampleItemRequest>(request)));
}
```

# REPOSITORY

```csharp
public StoredProcResponse<ExampleItem> CreateExampleItem(CreateExampleItemRequest request)
{
  return UnitOfWorkContext.Current
    .Query<ExampleItem>(StoredProcedures.ExampleItems.CreateExampleItemSP, request);
}
```
