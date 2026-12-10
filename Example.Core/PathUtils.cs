namespace Example.Core
{
  public static class Paths
  {
    public static string Data(string file)
    {
      return Path.Combine(AppContext.BaseDirectory, "Data", file);
    }
  }

}
