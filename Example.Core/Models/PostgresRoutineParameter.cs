namespace Example.Core.Models
{
  public sealed class PostgresRoutineParameter
  {
    public PostgresRoutineParameter(string name, bool hasDefault)
    {
      Name = name;
      HasDefault = hasDefault;
    }

    public string Name { get; }
    public bool HasDefault { get; }
  }
}
