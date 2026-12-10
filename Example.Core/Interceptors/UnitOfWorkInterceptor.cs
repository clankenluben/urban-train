namespace Example.Core.Interceptors
{
  using Castle.DynamicProxy;
  using Example.Core.Attributes;
  using Example.Core.Context;
  using Example.Core.Interfaces;

  public class UnitOfWorkInterceptor : IInterceptor
  {
    private readonly IUnitOfWorkFactory _uowFactory;

    public UnitOfWorkInterceptor(IUnitOfWorkFactory uowFactory)
    {
      _uowFactory = uowFactory ?? throw new ArgumentNullException(nameof(uowFactory));
    }

    public void Intercept(IInvocation invocation)
    {
      var method = invocation.MethodInvocationTarget ?? invocation.Method;

      var uowAttribute =
          (UnitOfWorkAttribute?)Attribute.GetCustomAttribute(method, typeof(UnitOfWorkAttribute))
          ?? (method.DeclaringType is null
            ? null
            : (UnitOfWorkAttribute?)Attribute.GetCustomAttribute(method.DeclaringType, typeof(UnitOfWorkAttribute)));

      if (uowAttribute == null)
      {
        invocation.Proceed();
        return;
      }

      var hadPreviousUow = UnitOfWorkContext.TryGetCurrent(out var previousUow);
      var previousFlag = UnitOfWorkContext.ThrowOnNotSuccess;

      using (var uow = _uowFactory.Create())
      {
        UnitOfWorkContext.Current = uow;
        UnitOfWorkContext.ThrowOnNotSuccess = uowAttribute.ThrowOnNotSuccess;

        try
        {
          invocation.Proceed();
        }
        catch
        {
          uow.Rollback();
          throw;
        }
        finally
        {
          UnitOfWorkContext.ThrowOnNotSuccess = previousFlag;

          if (hadPreviousUow && previousUow is not null)
          {
            UnitOfWorkContext.Current = previousUow;
          }
          else
          {
            UnitOfWorkContext.ClearCurrent();
          }
        }
      }
    }
  }
}
