namespace Example.Core.Attributes
{
  [AttributeUsage(AttributeTargets.Method, Inherited = true)]
  public class UnitOfWorkAttribute : Attribute
  {
    public bool ThrowOnNotSuccess { get; set; }
  }
}
