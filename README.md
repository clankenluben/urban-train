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
