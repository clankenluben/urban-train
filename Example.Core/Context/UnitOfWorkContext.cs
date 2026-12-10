using Example.Core.Interfaces;

namespace Example.Core.Context
{
  public static class UnitOfWorkContext
  {
    private static readonly AsyncLocal<IUnitOfWork?> CurrentUow = new AsyncLocal<IUnitOfWork?>();
    private static readonly AsyncLocal<bool> ThrowOnNotSuccessFlag = new AsyncLocal<bool>();

    public static IUnitOfWork Current
    {
      get
      {
        if (CurrentUow.Value is null)
        {
          throw new InvalidOperationException("No active UnitOfWork context available.");
        }

        return CurrentUow.Value;
      }
      internal set => CurrentUow.Value = value;
    }

    public static bool ThrowOnNotSuccess
    {
      get => ThrowOnNotSuccessFlag.Value;
      internal set => ThrowOnNotSuccessFlag.Value = value;
    }

    internal static bool TryGetCurrent(out IUnitOfWork? unitOfWork)
    {
      unitOfWork = CurrentUow.Value;
      return unitOfWork is not null;
    }

    internal static void ClearCurrent()
    {
      CurrentUow.Value = null;
    }
  }
}
